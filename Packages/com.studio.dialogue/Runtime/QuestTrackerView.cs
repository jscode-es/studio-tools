using System.Text;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Runtime.Dialogue
{
    /// <summary>
    /// A small list in the corner of the screen with the quests in progress and the state of their objectives. It builds
    /// its own UI Toolkit elements, so it needs only a UIDocument next to it, and it updates when the quest log changes.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UIDocument))]
    [AddComponentMenu("Studio/Dialogue/Quest Tracker View")]
    public sealed class QuestTrackerView : MonoBehaviour
    {
        [SerializeField] private QuestManager _manager;
        [SerializeField] private PanelSettings _panelSettings;
        [SerializeField] private StyleSheet _themeSheet;
        [Tooltip("Hide the tracker when no quest is in progress.")]
        [SerializeField] private bool _hideWhenEmpty = true;

        private UIDocument _document;
        private PanelSettings _ownedSettings;
        private QuestManager _bound;
        private VisualElement _layer;
        private VisualElement _list;
        private bool _dirty = true;
        private float _searchTimer;

        public QuestManager Manager
        {
            get => _manager;
            set => _manager = value;
        }

        private void OnEnable()
        {
            _document = GetComponent<UIDocument>();
            if (_document.panelSettings == null)
            {
                if (_panelSettings == null)
                {
                    _ownedSettings = DialogueUi.CreatePanelSettings("Quest Tracker Panel Settings");
                }

                _document.panelSettings = _panelSettings != null ? _panelSettings : _ownedSettings;
            }
        }

        private void OnDisable()
        {
            Bind(null);
        }

        private void OnDestroy()
        {
            if (_ownedSettings != null)
            {
                Destroy(_ownedSettings);
            }
        }

        private void Update()
        {
            if (_manager == null)
            {
                _searchTimer -= Time.unscaledDeltaTime;
                if (_searchTimer <= 0f)
                {
                    _searchTimer = 1f;
                    _manager = QuestManager.Main;
                }
            }

            if (_manager != _bound)
            {
                Bind(_manager);
            }

            if (_dirty && EnsureBuilt())
            {
                _dirty = false;
                Rebuild();
            }
        }

        private void Bind(QuestManager manager)
        {
            if (_bound != null)
            {
                _bound.Changed -= OnChanged;
            }

            _bound = manager;
            if (_bound != null)
            {
                _bound.Changed += OnChanged;
            }

            _dirty = true;
        }

        private void OnChanged()
        {
            _dirty = true;
        }

        private bool EnsureBuilt()
        {
            if (_layer != null && _layer.panel != null)
            {
                return true;
            }

            if (_document == null)
            {
                return false;
            }

            var root = _document.rootVisualElement;
            if (root == null)
            {
                return false;
            }

            if (_layer != null)
            {
                _layer.RemoveFromHierarchy();
            }

            DialogueUi.AddSheets(root, _themeSheet);

            _layer = new VisualElement { name = "quest-tracker" };
            _layer.AddToClassList("sqt-layer");
            _layer.pickingMode = PickingMode.Ignore;

            _list = new VisualElement();
            _list.AddToClassList("sqt-list");
            _list.pickingMode = PickingMode.Ignore;

            _layer.Add(_list);
            root.Add(_layer);
            _dirty = true;
            return true;
        }

        private void Rebuild()
        {
            _list.Clear();
            var active = _manager != null ? _manager.Log.ActiveQuestIds : null;
            var count = 0;
            if (active != null)
            {
                for (var i = 0; i < active.Count; i++)
                {
                    var definition = _manager.FindQuest(active[i]);
                    if (definition == null)
                    {
                        continue;
                    }

                    _list.Add(BuildQuest(definition));
                    count++;
                }
            }

            _layer.style.display = count == 0 && _hideWhenEmpty ? DisplayStyle.None : DisplayStyle.Flex;
        }

        private VisualElement BuildQuest(QuestDefinition definition)
        {
            var card = new VisualElement();
            card.AddToClassList("sqt-quest");
            card.pickingMode = PickingMode.Ignore;

            var title = new Label(definition.Title);
            title.AddToClassList("sqt-title");
            title.pickingMode = PickingMode.Ignore;
            card.Add(title);

            var objectives = definition.Objectives;
            for (var i = 0; i < objectives.Count; i++)
            {
                var objective = objectives[i];
                if (objective == null)
                {
                    continue;
                }

                var progress = _manager.Log.GetProgress(definition.Id, objective.Id);
                var done = progress >= objective.Required;
                var line = new StringBuilder();
                line.Append(done ? "[x] " : "[ ] ");
                line.Append(string.IsNullOrEmpty(objective.Description) ? objective.Id : objective.Description);
                if (objective.Required > 1)
                {
                    line.Append(" (").Append(Mathf.Min(progress, objective.Required)).Append('/').Append(objective.Required).Append(')');
                }

                if (objective.Optional)
                {
                    line.Append(" (optional)");
                }

                var label = new Label(line.ToString());
                label.AddToClassList("sqt-objective");
                label.EnableInClassList("sqt-objective--done", done);
                label.pickingMode = PickingMode.Ignore;
                card.Add(label);
            }

            return card;
        }
    }
}
