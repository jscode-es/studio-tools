using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.UIElements;

namespace Studio.Runtime.Localization
{
    /// <summary>
    /// Turns a <see cref="DropdownField"/> of a UI Toolkit screen into a language selector. It lists the project's
    /// languages, shows the current one and switches the game when the player picks another.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UIDocument))]
    [AddComponentMenu("Studio/Localization/Language Dropdown")]
    public sealed class LanguageDropdown : MonoBehaviour
    {
        [Tooltip("The Name of the Dropdown element in the UXML.")]
        [SerializeField] private string _elementName = "language";

        private UIDocument _document;
        private DropdownField _dropdown;
        private List<LanguageInfo> _languages = new List<LanguageInfo>();
        private bool _subscribed;

        private void Awake()
        {
            _document = GetComponent<UIDocument>();
        }

        private void OnEnable()
        {
            if (_document == null)
            {
                _document = GetComponent<UIDocument>();
            }

            LanguageSelector.Changed += OnLanguageChanged;
            _subscribed = true;
        }

        private void OnDisable()
        {
            if (_subscribed)
            {
                LanguageSelector.Changed -= OnLanguageChanged;
                _subscribed = false;
            }

            Release();
        }

        private void LateUpdate()
        {
            var root = _document.rootVisualElement;
            if (root == null || !LanguageSelector.IsAvailable || !LocalizationSettings.InitializationOperation.IsDone)
            {
                return;
            }

            if (_dropdown != null && _dropdown.panel != null)
            {
                return;
            }

            Release();
            var dropdown = root.Q<DropdownField>(_elementName);
            if (dropdown == null)
            {
                return;
            }

            _dropdown = dropdown;
            _languages = LanguageSelector.GetAvailable();
            var names = new List<string>(_languages.Count);
            for (var i = 0; i < _languages.Count; i++)
            {
                names.Add(_languages[i].Name);
            }

            _dropdown.choices = names;
            ShowCurrent();
            _dropdown.RegisterValueChangedCallback(OnValueChanged);
        }

        private void OnValueChanged(ChangeEvent<string> evt)
        {
            var index = _dropdown.index;
            if (index >= 0 && index < _languages.Count)
            {
                LanguageSelector.TrySet(_languages[index].Code);
            }
        }

        private void OnLanguageChanged(string code)
        {
            ShowCurrent();
        }

        private void ShowCurrent()
        {
            if (_dropdown == null)
            {
                return;
            }

            var current = LanguageSelector.Current;
            for (var i = 0; i < _languages.Count; i++)
            {
                if (_languages[i].Code == current)
                {
                    _dropdown.SetValueWithoutNotify(_languages[i].Name);
                    return;
                }
            }
        }

        private void Release()
        {
            if (_dropdown != null)
            {
                _dropdown.UnregisterValueChangedCallback(OnValueChanged);
                _dropdown = null;
            }
        }
    }
}
