using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Runtime.Interaction
{
    /// <summary>
    /// The prompt on screen ("E · Open", with a bar while the button is held). It builds its own UI Toolkit elements,
    /// so it needs only a UIDocument next to it. Assign the Studio UI Kit style sheet in <c>Theme Sheet</c> to take
    /// the look of the rest of your interface; without it a neutral built-in look is used.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UIDocument))]
    [AddComponentMenu("Studio/Interaction/Interaction Prompt View")]
    public sealed class InteractionPromptView : MonoBehaviour
    {
        private const string BaseSheetPath = "StudioInteraction/PromptBase";
        private const string ThemedSheetPath = "StudioInteraction/PromptThemed";
        private const string LockedClass = "sip-card--locked";

        [SerializeField] private Interactor _interactor;
        [SerializeField] private PanelSettings _panelSettings;
        [SerializeField] private StyleSheet _themeSheet;

        private UIDocument _document;
        private PanelSettings _ownedSettings;
        private VisualElement _layer;
        private VisualElement _card;
        private VisualElement _bar;
        private VisualElement _fill;
        private Label _key;
        private Label _text;
        private string _lastKey;
        private string _lastText;
        private bool _lastLocked;
        private bool _lastVisible;
        private float _lastProgress = -1f;
        private bool _lastBarVisible;
        private float _searchTimer;

        public Interactor Interactor
        {
            get => _interactor;
            set => _interactor = value;
        }

        private void OnEnable()
        {
            _document = GetComponent<UIDocument>();
            if (_document.panelSettings == null)
            {
                _document.panelSettings = _panelSettings != null ? _panelSettings : CreateFallbackSettings();
            }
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
            if (_interactor == null)
            {
                _searchTimer -= Time.unscaledDeltaTime;
                if (_searchTimer <= 0f)
                {
                    _searchTimer = 1f;
                    _interactor = FindAnyObjectByType<Interactor>();
                }
            }

            if (!EnsureBuilt())
            {
                return;
            }

            var current = _interactor != null ? _interactor.Current : null;
            if (current == null)
            {
                SetVisible(false);
                return;
            }

            var text = current.GetPrompt(_interactor, out var canInteract);
            var key = canInteract ? _interactor.PromptLabel : string.Empty;

            if (key != _lastKey)
            {
                _lastKey = key;
                _key.text = key;
                _key.style.display = key.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            }

            if (text != _lastText)
            {
                _lastText = text;
                _text.text = text;
            }

            if (canInteract == _lastLocked)
            {
                _lastLocked = !canInteract;
                _card.EnableInClassList(LockedClass, _lastLocked);
            }

            var showBar = canInteract && current.HoldDuration > 0f;
            if (showBar != _lastBarVisible)
            {
                _lastBarVisible = showBar;
                _bar.style.display = showBar ? DisplayStyle.Flex : DisplayStyle.None;
            }

            var progress = showBar ? _interactor.HoldProgress : 0f;
            if (!Mathf.Approximately(progress, _lastProgress))
            {
                _lastProgress = progress;
                _fill.style.width = new Length(progress * 100f, LengthUnit.Percent);
            }

            SetVisible(true);
        }

        private bool EnsureBuilt()
        {
            if (_card != null && _card.panel != null)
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

            AddSheet(root, Resources.Load<StyleSheet>(BaseSheetPath));
            if (_themeSheet != null)
            {
                AddSheet(root, _themeSheet);
                AddSheet(root, Resources.Load<StyleSheet>(ThemedSheetPath));
            }

            _layer = new VisualElement { name = "interaction-prompt" };
            _layer.AddToClassList("sip-layer");
            _layer.pickingMode = PickingMode.Ignore;

            _card = new VisualElement();
            _card.AddToClassList("sip-card");
            _card.pickingMode = PickingMode.Ignore;

            var row = new VisualElement();
            row.AddToClassList("sip-row");
            row.pickingMode = PickingMode.Ignore;

            _key = new Label();
            _key.AddToClassList("sip-key");
            _key.pickingMode = PickingMode.Ignore;

            _text = new Label();
            _text.AddToClassList("sip-text");
            _text.pickingMode = PickingMode.Ignore;

            _bar = new VisualElement();
            _bar.AddToClassList("sip-bar");
            _bar.pickingMode = PickingMode.Ignore;

            _fill = new VisualElement();
            _fill.AddToClassList("sip-bar__fill");
            _fill.pickingMode = PickingMode.Ignore;

            _bar.Add(_fill);
            row.Add(_key);
            row.Add(_text);
            _card.Add(row);
            _card.Add(_bar);
            _layer.Add(_card);
            root.Add(_layer);

            _lastKey = null;
            _lastText = null;
            _lastLocked = false;
            _lastProgress = -1f;
            _lastBarVisible = true;
            _lastVisible = true;
            SetVisible(false);
            return true;
        }

        private void SetVisible(bool visible)
        {
            if (_lastVisible == visible)
            {
                return;
            }

            _lastVisible = visible;
            _layer.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private static void AddSheet(VisualElement root, StyleSheet sheet)
        {
            if (sheet != null && !root.styleSheets.Contains(sheet))
            {
                root.styleSheets.Add(sheet);
            }
        }

        private PanelSettings CreateFallbackSettings()
        {
            _ownedSettings = ScriptableObject.CreateInstance<PanelSettings>();
            _ownedSettings.name = "Interaction Prompt Panel Settings";
            _ownedSettings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            _ownedSettings.referenceResolution = new Vector2Int(1920, 1080);
            _ownedSettings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            _ownedSettings.match = 0.5f;
            return _ownedSettings;
        }
    }
}
