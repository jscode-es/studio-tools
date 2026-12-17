using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UIElements;

namespace Studio.Runtime.UIKit
{
    /// <summary>
    /// Connects the buttons, sliders and toggles of a screen to <see cref="UnityEvent"/>s, so a screen can be wired in the
    /// Inspector without code. It also gives keyboard and gamepad navigation a starting point, runs the game tooltips and
    /// reports the Back / Escape action.
    /// </summary>
    /// <remarks>
    /// Needs a UI Document on the same object. Keyboard and gamepad navigation uses UI Toolkit's own navigation events:
    /// the scene needs an Event System with an input module.
    /// </remarks>
    [RequireComponent(typeof(UIDocument))]
    [AddComponentMenu("Studio/UI/Screen Controller")]
    public sealed class StudioScreenController : MonoBehaviour
    {
        [Serializable]
        public sealed class ButtonBinding
        {
            [Tooltip("The name of the button in the UXML.")]
            public string ElementName;

            public UnityEvent OnClick = new UnityEvent();
        }

        [Serializable]
        public sealed class SliderBinding
        {
            [Tooltip("The name of the slider in the UXML.")]
            public string ElementName;

            public UnityEvent<float> OnChanged = new UnityEvent<float>();
        }

        [Serializable]
        public sealed class ToggleBinding
        {
            [Tooltip("The name of the toggle in the UXML.")]
            public string ElementName;

            public UnityEvent<bool> OnChanged = new UnityEvent<bool>();
        }

        [SerializeField]
        private List<ButtonBinding> _buttons = new List<ButtonBinding>();

        [SerializeField]
        private List<SliderBinding> _sliders = new List<SliderBinding>();

        [SerializeField]
        private List<ToggleBinding> _toggles = new List<ToggleBinding>();

        [Tooltip("Element that gets the focus when the screen is shown. Empty: the first element with the class sk-focus-default, or the first button.")]
        [SerializeField]
        private string _defaultFocus;

        [Tooltip("Hide the screen when the scene starts (for example a pause menu). Show it later with Show().")]
        [SerializeField]
        private bool _startHidden;

        [Tooltip("Set Time.timeScale to 0 while the screen is visible, and restore it when it is hidden.")]
        [SerializeField]
        private bool _pauseTimeWhileVisible;

        [Tooltip("Raised by Escape, the gamepad Back button or the UI Toolkit cancel action.")]
        [SerializeField]
        private UnityEvent _onCancel = new UnityEvent();

        [SerializeField]
        private UnityEvent _onShown = new UnityEvent();

        [SerializeField]
        private UnityEvent _onHidden = new UnityEvent();

        private readonly List<Action> _unbinders = new List<Action>();
        private UIDocument _document;
        private VisualElement _root;
        private bool _visible;
        private bool _visibleInitialized;
        private bool _timePaused;
        private float _previousTimeScale = 1f;

        public bool IsVisible => _visible;

        /// <summary>The root of the screen's visual tree. Null while the component is disabled.</summary>
        public VisualElement Root => _root;

        public UnityEvent OnCancel => _onCancel;

        public UnityEvent OnShown => _onShown;

        public UnityEvent OnHidden => _onHidden;

        /// <summary>Finds an element of the screen by name, for code that needs more than the bindings.</summary>
        public T Find<T>(string elementName) where T : VisualElement
        {
            return _root == null ? null : _root.Q<T>(elementName);
        }

        public void Show()
        {
            _visible = true;
            _visibleInitialized = true;
            ApplyVisibility(true);
        }

        public void Hide()
        {
            _visible = false;
            _visibleInitialized = true;
            ApplyVisibility(true);
        }

        public void Toggle()
        {
            if (_visible)
            {
                Hide();
            }
            else
            {
                Show();
            }
        }

        private void OnEnable()
        {
            _document = GetComponent<UIDocument>();
            _root = _document.rootVisualElement;
            if (_root == null)
            {
                return;
            }

            if (!_visibleInitialized)
            {
                _visible = !_startHidden;
                _visibleInitialized = true;
            }

            Bind();
            StudioTooltip.AttachAll(_root);
            _root.RegisterCallback<NavigationCancelEvent>(OnNavigationCancel);
            ApplyVisibility(false);
        }

        private void OnDisable()
        {
            foreach (var unbind in _unbinders)
            {
                unbind();
            }

            _unbinders.Clear();

            if (_root != null)
            {
                _root.UnregisterCallback<NavigationCancelEvent>(OnNavigationCancel);
            }

            RestoreTime();
            _root = null;
        }

        private void ApplyVisibility(bool raiseEvents)
        {
            if (_root == null)
            {
                return;
            }

            _root.style.display = _visible ? DisplayStyle.Flex : DisplayStyle.None;

            if (_visible)
            {
                if (_pauseTimeWhileVisible && !_timePaused)
                {
                    _previousTimeScale = Time.timeScale;
                    Time.timeScale = 0f;
                    _timePaused = true;
                }

                FocusDefault();
            }
            else
            {
                RestoreTime();
            }

            if (raiseEvents)
            {
                (_visible ? _onShown : _onHidden).Invoke();
            }
        }

        private void RestoreTime()
        {
            if (_timePaused)
            {
                Time.timeScale = _previousTimeScale;
                _timePaused = false;
            }
        }

        private void FocusDefault()
        {
            VisualElement target = null;

            if (!string.IsNullOrEmpty(_defaultFocus))
            {
                target = _root.Q<VisualElement>(_defaultFocus);
            }

            if (target == null)
            {
                target = _root.Q<VisualElement>(className: "sk-focus-default");
            }

            if (target == null)
            {
                target = _root.Q<Button>();
            }

            if (target != null)
            {
                // The layout is not ready in the same frame the screen appears.
                var focusTarget = target;
                _root.schedule.Execute(() => focusTarget.Focus());
            }
        }

        private void OnNavigationCancel(NavigationCancelEvent evt)
        {
            if (!_visible)
            {
                return;
            }

            evt.StopPropagation();
            _onCancel.Invoke();
        }

        private void Bind()
        {
            foreach (var binding in _buttons)
            {
                var button = FindFor<Button>(binding.ElementName, "button");
                if (button == null)
                {
                    continue;
                }

                var current = binding;
                Action handler = () => current.OnClick.Invoke();
                button.clicked += handler;
                _unbinders.Add(() => button.clicked -= handler);
            }

            foreach (var binding in _sliders)
            {
                var slider = FindFor<Slider>(binding.ElementName, "slider");
                if (slider == null)
                {
                    continue;
                }

                var current = binding;
                EventCallback<ChangeEvent<float>> handler = evt => current.OnChanged.Invoke(evt.newValue);
                slider.RegisterValueChangedCallback(handler);
                _unbinders.Add(() => slider.UnregisterValueChangedCallback(handler));
            }

            foreach (var binding in _toggles)
            {
                var toggle = FindFor<Toggle>(binding.ElementName, "toggle");
                if (toggle == null)
                {
                    continue;
                }

                var current = binding;
                EventCallback<ChangeEvent<bool>> handler = evt => current.OnChanged.Invoke(evt.newValue);
                toggle.RegisterValueChangedCallback(handler);
                _unbinders.Add(() => toggle.UnregisterValueChangedCallback(handler));
            }
        }

        private T FindFor<T>(string elementName, string kind) where T : VisualElement
        {
            if (string.IsNullOrEmpty(elementName))
            {
                return null;
            }

            var element = _root.Q<T>(elementName);
            if (element == null)
            {
                Debug.LogWarning($"Screen Controller: there is no {kind} named '{elementName}' in the UXML of '{name}'.", this);
            }

            return element;
        }
    }
}
