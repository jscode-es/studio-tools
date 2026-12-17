using System.Collections.Generic;
using Studio.Editor.Core;
using Studio.Editor.UI;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.Help
{
    /// <summary>
    /// The documentation of every installed Studio package: a list of sections on the left and the page on the
    /// right, with its screenshots. It reads the README and the <c>Documentation~</c> folder of each package.
    /// </summary>
    public sealed class StudioDocumentationWindow : EditorWindow
    {
        private const string StylePath = StudioPaths.PackageRoot + "/Editor/Modules/Help/StudioDocumentation.uss";

        [SerializeField] private string _selectedPageId;
        [SerializeField] private string _query = string.Empty;

        private DocIndex _index;
        private DocImageCache _images;
        private MarkdownRenderer _renderer;
        private VisualElement _list;
        private ScrollView _contentScroll;
        private VisualElement _content;
        private ToolbarSearchField _search;
        private Button _captureButton;
        private Label _status;

        // The window is closed while screenshots are taken, so the result is kept here until it opens again.
        private static string s_lastCaptureSummary;

        [MenuItem(StudioDocumentationRequest.MenuPath, false, StudioMenuPriority.Help + 1)]
        public static void Open()
        {
            var isNew = !HasOpenInstances<StudioDocumentationWindow>();
            var window = GetWindow<StudioDocumentationWindow>(true, "Studio Documentation");
            window.minSize = new Vector2(420f, 320f);
            if (isNew)
            {
                window.position = new Rect(140f, 100f, 1040f, 700f);
            }

            window.Show();
            window.Focus();
        }

        private void OnEnable()
        {
            StudioDocumentationRequest.Requested += OnRequested;
        }

        private void OnDisable()
        {
            StudioDocumentationRequest.Requested -= OnRequested;
        }

        private void OnDestroy()
        {
            _images?.Dispose();
        }

        private void CreateGUI()
        {
            var root = rootVisualElement;
            root.Clear();

            var style = AssetDatabase.LoadAssetAtPath<StyleSheet>(StylePath);
            if (style != null)
            {
                root.styleSheets.Add(style);
            }

            root.AddToClassList(StudioHelpButton.OptOutClass);
            StudioTheme.Apply(root);

            _images?.Dispose();
            _images = new DocImageCache();
            _index = DocPackages.BuildIndex();
            _renderer = new MarkdownRenderer(_index, _images, OpenPage);

            var page = new VisualElement();
            page.AddToClassList("doc-root");
            root.Add(page);

            page.Add(BuildAside());

            _contentScroll = new ScrollView();
            _contentScroll.AddToClassList("doc-main");
            _content = new VisualElement();
            _content.AddToClassList("doc-content");
            _contentScroll.Add(_content);
            page.Add(_contentScroll);

            var pending = StudioDocumentationRequest.TakePending();
            if (!string.IsNullOrEmpty(pending))
            {
                SelectPackage(pending);
            }
            else
            {
                RefreshAll();
            }

            if (!string.IsNullOrEmpty(s_lastCaptureSummary))
            {
                _status.text = s_lastCaptureSummary;
                s_lastCaptureSummary = null;
            }
        }

        private VisualElement BuildAside()
        {
            var aside = new VisualElement();
            aside.AddToClassList("doc-aside");

            _search = new ToolbarSearchField { value = _query };
            _search.AddToClassList("doc-aside__search");
            _search.RegisterValueChangedCallback(evt =>
            {
                _query = evt.newValue ?? string.Empty;
                RebuildList();
            });
            aside.Add(_search);

            var scroll = new ScrollView();
            scroll.AddToClassList("doc-aside__list");
            _list = scroll;
            aside.Add(scroll);

            var footer = new VisualElement();
            footer.AddToClassList("doc-aside__footer");
            aside.Add(footer);

            _captureButton = new Button(StartCapture)
            {
                text = "Capture screenshots",
                tooltip = "Opens each tool, takes a picture of its window and saves it in the package documentation."
            };
            footer.Add(_captureButton);

            var refresh = new Button(Reload) { text = "Refresh", tooltip = "Reads the documentation again." };
            footer.Add(refresh);

            _status = new Label();
            _status.AddToClassList("doc-aside__status");
            footer.Add(_status);
            return aside;
        }

        private void OnRequested(string packageName)
        {
            if (_index == null)
            {
                return;
            }

            StudioDocumentationRequest.TakePending();
            SelectPackage(packageName);
            Focus();
        }

        private void Reload()
        {
            _images?.Dispose();
            _images = new DocImageCache();
            _index = DocPackages.BuildIndex();
            _renderer = new MarkdownRenderer(_index, _images, OpenPage);
            RefreshAll();
        }

        private void SelectPackage(string packageName)
        {
            var package = _index.FindPackage(packageName);
            var page = package?.MainPage;
            if (page != null)
            {
                _query = string.Empty;
                _search?.SetValueWithoutNotify(string.Empty);
                OpenPage(page);
            }
        }

        private void OpenPage(DocPage page)
        {
            _selectedPageId = page.Id;
            RefreshAll();
            _contentScroll.scrollOffset = Vector2.zero;
        }

        private void RefreshAll()
        {
            RebuildList();
            RenderSelectedPage();
            UpdateCaptureButton();
        }

        private void RebuildList()
        {
            _list.Clear();

            if (!string.IsNullOrWhiteSpace(_query))
            {
                BuildSearchResults();
                return;
            }

            StudioCategory? lastCategory = null;
            var first = true;
            foreach (var package in _index.Packages)
            {
                if (first || package.Category != lastCategory)
                {
                    _list.Add(MakeCategoryLabel(package.Category));
                    lastCategory = package.Category;
                    first = false;
                }

                if (package.Pages.Count == 0)
                {
                    var missing = MakeItem(package.Label, null, false);
                    missing.tooltip = "This package has no README yet.";
                    var hint = new Label("no documentation");
                    hint.AddToClassList("doc-item__hint");
                    _list.Add(missing);
                    _list.Add(hint);
                    continue;
                }

                _list.Add(MakeItem(package.Label, package.MainPage, false));
                if (package.Pages.Count > 1 && IsInPackage(package))
                {
                    for (var i = 1; i < package.Pages.Count; i++)
                    {
                        _list.Add(MakeItem(package.Pages[i].Title, package.Pages[i], true));
                    }
                }
            }

            if (_index.Packages.Count == 0)
            {
                _list.Add(new Label("No Studio package is installed in this project."));
            }
        }

        private bool IsInPackage(DocPackage package)
        {
            var selected = _index.FindPage(_selectedPageId);
            return selected != null && selected.Package == package;
        }

        private void BuildSearchResults()
        {
            var results = _index.Search(_query);
            if (results.Count == 0)
            {
                var none = new Label("Nothing found.");
                none.AddToClassList("doc-empty");
                _list.Add(none);
                return;
            }

            foreach (var page in results)
            {
                var text = page.IsMain ? page.Package.Label : $"{page.Package.Label}: {page.Title}";
                _list.Add(MakeItem(text, page, false));
            }
        }

        private Label MakeCategoryLabel(StudioCategory? category)
        {
            var text = category.HasValue ? StudioCategories.Get(category.Value).DisplayName : "Other";
            var label = new Label(text.ToUpperInvariant());
            label.AddToClassList("doc-category");
            return label;
        }

        private Label MakeItem(string text, DocPage page, bool sub)
        {
            var label = new Label(text);
            label.AddToClassList("doc-item");
            if (sub)
            {
                label.AddToClassList("doc-item--sub");
            }

            if (page != null)
            {
                if (page.Id == _selectedPageId)
                {
                    label.AddToClassList("doc-item--selected");
                }

                label.RegisterCallback<ClickEvent>(_ => OpenPage(page));
            }

            return label;
        }

        private void RenderSelectedPage()
        {
            _content.Clear();

            var page = _index.FindPage(_selectedPageId) ?? FirstPage();
            if (page == null)
            {
                var empty = new Label("There is no documentation to show. Install a Studio module or add a README.md to its package.");
                empty.AddToClassList("doc-empty");
                _content.Add(empty);
                return;
            }

            _selectedPageId = page.Id;
            _renderer.Render(page, _content);
        }

        private DocPage FirstPage()
        {
            return _index.Pages.Count > 0 ? _index.Pages[0] : null;
        }

        private void UpdateCaptureButton()
        {
            var declared = DocumentationCapture.CountDeclared(_index);
            _captureButton.SetEnabled(declared > 0 && !DocumentationCapture.IsRunning);
            if (!DocumentationCapture.IsRunning)
            {
                _status.text = declared > 0
                    ? $"{declared} screenshots declared by the installed packages."
                    : "No installed package declares screenshots.";
            }
        }

        private void StartCapture()
        {
            var confirmed = EditorUtility.DisplayDialog(
                "Capture screenshots",
                "Studio will close this window, open each tool one after another and save a picture of it in the package documentation. Do not move other windows over the editor until it finishes.",
                "Capture",
                "Cancel");
            if (!confirmed)
            {
                return;
            }

            var index = _index;
            DocumentationCapture.Finished += ReopenAfterCapture;
            Close();
            DocumentationCapture.Start(index);
        }

        private static void ReopenAfterCapture(string summary)
        {
            DocumentationCapture.Finished -= ReopenAfterCapture;
            s_lastCaptureSummary = summary;
            Debug.Log("[Studio] " + summary);
            EditorApplication.delayCall += Open;
        }
    }
}
