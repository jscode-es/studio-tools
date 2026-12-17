using System;
using System.Collections.Generic;
using System.Text;
using Studio.Editor.Core;
using Studio.Editor.UI;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.CharacterSetup
{
    /// <summary>
    /// One window for the whole character workflow: import with rules, group the clips by role, generate the Animator
    /// Controller, create the prefab of a player or an NPC and validate the result.
    /// </summary>
    public sealed class CharacterSetupWindow : EditorWindow
    {
        private const string StylePath = "Packages/com.studio.characters/Editor/CharacterSetupWindow.uss";

        private GameObject _model;
        private DefaultAsset _animationFolder;
        private CharacterImportRules _rules;
        private UnityEngine.Object _profileAsset;

        private float _walkSpeed = ControllerProfileReader.DefaultWalkSpeed;
        private float _runSpeed = ControllerProfileReader.DefaultRunSpeed;
        private float _crouchSpeed = ControllerProfileReader.DefaultCrouchSpeed;
        private string _controllerName = string.Empty;
        private RuntimeAnimatorController _controller;
        private readonly PrefabOptions _prefab = new PrefabOptions();

        private ObjectField _modelField;
        private ObjectField _rulesField;
        private ObjectField _controllerField;
        private FloatField _walkField;
        private FloatField _runField;
        private FloatField _crouchField;
        private TextField _controllerNameField;
        private TextField _prefabNameField;
        private VisualElement _clipsArea;
        private VisualElement _issuesArea;
        private VisualElement _noticeArea;
        private Toggle _behaviourTreeToggle;
        private EnumField _bodyField;

        [MenuItem(StudioMenuPaths.Characters + "Character Setup", false, StudioMenuPriority.Characters)]
        public static void Open()
        {
            var window = GetWindow<CharacterSetupWindow>();
            window.titleContent = new GUIContent("Character Setup");
            window.minSize = new Vector2(440f, 520f);
            window.Show();
        }

        private void CreateGUI()
        {
            var root = rootVisualElement;
            var style = AssetDatabase.LoadAssetAtPath<StyleSheet>(StylePath);
            if (style != null)
            {
                root.styleSheets.Add(style);
            }

            StudioTheme.Apply(root);

            var page = new ScrollView();
            page.AddToClassList("studio-root");
            root.Add(page);

            page.Add(Text("Character Setup", "studio-title"));
            page.Add(Text("From a model file to a prefab ready to play: import rules, animations, Animator Controller and validation.", "studio-subtitle"));

            BuildModel(page);

            _noticeArea = new VisualElement();
            page.Add(_noticeArea);

            BuildImport(page);
            BuildAnimations(page);
            BuildPrefab(page);
            BuildValidation(page);

            if (_model == null && Selection.activeObject is GameObject selected && IsModelAsset(selected))
            {
                SetModel(selected);
            }
        }

        private void OnSelectionChange()
        {
            if (_clipsArea == null)
            {
                return;
            }

            if (Selection.activeObject is GameObject selected && IsModelAsset(selected) && selected != _model)
            {
                SetModel(selected);
            }
        }

        // ---- Building the window ----

        private void BuildModel(VisualElement page)
        {
            var section = Section(page, "1. Model", "The character's model file (FBX) from the Project window. Animations can be in the same file or in a folder of files.", true);

            _modelField = new ObjectField("Model")
            {
                objectType = typeof(GameObject),
                allowSceneObjects = false,
                value = _model,
            };
            _modelField.RegisterValueChangedCallback(evt =>
            {
                var picked = evt.newValue as GameObject;
                if (picked != null && !IsModelAsset(picked))
                {
                    _modelField.SetValueWithoutNotify(_model);
                    SetNotice("That is not a model file. Choose an FBX or similar from the Project window.", HelpBoxMessageType.Warning);
                    return;
                }

                SetModel(picked);
            });
            section.Add(_modelField);

            var folderField = new ObjectField("Animations folder (optional)")
            {
                objectType = typeof(DefaultAsset),
                allowSceneObjects = false,
                value = _animationFolder,
                tooltip = "A folder with model files that only hold animations (for example one clip per file). Their clips are used too.",
            };
            folderField.RegisterValueChangedCallback(evt =>
            {
                var picked = evt.newValue as DefaultAsset;
                if (picked != null && !AssetDatabase.IsValidFolder(AssetDatabase.GetAssetPath(picked)))
                {
                    folderField.SetValueWithoutNotify(_animationFolder);
                    SetNotice("Choose a folder, not a file.", HelpBoxMessageType.Warning);
                    return;
                }

                _animationFolder = picked;
            });
            section.Add(folderField);
        }

        private void BuildImport(VisualElement page)
        {
            var section = Section(page, "2. Import rules", "Rig (Humanoid or Generic), scale, compression, clip names, loops and root motion. The rules are an asset the team shares.", true);

            _rulesField = new ObjectField("Rules")
            {
                objectType = typeof(CharacterImportRules),
                allowSceneObjects = false,
                value = _rules,
            };
            _rulesField.RegisterValueChangedCallback(evt => _rules = evt.newValue as CharacterImportRules);
            section.Add(_rulesField);

            var row = Row(section);
            AddButton(row, "New rules asset", () =>
            {
                _rules = CharacterAssets.CreateRules();
                _rulesField.SetValueWithoutNotify(_rules);
                EditorGUIUtility.PingObject(_rules);
            });
            AddButton(row, "Apply rules to the model", ApplyRules, true);
        }

        private void BuildAnimations(VisualElement page)
        {
            var section = Section(page, "3. Animations", "Clips are grouped by the words in their names (Idle, Walk, Run, Jump...). The Animator Controller is built from a locomotion template.", true);

            var row = Row(section);
            AddButton(row, "Scan clips", ScanClips);

            _clipsArea = new VisualElement();
            section.Add(_clipsArea);

            var profileField = new ObjectField("Controller profile (optional)")
            {
                objectType = typeof(UnityEngine.Object),
                allowSceneObjects = false,
                tooltip = "A Character Controller profile. Its walk, run and crouch speeds set where each clip sits in the blend.",
            };
            profileField.RegisterValueChangedCallback(evt =>
            {
                _profileAsset = evt.newValue;
                if (ControllerProfileReader.TryRead(_profileAsset, out var walk, out var run, out var crouch))
                {
                    _walkSpeed = walk;
                    _runSpeed = run;
                    _crouchSpeed = crouch;
                    _walkField.SetValueWithoutNotify(walk);
                    _runField.SetValueWithoutNotify(run);
                    _crouchField.SetValueWithoutNotify(crouch);
                }
                else if (_profileAsset != null)
                {
                    profileField.SetValueWithoutNotify(null);
                    _profileAsset = null;
                    SetNotice("That asset is not a Character Controller profile.", HelpBoxMessageType.Warning);
                }
            });
            section.Add(profileField);

            _walkField = AddFloat(section, "Walk speed (m/s)", _walkSpeed, value => _walkSpeed = value);
            _runField = AddFloat(section, "Run speed (m/s)", _runSpeed, value => _runSpeed = value);
            _crouchField = AddFloat(section, "Crouch speed (m/s)", _crouchSpeed, value => _crouchSpeed = value);

            _controllerNameField = new TextField("Controller name") { value = _controllerName };
            _controllerNameField.RegisterValueChangedCallback(evt => _controllerName = evt.newValue);
            section.Add(_controllerNameField);

            var buildRow = Row(section);
            AddButton(buildRow, "Create Animator Controller", CreateController, true);

            _controllerField = new ObjectField("Animator Controller")
            {
                objectType = typeof(RuntimeAnimatorController),
                allowSceneObjects = false,
                value = _controller,
            };
            _controllerField.RegisterValueChangedCallback(evt => _controller = evt.newValue as RuntimeAnimatorController);
            section.Add(_controllerField);
        }

        private void BuildPrefab(VisualElement page)
        {
            var section = Section(page, "4. Prefab", "The model with its Animator, a body and, for an NPC, a NavMeshAgent and a Behaviour Tree Runner.", true);

            _prefabNameField = new TextField("Prefab name") { value = _prefab.Name };
            _prefabNameField.RegisterValueChangedCallback(evt => _prefab.Name = evt.newValue);
            section.Add(_prefabNameField);

            var roleField = new EnumField("Character", _prefab.Role);
            roleField.RegisterValueChangedCallback(evt =>
            {
                _prefab.Role = (CharacterRole)evt.newValue;
                UpdatePrefabFields();
            });
            section.Add(roleField);

            _bodyField = new EnumField("Player body", _prefab.Body);
            _bodyField.RegisterValueChangedCallback(evt => _prefab.Body = (BodyKind)evt.newValue);
            section.Add(_bodyField);

            _behaviourTreeToggle = new Toggle("Add Behaviour Tree Runner") { value = _prefab.AddBehaviourTree };
            _behaviourTreeToggle.RegisterValueChangedCallback(evt => _prefab.AddBehaviourTree = evt.newValue);
            section.Add(_behaviourTreeToggle);

            var row = Row(section);
            AddButton(row, "Create prefab", CreatePrefab, true);

            UpdatePrefabFields();
        }

        private void BuildValidation(VisualElement page)
        {
            var section = Section(page, "5. Validation", "Looks for an invalid avatar, missing humanoid bones, a wrong scale and clips that loop (or not) when they should not.", true);
            var row = Row(section);
            AddButton(row, "Validate model", Validate);

            _issuesArea = new VisualElement();
            section.Add(_issuesArea);
        }

        // ---- Actions ----

        private void SetModel(GameObject model)
        {
            _model = model;
            if (_model != null)
            {
                var name = _model.name;
                if (string.IsNullOrEmpty(_controllerName))
                {
                    _controllerName = name;
                    _controllerNameField?.SetValueWithoutNotify(name);
                }

                if (_prefab.Name == "Character")
                {
                    _prefab.Name = name;
                    _prefabNameField?.SetValueWithoutNotify(name);
                }
            }

            _modelField?.SetValueWithoutNotify(_model);
            ClearNotice();
        }

        private void UpdatePrefabFields()
        {
            var player = _prefab.Role == CharacterRole.Player;
            _bodyField?.SetEnabled(player);
            _behaviourTreeToggle?.SetEnabled(!player);
        }

        private CharacterImportRules ResolveRules()
        {
            if (_rules == null)
            {
                _rules = CharacterAssets.FindRules();
                if (_rules == null)
                {
                    _rules = CharacterAssets.CreateRules();
                }

                _rulesField?.SetValueWithoutNotify(_rules);
            }

            return _rules;
        }

        private List<string> CurrentSources()
        {
            var modelPath = _model != null ? AssetDatabase.GetAssetPath(_model) : null;
            var folderPath = _animationFolder != null ? AssetDatabase.GetAssetPath(_animationFolder) : null;
            return ModelClips.Sources(modelPath, folderPath);
        }

        private bool RequireModel()
        {
            if (_model != null)
            {
                return true;
            }

            SetNotice("Choose a model first.", HelpBoxMessageType.Warning);
            return false;
        }

        private void ApplyRules()
        {
            ClearNotice();
            if (!RequireModel())
            {
                return;
            }

            var sources = CurrentSources();
            if (!EditorUtility.DisplayDialog(
                    "Apply import rules",
                    $"This changes the import settings of {sources.Count} model file(s) and Unity reimports them. The files themselves are not touched.",
                    "Apply",
                    "Cancel"))
            {
                return;
            }

            var rules = ResolveRules();
            var report = new StringBuilder();
            var errors = false;
            try
            {
                for (var i = 0; i < sources.Count; i++)
                {
                    EditorUtility.DisplayProgressBar("Character Setup", sources[i], (float)i / sources.Count);
                    var line = CharacterImporter.Apply(sources[i], rules, out var error);
                    if (error != null)
                    {
                        errors = true;
                        report.AppendLine(error);
                    }
                    else
                    {
                        report.AppendLine(line);
                    }
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            SetNotice(report.ToString().TrimEnd(), errors ? HelpBoxMessageType.Warning : HelpBoxMessageType.Info);
        }

        private List<ClipEntry> ReadClips()
        {
            var entries = new List<ClipEntry>();
            foreach (var path in CurrentSources())
            {
                entries.AddRange(ModelClips.Read(path));
            }

            return entries;
        }

        private LocomotionPlan PlanFor(List<ClipEntry> entries)
        {
            var roles = new HashSet<ClipRole>();
            foreach (var entry in entries)
            {
                if (entry.Role != ClipRole.Other)
                {
                    roles.Add(entry.Role);
                }
            }

            return LocomotionPlanner.Plan(roles, _walkSpeed, _runSpeed, _crouchSpeed);
        }

        private void ScanClips()
        {
            ClearNotice();
            _clipsArea.Clear();
            if (!RequireModel())
            {
                return;
            }

            var entries = ReadClips();
            if (entries.Count == 0)
            {
                _clipsArea.Add(new StudioEmptyState("No clips found", "The model has no animation clips. Choose an animations folder or import clips first."));
                return;
            }

            foreach (var entry in entries)
            {
                var row = new VisualElement();
                row.AddToClassList("character-clip");
                var role = Text(entry.Role == ClipRole.Other ? "(not used)" : entry.Role.ToString(), "character-clip__role");
                if (entry.Role == ClipRole.Other)
                {
                    role.AddToClassList("character-clip__other");
                }

                row.Add(role);
                row.Add(Text(entry.Name, "character-clip__name"));
                _clipsArea.Add(row);
            }

            var plan = PlanFor(entries);
            foreach (var warning in plan.Warnings)
            {
                _clipsArea.Add(new HelpBox(warning, plan.CanBuild ? HelpBoxMessageType.Warning : HelpBoxMessageType.Error));
            }
        }

        private void CreateController()
        {
            ClearNotice();
            if (!RequireModel())
            {
                return;
            }

            var entries = ReadClips();
            var plan = PlanFor(entries);
            if (!plan.CanBuild)
            {
                SetNotice(string.Join("\n", plan.Warnings), HelpBoxMessageType.Error);
                return;
            }

            var name = string.IsNullOrWhiteSpace(_controllerName) ? _model.name : _controllerName.Trim();
            CharacterAssets.EnsureFolder(CharacterAssets.ControllersFolder);
            var created = LocomotionControllerBuilder.Build($"{CharacterAssets.ControllersFolder}/{name}.controller", plan, ModelClips.PickByRole(entries));
            if (created == null)
            {
                SetNotice("The controller could not be created.", HelpBoxMessageType.Error);
                return;
            }

            _controller = created;
            _controllerField.SetValueWithoutNotify(created);
            EditorGUIUtility.PingObject(created);

            var message = new StringBuilder($"Created '{created.name}' in {CharacterAssets.ControllersFolder}. It is a normal Animator Controller: open it to add states for your game.");
            foreach (var warning in plan.Warnings)
            {
                message.AppendLine().Append("- ").Append(warning);
            }

            SetNotice(message.ToString(), plan.Warnings.Count > 0 ? HelpBoxMessageType.Warning : HelpBoxMessageType.Info);
        }

        private void CreatePrefab()
        {
            ClearNotice();
            if (!RequireModel())
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(_prefab.Name))
            {
                SetNotice("Give the prefab a name.", HelpBoxMessageType.Warning);
                return;
            }

            _prefab.Name = _prefab.Name.Trim();
            var notes = new List<string>();
            var prefab = CharacterPrefabBuilder.Build(_model, _controller, _prefab, notes, out var error);
            if (prefab == null)
            {
                SetNotice(error, HelpBoxMessageType.Error);
                return;
            }

            EditorGUIUtility.PingObject(prefab);
            SetNotice(string.Join("\n", notes), HelpBoxMessageType.Info);
        }

        private void Validate()
        {
            ClearNotice();
            _issuesArea.Clear();
            if (!RequireModel())
            {
                return;
            }

            var rules = _rules != null ? _rules : CharacterAssets.FindRules();
            var minHeight = rules != null ? rules.MinHumanHeight : CharacterImportRules.DefaultMinHeight;
            var maxHeight = rules != null ? rules.MaxHumanHeight : CharacterImportRules.DefaultMaxHeight;
            var issues = CharacterValidator.Validate(AssetDatabase.GetAssetPath(_model), minHeight, maxHeight);
            if (issues.Count == 0)
            {
                _issuesArea.Add(new HelpBox("No problems found.", HelpBoxMessageType.Info));
                return;
            }

            foreach (var issue in issues)
            {
                _issuesArea.Add(new HelpBox(issue.Message, ToMessageType(issue.Severity)));
            }
        }

        private static HelpBoxMessageType ToMessageType(IssueSeverity severity)
        {
            switch (severity)
            {
                case IssueSeverity.Error:
                    return HelpBoxMessageType.Error;
                case IssueSeverity.Warning:
                    return HelpBoxMessageType.Warning;
                default:
                    return HelpBoxMessageType.Info;
            }
        }

        private static bool IsModelAsset(GameObject candidate)
        {
            return EditorUtility.IsPersistent(candidate) && AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(candidate)) is ModelImporter;
        }

        // ---- Small UI helpers ----

        private static Label Text(string text, string cssClass)
        {
            var label = new Label(text);
            label.AddToClassList(cssClass);
            return label;
        }

        private static Foldout Section(VisualElement parent, string title, string hint, bool open)
        {
            var foldout = new Foldout { text = title, value = open };
            foldout.AddToClassList("character-section");
            if (!string.IsNullOrEmpty(hint))
            {
                foldout.Add(Text(hint, "character-hint"));
            }

            parent.Add(foldout);
            return foldout;
        }

        private static VisualElement Row(VisualElement parent)
        {
            var row = new VisualElement();
            row.AddToClassList("character-row");
            parent.Add(row);
            return row;
        }

        private static Button AddButton(VisualElement parent, string text, Action action, bool primary = false)
        {
            var button = new Button(action) { text = text };
            if (primary)
            {
                button.AddToClassList("character-primary");
            }

            parent.Add(button);
            return button;
        }

        private static FloatField AddFloat(VisualElement parent, string label, float value, Action<float> set)
        {
            var field = new FloatField(label) { value = value };
            field.RegisterValueChangedCallback(evt => set(Mathf.Max(0.01f, evt.newValue)));
            parent.Add(field);
            return field;
        }

        private void SetNotice(string message, HelpBoxMessageType type)
        {
            _noticeArea.Clear();
            _noticeArea.Add(new HelpBox(message, type));
        }

        private void ClearNotice()
        {
            _noticeArea?.Clear();
        }
    }
}
