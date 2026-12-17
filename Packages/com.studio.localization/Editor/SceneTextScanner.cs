using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Studio.Runtime.Localization;

namespace Studio.Editor.Modules.Localization
{
    /// <summary>A text of the open scenes that nothing translates.</summary>
    public sealed class UnlocalizedText
    {
        public UnlocalizedText(GameObject target, string path, string kind, string text)
        {
            Target = target;
            Path = path;
            Kind = kind;
            Text = text;
        }

        public GameObject Target { get; }

        /// <summary>The object's path in the hierarchy.</summary>
        public string Path { get; }

        /// <summary>Where the text is: "Text", "TextMeshPro" or "UI Toolkit element 'name'".</summary>
        public string Kind { get; }

        public string Text { get; }
    }

    /// <summary>
    /// Looks in the open scenes for texts that are typed in by hand: uGUI and TextMeshPro texts without a
    /// LocalizeStringEvent next to them, and UI Toolkit labels written in a UXML without a Localized UI Text entry.
    /// </summary>
    public static class SceneTextScanner
    {
        private const string UguiText = "UnityEngine.UI.Text";
        private const string TextMeshProText = "TMPro.TMP_Text";

        public static List<UnlocalizedText> Find()
        {
            var result = new List<UnlocalizedText>();
            for (var s = 0; s < SceneManager.sceneCount; s++)
            {
                var scene = SceneManager.GetSceneAt(s);
                if (!scene.isLoaded)
                {
                    continue;
                }

                foreach (var root in scene.GetRootGameObjects())
                {
                    ScanComponents(root, result);
                    ScanDocuments(root, result);
                }
            }

            return result;
        }

        private static void ScanComponents(GameObject root, List<UnlocalizedText> result)
        {
            foreach (var component in root.GetComponentsInChildren<Component>(true))
            {
                if (component == null)
                {
                    continue;
                }

                var kind = KindOf(component.GetType());
                if (kind == null)
                {
                    continue;
                }

                var text = ReadText(component);
                if (string.IsNullOrWhiteSpace(text) || component.GetComponent<LocalizeStringEvent>() != null)
                {
                    continue;
                }

                result.Add(new UnlocalizedText(component.gameObject, PathOf(component.transform), kind, text.Trim()));
            }
        }

        private static void ScanDocuments(GameObject root, List<UnlocalizedText> result)
        {
            foreach (var document in root.GetComponentsInChildren<UIDocument>(true))
            {
                if (document == null || document.visualTreeAsset == null)
                {
                    continue;
                }

                var path = AssetDatabase.GetAssetPath(document.visualTreeAsset);
                if (string.IsNullOrEmpty(path) || !File.Exists(path))
                {
                    continue;
                }

                var bound = BoundElements(document);
                foreach (var found in UxmlTextScanner.Find(File.ReadAllText(path)))
                {
                    if (found.ElementName.Length > 0 && bound.Contains(found.ElementName))
                    {
                        continue;
                    }

                    var where = found.ElementName.Length > 0 ? "UI Toolkit " + found.ElementType + " '" + found.ElementName + "'" : "UI Toolkit " + found.ElementType + " (no name)";
                    result.Add(new UnlocalizedText(document.gameObject, PathOf(document.transform), where, found.Text));
                }
            }
        }

        private static HashSet<string> BoundElements(UIDocument document)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            var localized = document.GetComponent<LocalizedUiText>();
            if (localized == null)
            {
                return names;
            }

            for (var i = 0; i < localized.Entries.Count; i++)
            {
                if (!string.IsNullOrEmpty(localized.Entries[i].ElementName))
                {
                    names.Add(localized.Entries[i].ElementName);
                }
            }

            return names;
        }

        private static string KindOf(Type type)
        {
            for (var current = type; current != null; current = current.BaseType)
            {
                if (current.FullName == UguiText)
                {
                    return "Text";
                }

                if (current.FullName == TextMeshProText)
                {
                    return "TextMeshPro";
                }
            }

            return null;
        }

        private static string ReadText(Component component)
        {
            var property = component.GetType().GetProperty("text");
            return property != null && property.PropertyType == typeof(string) ? property.GetValue(component) as string : null;
        }

        private static string PathOf(Transform transform)
        {
            var path = transform.name;
            for (var parent = transform.parent; parent != null; parent = parent.parent)
            {
                path = parent.name + "/" + path;
            }

            return path;
        }
    }
}
