using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;
using UnityEngine.UIElements;

namespace Studio.Runtime.Localization
{
    /// <summary>
    /// Connects the texts of a UI Toolkit screen to localization keys. Each entry names an element of the UXML (a
    /// Label, a Button or any other text element) and the key that gives its text; the text changes by itself when the
    /// language changes. Put it next to the <see cref="UIDocument"/>; it works with any UI Toolkit screen, including
    /// the ones of the Studio UI Kit.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UIDocument))]
    [AddComponentMenu("Studio/Localization/Localized UI Text")]
    public sealed class LocalizedUiText : MonoBehaviour
    {
        private const int MaxBindAttempts = 120;

        private static readonly List<LocalizedUiText> s_active = new List<LocalizedUiText>();

        [SerializeField] private List<Entry> _entries = new List<Entry>();

        private UIDocument _document;
        private VisualElement _root;
        private int _attempts;
        private bool _warned;

        /// <summary>One element of the screen and the key of its text.</summary>
        [Serializable]
        public sealed class Entry
        {
            [Tooltip("The Name of the element in the UXML, for example play-button.")]
            [SerializeField] private string _elementName = string.Empty;

            [SerializeField] private LocalizedString _text = new LocalizedString();

            internal TextElement Bound;
            internal LocalizedString.ChangeHandler Handler;

            public string ElementName => _elementName;

            public LocalizedString Text => _text;

            public Entry()
            {
            }

            public Entry(string elementName, LocalizedString text)
            {
                _elementName = elementName ?? string.Empty;
                _text = text ?? new LocalizedString();
            }
        }

        public IReadOnlyList<Entry> Entries => _entries;

        /// <summary>The tables used by the localized texts that are active in the scene.</summary>
        public static List<TableReference> GetActiveTables()
        {
            var tables = new List<TableReference>();
            for (var i = 0; i < s_active.Count; i++)
            {
                var entries = s_active[i]._entries;
                for (var j = 0; j < entries.Count; j++)
                {
                    var text = entries[j].Text;
                    if (text != null && !text.IsEmpty && !tables.Contains(text.TableReference))
                    {
                        tables.Add(text.TableReference);
                    }
                }
            }

            return tables;
        }

        /// <summary>Adds a text from code. It starts working right away if the screen is already on.</summary>
        public void Add(string elementName, LocalizedString text)
        {
            _entries.Add(new Entry(elementName, text));
            _attempts = 0;
        }

        /// <summary>Looks for the elements again and connects the ones that are not connected yet.</summary>
        public void Rebind()
        {
            Unbind();
            _attempts = 0;
            _root = null;
        }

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

            s_active.Add(this);
            Rebind();
        }

        private void OnDisable()
        {
            s_active.Remove(this);
            Unbind();
        }

        private void LateUpdate()
        {
            var root = _document.rootVisualElement;
            if (root == null)
            {
                return;
            }

            if (root != _root)
            {
                Unbind();
                _root = root;
                _attempts = 0;
            }

            if (_attempts >= MaxBindAttempts || !HasUnbound())
            {
                return;
            }

            _attempts++;
            for (var i = 0; i < _entries.Count; i++)
            {
                TryBind(_entries[i]);
            }

            if (_attempts == MaxBindAttempts && HasUnbound())
            {
                WarnAboutMissingElements();
            }
        }

        private bool HasUnbound()
        {
            for (var i = 0; i < _entries.Count; i++)
            {
                var entry = _entries[i];
                if (entry.Bound == null && !string.IsNullOrEmpty(entry.ElementName) && !entry.Text.IsEmpty)
                {
                    return true;
                }
            }

            return false;
        }

        private void TryBind(Entry entry)
        {
            if (entry.Bound != null || string.IsNullOrEmpty(entry.ElementName) || entry.Text.IsEmpty)
            {
                return;
            }

            var element = _root.Q<TextElement>(entry.ElementName);
            if (element == null)
            {
                return;
            }

            entry.Bound = element;
            entry.Handler = value =>
            {
                if (entry.Bound != null)
                {
                    entry.Bound.text = value;
                }
            };
            entry.Text.StringChanged += entry.Handler;
        }

        private void Unbind()
        {
            for (var i = 0; i < _entries.Count; i++)
            {
                var entry = _entries[i];
                if (entry.Handler != null)
                {
                    entry.Text.StringChanged -= entry.Handler;
                }

                entry.Handler = null;
                entry.Bound = null;
            }
        }

        private void WarnAboutMissingElements()
        {
            if (_warned)
            {
                return;
            }

            _warned = true;
            for (var i = 0; i < _entries.Count; i++)
            {
                var entry = _entries[i];
                if (entry.Bound == null && !string.IsNullOrEmpty(entry.ElementName) && !entry.Text.IsEmpty)
                {
                    Debug.LogWarning("Localized UI Text: there is no text element named '" + entry.ElementName + "' in the UI Document.", this);
                }
            }
        }
    }
}
