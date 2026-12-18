using System;
using System.Collections.Generic;
using Studio.Editor.Core;
using Studio.Editor.UI;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace Studio.Editor.Modules.ModuleManager
{
    /// <summary>Lists the modules of the shared catalog and installs, updates or removes them in this project.</summary>
    public sealed class StudioModuleManagerWindow : EditorWindow
    {
        private const string UxmlPath = StudioPaths.PackageRoot + "/Editor/Modules/ModuleManager/StudioModuleManager.uxml";

        private ScrollView _list;
        private Label _sourceLabel;
        private Button _refreshButton;
        private string _query = string.Empty;

        private StudioCatalog _catalog;
        private HashSet<string> _publishedTags;
        private string _loadError;
        private string _operationError;
        private bool _loading;
        private Request _pending;

        [MenuItem(StudioMenuPaths.Settings + "Module Manager", false, StudioMenuPriority.Settings)]
        public static void Open()
        {
            var window = GetWindow<StudioModuleManagerWindow>();
            window.titleContent = new GUIContent("Studio Modules");
            window.minSize = new Vector2(380f, 300f);
            window.Show();
        }

        private void CreateGUI()
        {
            var root = rootVisualElement;
            var tree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UxmlPath);
            if (tree == null)
            {
                root.Add(new HelpBox($"Could not load '{UxmlPath}'.", HelpBoxMessageType.Error));
                return;
            }

            tree.CloneTree(root);
            StudioTheme.Apply(root);

            _list = root.Q<ScrollView>("module-list");
            _sourceLabel = root.Q<Label>("source-label");
            _refreshButton = root.Q<Button>("refresh-button");
            _refreshButton.clicked += Refresh;
            root.Q<ToolbarSearchField>("search-field").RegisterValueChangedCallback(evt =>
            {
                _query = evt.newValue ?? string.Empty;
                Rebuild();
            });

            Refresh();
        }

        private void OnDisable()
        {
            EditorApplication.update -= PollPendingRequest;
        }

        private async void Refresh()
        {
            if (_loading)
            {
                return;
            }

            _loading = true;
            _loadError = null;
            Rebuild();

            StudioCatalogLoadResult result;
            try
            {
                result = await StudioCatalogLoader.LoadAsync();
            }
            catch (Exception exception)
            {
                result = StudioCatalogLoadResult.Failure(exception.Message);
            }

            _loading = false;
            if (this == null)
            {
                return;
            }

            if (result.Catalog != null)
            {
                _catalog = result.Catalog;
                _publishedTags = result.PublishedTags;
            }

            _loadError = result.Error;
            Rebuild();
        }

        private void Rebuild()
        {
            _list.Clear();
            _sourceLabel.text = StudioCatalogLoader.DescribeSource();
            _refreshButton.SetEnabled(!_loading && _pending == null);

            if (_loadError != null)
            {
                _list.Add(new HelpBox(_loadError, HelpBoxMessageType.Error));
            }

            if (_operationError != null)
            {
                _list.Add(new HelpBox(_operationError, HelpBoxMessageType.Error));
            }

            if (_catalog == null)
            {
                if (_loading)
                {
                    _list.Add(new StudioEmptyState("Loading catalog", "Fetching the list of available modules."));
                }

                return;
            }

            if (_catalog.Warnings.Count > 0)
            {
                _list.Add(new HelpBox(string.Join("\n", _catalog.Warnings), HelpBoxMessageType.Warning));
            }

            if (_catalog.Entries.Count == 0)
            {
                _list.Add(new StudioEmptyState(
                    "No modules published yet",
                    "Modules will appear here as soon as they are added to the catalog."));
                return;
            }

            var installed = GetInstalledVersions();
            var hasCoreVersion = StudioVersion.TryParse(StudioPackage.Version, out var coreVersion);
            var anyShown = false;

            foreach (var info in StudioCategories.All)
            {
                Label header = null;
                foreach (var entry in _catalog.Entries)
                {
                    if (entry.Category != info.Category || !Matches(entry, _query))
                    {
                        continue;
                    }

                    if (header == null)
                    {
                        header = new Label(info.DisplayName);
                        header.AddToClassList("studio-section-title");
                        _list.Add(header);
                    }

                    installed.TryGetValue(entry.PackageName, out var installedVersion);
                    _list.Add(CreateCard(entry, installedVersion, hasCoreVersion, coreVersion));
                    anyShown = true;
                }
            }

            if (!anyShown)
            {
                _list.Add(new StudioEmptyState("No results", $"No module matches \"{_query}\"."));
            }
        }

        private VisualElement CreateCard(
            StudioCatalogEntry entry,
            string installedVersion,
            bool hasCoreVersion,
            StudioVersion coreVersion)
        {
            var card = new VisualElement();
            card.AddToClassList("studio-card");

            var text = new VisualElement();
            text.AddToClassList("studio-card__text");

            var title = new Label(entry.DisplayName);
            title.AddToClassList("studio-card__title");
            text.Add(title);

            if (!string.IsNullOrEmpty(entry.Description))
            {
                var description = new Label(entry.Description);
                description.AddToClassList("studio-card__description");
                text.Add(description);
            }

            // The catalog lives on the main branch and a release is merged before its tags are pushed, so the newest
            // version of the catalog can still lack its tag. The Package Manager cannot install a version without it.
            var installable = GetInstallableVersion(entry, out var tagPending);

            var isInstalled = !string.IsNullOrEmpty(installedVersion);
            var latestText = tagPending
                ? (installable.HasValue ? $"Latest published {installable.Value} (version {entry.Version} is not published yet)" : $"Version {entry.Version} is not published yet")
                : $"Latest {entry.Version}";
            var status = new Label(isInstalled ? $"Installed {installedVersion} · {latestText}" : latestText);
            status.AddToClassList("studio-card__description");
            text.Add(status);

            var incompatible = hasCoreVersion
                               && entry.MinCoreVersion.HasValue
                               && coreVersion < entry.MinCoreVersion.Value;
            if (incompatible)
            {
                var warning = new Label($"Requires Studio {entry.MinCoreVersion.Value} or newer (installed: {coreVersion}).");
                warning.AddToClassList("studio-card__description");
                text.Add(warning);
            }

            card.Add(text);

            var actions = new VisualElement();
            var busy = _pending != null;

            var hasUpdate = isInstalled
                            && installable.HasValue
                            && StudioVersion.TryParse(installedVersion, out var current)
                            && current < installable.Value;

            if (installable.HasValue && (!isInstalled || hasUpdate))
            {
                var label = isInstalled ? "Update" : "Install";
                var target = installable.Value;
                var primary = new Button(() => Install(entry, target)) { text = label };
                primary.SetEnabled(!busy && !incompatible);
                actions.Add(primary);
            }

            if (isInstalled)
            {
                var remove = new Button(() => Remove(entry)) { text = "Remove" };
                remove.SetEnabled(!busy);
                actions.Add(remove);
            }

            card.Add(actions);
            return card;
        }

        /// <summary>
        /// The version that can be installed now: the catalog version when its tag exists (or the tags are unknown),
        /// otherwise the newest older version that has one. Null when no version of the module has been published.
        /// </summary>
        private StudioVersion? GetInstallableVersion(StudioCatalogEntry entry, out bool tagPending)
        {
            tagPending = false;
            if (_publishedTags == null)
            {
                return entry.Version;
            }

            if (_publishedTags.Contains(StudioCatalog.GetTagName(entry.PackageName, entry.Version)))
            {
                return entry.Version;
            }

            tagPending = true;
            return StudioCatalog.TryGetPublishedVersion(entry.PackageName, entry.Version, _publishedTags, out var published)
                ? published
                : (StudioVersion?)null;
        }

        private void Install(StudioCatalogEntry entry, StudioVersion version)
        {
            StartOperation(Client.Add(_catalog.GetInstallUrl(entry, version)));
        }

        private void Remove(StudioCatalogEntry entry)
        {
            var confirmed = EditorUtility.DisplayDialog(
                "Remove module",
                $"Remove '{entry.DisplayName}' ({entry.PackageName}) from this project?\n\n" +
                "Other projects are not affected, and the module can be installed again from this window.",
                "Remove",
                "Cancel");

            if (confirmed)
            {
                StartOperation(Client.Remove(entry.PackageName));
            }
        }

        private void StartOperation(Request request)
        {
            _pending = request;
            _operationError = null;
            EditorApplication.update += PollPendingRequest;
            Rebuild();
        }

        private void PollPendingRequest()
        {
            if (_pending == null || !_pending.IsCompleted)
            {
                if (_pending == null)
                {
                    EditorApplication.update -= PollPendingRequest;
                }

                return;
            }

            EditorApplication.update -= PollPendingRequest;

            // On success Unity reloads the domain, which recreates this window.
            if (_pending.Status == StatusCode.Failure)
            {
                _operationError = _pending.Error != null ? _pending.Error.message : "The Package Manager operation failed.";
                StudioLog.Warning(_operationError);
                _operationError += "\n\nIf GitHub was unavailable (the git error is in Logs/upm.log, for example HTTP 503), " +
                                   "wait a moment and press Refresh, then try again.";
            }

            _pending = null;
            if (this != null)
            {
                Rebuild();
            }
        }

        private static Dictionary<string, string> GetInstalledVersions()
        {
            var result = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var package in PackageInfo.GetAllRegisteredPackages())
            {
                result[package.name] = package.version;
            }

            return result;
        }

        private static bool Matches(StudioCatalogEntry entry, string query)
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                return true;
            }

            return Contains(entry.DisplayName, query)
                   || Contains(entry.Description, query)
                   || Contains(entry.PackageName, query);
        }

        private static bool Contains(string text, string query)
        {
            return !string.IsNullOrEmpty(text) && text.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
