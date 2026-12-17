using System.Collections.Generic;
using Studio.Editor.Core;
using UnityEngine.UIElements;

namespace Studio.Editor.UI
{
    /// <summary>
    /// Search inside a window made of collapsible sections: the sections that contain the words of the query stay and open,
    /// the others hide, and clearing the query puts every section back as the user had left it.
    /// </summary>
    public static class StudioSections
    {
        private sealed class Remembered
        {
            public bool WasOpen;
        }

        /// <summary>
        /// Filters the <see cref="Foldout"/> children of <paramref name="container"/>. A section matches when the words
        /// of <paramref name="query"/> are in its title, its labels or its buttons. Returns how many sections are shown.
        /// </summary>
        public static int Filter(VisualElement container, string query)
        {
            if (container == null)
            {
                return 0;
            }

            var filtering = !string.IsNullOrWhiteSpace(query);
            var shown = 0;
            foreach (var child in container.Children())
            {
                if (!(child is Foldout foldout))
                {
                    continue;
                }

                if (!filtering)
                {
                    foldout.style.display = DisplayStyle.Flex;
                    if (foldout.userData is Remembered remembered)
                    {
                        foldout.SetValueWithoutNotify(remembered.WasOpen);
                        foldout.userData = null;
                    }

                    shown++;
                    continue;
                }

                var matches = StudioTextFilter.Matches(query, TextsOf(foldout));
                foldout.style.display = matches ? DisplayStyle.Flex : DisplayStyle.None;
                if (matches)
                {
                    if (foldout.userData == null)
                    {
                        foldout.userData = new Remembered { WasOpen = foldout.value };
                    }

                    foldout.SetValueWithoutNotify(true);
                    shown++;
                }
            }

            return shown;
        }

        /// <summary>Every text a person can read in the element: titles, labels of fields and buttons.</summary>
        public static List<string> TextsOf(VisualElement element)
        {
            var texts = new List<string>();
            if (element is Foldout foldout && !string.IsNullOrEmpty(foldout.text))
            {
                texts.Add(foldout.text);
            }

            element.Query<Label>().ForEach(label =>
            {
                if (!string.IsNullOrEmpty(label.text))
                {
                    texts.Add(label.text);
                }
            });
            element.Query<Button>().ForEach(button =>
            {
                if (!string.IsNullOrEmpty(button.text))
                {
                    texts.Add(button.text);
                }
            });
            return texts;
        }
    }
}
