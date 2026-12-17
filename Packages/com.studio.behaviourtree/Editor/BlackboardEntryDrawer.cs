using Studio.Runtime.AI.BehaviourTree;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.BehaviourTree
{
    /// <summary>Draws a blackboard entry on one line: name, type and only the value field that matches the type.</summary>
    [CustomPropertyDrawer(typeof(BlackboardEntry))]
    public sealed class BlackboardEntryDrawer : PropertyDrawer
    {
        private static readonly string[] s_valueFields = { "BoolValue", "IntValue", "FloatValue", "VectorValue", "ObjectValue" };

        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            var root = new VisualElement();
            root.style.flexDirection = FlexDirection.Row;
            root.style.flexWrap = Wrap.Wrap;
            root.style.alignItems = Align.Center;

            var name = new PropertyField(property.FindPropertyRelative("Name"), string.Empty);
            name.style.width = 110;
            name.style.marginRight = 4;

            var typeProperty = property.FindPropertyRelative("Type");
            var type = new PropertyField(typeProperty, string.Empty);
            type.style.width = 90;
            type.style.marginRight = 4;

            var values = new VisualElement[s_valueFields.Length];
            for (var i = 0; i < s_valueFields.Length; i++)
            {
                var field = new PropertyField(property.FindPropertyRelative(s_valueFields[i]), string.Empty);
                field.style.flexGrow = 1;
                field.style.flexShrink = 1;
                field.style.minWidth = 90;
                values[i] = field;
            }

            root.Add(name);
            root.Add(type);
            foreach (var value in values)
            {
                root.Add(value);
            }

            ShowValueFor(values, typeProperty.enumValueIndex);
            type.RegisterValueChangeCallback(evt => ShowValueFor(values, evt.changedProperty.enumValueIndex));
            return root;
        }

        private static void ShowValueFor(VisualElement[] values, int typeIndex)
        {
            for (var i = 0; i < values.Length; i++)
            {
                values[i].style.display = i == typeIndex ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }
    }
}
