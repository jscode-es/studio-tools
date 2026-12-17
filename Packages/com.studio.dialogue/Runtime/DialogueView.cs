using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Runtime.Dialogue
{
    /// <summary>
    /// Shows the conversation of a <see cref="DialogueRunner"/> on screen: who speaks, the text, the answers and a Next
    /// button. It builds its own UI Toolkit elements, so it needs only a UIDocument next to it. Assign the Studio UI Kit
    /// style sheet in <c>Theme Sheet</c> to take the look of the rest of your interface. The mouse, touch and (with an
    /// EventSystem in the scene) the keyboard and gamepad press the buttons.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UIDocument))]
    [AddComponentMenu("Studio/Dialogue/Dialogue View")]
    public sealed class DialogueView : MonoBehaviour
    {
        [SerializeField] private DialogueRunner _runner;
        [SerializeField] private PanelSettings _panelSettings;
        [SerializeField] private StyleSheet _themeSheet;
        [SerializeField] private string _nextLabel = "Next";
        [SerializeField] private string _closeLabel = "Close";

        private UIDocument _document;
        private PanelSettings _ownedSettings;
        private DialogueRunner _bound;
        private VisualElement _layer;
        private Label _speaker;
        private Label _text;
        private VisualElement _choices;
        private Button _next;
        private DialogueStep _step;
        private bool _visible;
        private bool _dirty;
        private bool _shown;
        private float _searchTimer;

        public DialogueRunner Runner
        {
            get => _runner;
            set => _runner = value;
        }

        private void OnEnable()
        {
            _document = GetComponent<UIDocument>();
            if (_document.panelSettings == null)
            {
                if (_panelSettings == null)
                {
                    _ownedSettings = DialogueUi.CreatePanelSettings("Dialogue Panel Settings");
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
            if (_runner == null)
            {
                _searchTimer -= Time.unscaledDeltaTime;
                if (_searchTimer <= 0f)
                {
                    _searchTimer = 1f;
                    _runner = DialogueRunner.Main;
                }
            }

            if (_runner != _bound)
            {
                Bind(_runner);
            }

            if (_dirty && EnsureBuilt())
            {
                _dirty = false;
                Apply();
            }
        }

        private void Bind(DialogueRunner runner)
        {
            if (_bound != null)
            {
                _bound.Started -= OnStarted;
                _bound.StepChanged -= OnStepChanged;
                _bound.Ended -= OnEnded;
            }

            _bound = runner;
            if (_bound != null)
            {
                _bound.Started += OnStarted;
                _bound.StepChanged += OnStepChanged;
                _bound.Ended += OnEnded;
                if (_bound.IsRunning)
                {
                    _step = _bound.Current;
                    _visible = _step != null;
                    _dirty = true;
                }
            }
        }

        private void OnStarted(DialogueGraph graph)
        {
            _visible = true;
            _dirty = true;
        }

        private void OnStepChanged(DialogueStep step)
        {
            _step = step;
            _visible = true;
            _dirty = true;
        }

        private void OnEnded(DialogueGraph graph)
        {
            _step = null;
            _visible = false;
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

            _layer = new VisualElement { name = "dialogue-view" };
            _layer.AddToClassList("sdv-layer");
            _layer.pickingMode = PickingMode.Ignore;

            var panel = new VisualElement();
            panel.AddToClassList("sdv-panel");

            _speaker = new Label();
            _speaker.AddToClassList("sdv-speaker");
            _speaker.pickingMode = PickingMode.Ignore;

            _text = new Label();
            _text.AddToClassList("sdv-text");
            _text.pickingMode = PickingMode.Ignore;

            _choices = new VisualElement();
            _choices.AddToClassList("sdv-choices");

            _next = new Button(OnNextClicked);
            _next.AddToClassList("sdv-next");

            panel.Add(_speaker);
            panel.Add(_text);
            panel.Add(_choices);
            panel.Add(_next);
            _layer.Add(panel);
            root.Add(_layer);

            _layer.style.display = DisplayStyle.None;
            _shown = false;
            _dirty = true;
            return true;
        }

        private void OnNextClicked()
        {
            if (_runner != null)
            {
                _runner.Advance();
            }
        }

        private void Apply()
        {
            if (_shown != _visible)
            {
                _shown = _visible;
                _layer.style.display = _visible ? DisplayStyle.Flex : DisplayStyle.None;
            }

            _choices.Clear();
            if (!_visible || _step == null)
            {
                return;
            }

            _speaker.text = _step.Speaker;
            _speaker.style.display = _step.Speaker.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            _text.text = _step.Text;

            Button focus = null;
            if (_step.Kind == DialogueStepKind.Line)
            {
                _next.text = _step.HasNext ? _nextLabel : _closeLabel;
                _next.style.display = DisplayStyle.Flex;
                focus = _next;
            }
            else
            {
                _next.style.display = DisplayStyle.None;
                for (var i = 0; i < _step.Choices.Count; i++)
                {
                    var position = i;
                    var view = _step.Choices[i];
                    var button = new Button(() => OnChoiceClicked(position)) { text = view.Text };
                    button.AddToClassList("sdv-choice");
                    button.SetEnabled(view.Enabled);
                    _choices.Add(button);
                    if (focus == null && view.Enabled)
                    {
                        focus = button;
                    }
                }
            }

            if (focus != null)
            {
                var target = focus;
                _layer.schedule.Execute(() => target.Focus()).ExecuteLater(20);
            }
        }

        private void OnChoiceClicked(int position)
        {
            if (_runner != null)
            {
                _runner.Choose(position);
            }
        }
    }
}
