using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Studio.Editor.Modules.Workspace
{
    /// <summary>
    /// Draws the Workspace marks in the Hierarchy window: section headers for separator objects and a tint and an icon for
    /// the objects that match a rule. It only draws; it never changes a scene.
    /// </summary>
    [InitializeOnLoad]
    internal static class WorkspaceHierarchy
    {
        private const double CacheSeconds = 0.5d;
        private const float TintAlpha = 0.2f;
        private const float IconSize = 16f;

        private static readonly Dictionary<GameObject, WorkspaceObjectInfo> s_cache = new Dictionary<GameObject, WorkspaceObjectInfo>();
        private static readonly Dictionary<string, Texture2D> s_icons = new Dictionary<string, Texture2D>();
        private static readonly List<string> s_componentNames = new List<string>();
        private static readonly List<Component> s_components = new List<Component>();
        private static double s_cacheTime;
        private static GUIStyle s_headerStyle;

        static WorkspaceHierarchy()
        {
#if STUDIO_HIERARCHY_ENTITYID
            EditorApplication.hierarchyWindowItemByEntityIdOnGUI += OnItemGUI;
#else
            EditorApplication.hierarchyWindowItemOnGUI += OnItemGUI;
#endif
        }

#if STUDIO_HIERARCHY_ENTITYID
        private static void OnItemGUI(EntityId entityId, Rect rect)
        {
            Draw(EditorUtility.EntityIdToObject(entityId) as GameObject, rect);
        }
#else
        private static void OnItemGUI(int instanceId, Rect rect)
        {
            Draw(EditorUtility.InstanceIDToObject(instanceId) as GameObject, rect);
        }
#endif

        private static void Draw(GameObject gameObject, Rect rect)
        {
            if (Event.current.type != EventType.Repaint || gameObject == null)
            {
                return;
            }

            var settings = WorkspaceSettings.instance;
            if (settings.Separators && WorkspaceSeparator.TryParse(gameObject.name, out var title))
            {
                DrawHeader(rect, title, settings.SeparatorColor, Selection.Contains(gameObject));
                return;
            }

            if (!settings.DecorateHierarchy)
            {
                return;
            }

            var rule = WorkspaceRuleMatcher.Find(settings.Rules, Describe(gameObject, settings));
            if (rule == null)
            {
                return;
            }

            var tint = rule.color;
            tint.a = TintAlpha;
            EditorGUI.DrawRect(rect, tint);

            var icon = IconFor(rule.icon);
            if (icon != null)
            {
                var iconRect = new Rect(rect.xMax - IconSize - 2f, rect.y + (rect.height - IconSize) * 0.5f, IconSize, IconSize);
                GUI.DrawTexture(iconRect, icon, ScaleMode.ScaleToFit);
            }
        }

        private static void DrawHeader(Rect rect, string title, Color color, bool selected)
        {
            if (s_headerStyle == null)
            {
                s_headerStyle = new GUIStyle(EditorStyles.boldLabel)
                {
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = Color.white },
                };
            }

            var full = new Rect(0f, rect.y, rect.xMax + 200f, rect.height);
            var background = selected ? Color.Lerp(color, Color.white, 0.2f) : color;
            EditorGUI.DrawRect(full, background);
            if (title.Length > 0)
            {
                GUI.Label(full, title.ToUpperInvariant(), s_headerStyle);
            }
        }

        private static WorkspaceObjectInfo Describe(GameObject gameObject, WorkspaceSettings settings)
        {
            var now = EditorApplication.timeSinceStartup;
            if (now - s_cacheTime > CacheSeconds)
            {
                s_cache.Clear();
                s_cacheTime = now;
            }

            if (s_cache.TryGetValue(gameObject, out var cached))
            {
                return cached;
            }

            IReadOnlyList<string> components = null;
            if (WorkspaceRuleMatcher.NeedsComponents(settings.Rules))
            {
                s_components.Clear();
                s_componentNames.Clear();
                gameObject.GetComponents(s_components);
                for (var i = 0; i < s_components.Count; i++)
                {
                    if (s_components[i] != null)
                    {
                        s_componentNames.Add(s_components[i].GetType().Name);
                    }
                }

                components = s_componentNames.ToArray();
            }

            var info = new WorkspaceObjectInfo(gameObject.name, gameObject.tag, LayerMask.LayerToName(gameObject.layer), components);
            s_cache[gameObject] = info;
            return info;
        }

        private static Texture2D IconFor(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return null;
            }

            if (!s_icons.TryGetValue(name, out var icon) || icon == null)
            {
                icon = EditorGUIUtility.FindTexture(name);
                s_icons[name] = icon;
            }

            return icon;
        }
    }
}
