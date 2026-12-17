using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.AssetValidator
{
    /// <summary>
    /// Draws one required import setting as a setting picker and a value control that fits it: a toggle, a list of
    /// names or a size. Without it the value would be a bare number.
    /// </summary>
    [CustomPropertyDrawer(typeof(ImportExpectation))]
    internal sealed class ImportExpectationDrawer : PropertyDrawer
    {
        private const int DefaultTextureSize = 2048;

        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            var settingProperty = property.FindPropertyRelative(nameof(ImportExpectation.Setting));
            var valueProperty = property.FindPropertyRelative(nameof(ImportExpectation.Value));

            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;

            var settingField = new PropertyField(settingProperty, string.Empty);
            settingField.style.flexGrow = 1f;
            settingField.style.flexBasis = 0f;
            row.Add(settingField);

            var host = new VisualElement();
            host.style.flexGrow = 1f;
            host.style.flexBasis = 0f;
            row.Add(host);

            Rebuild(host, settingProperty, valueProperty);
            row.TrackPropertyValue(settingProperty, _ =>
            {
                var setting = (ImportSetting)settingProperty.intValue;
                if (!ImportSettingInfo.IsValid(setting, valueProperty.intValue))
                {
                    valueProperty.intValue = setting == ImportSetting.TextureMaxSize ? DefaultTextureSize : 0;
                    valueProperty.serializedObject.ApplyModifiedProperties();
                }

                Rebuild(host, settingProperty, valueProperty);
            });
            return row;
        }

        private static void Rebuild(VisualElement host, SerializedProperty settingProperty, SerializedProperty valueProperty)
        {
            host.Clear();
            var setting = (ImportSetting)settingProperty.intValue;
            if (!ImportSettingInfo.IsDefined(setting))
            {
                host.Add(new Label("Unknown setting"));
                return;
            }

            switch (ImportSettingInfo.ValueKindOf(setting))
            {
                case ImportValueKind.Toggle:
                    var toggle = new Toggle { value = valueProperty.intValue != 0 };
                    toggle.RegisterValueChangedCallback(evt => Write(valueProperty, evt.newValue ? 1 : 0));
                    host.Add(toggle);
                    break;

                case ImportValueKind.Size:
                    var sizes = new List<string>();
                    for (var size = ImportSettingInfo.MinTextureSize; size <= ImportSettingInfo.MaxTextureSize; size *= 2)
                    {
                        sizes.Add(size.ToString(CultureInfo.InvariantCulture));
                    }

                    var sizeField = new DropdownField(sizes, 0);
                    sizeField.SetValueWithoutNotify(valueProperty.intValue.ToString(CultureInfo.InvariantCulture));
                    sizeField.RegisterValueChangedCallback(evt =>
                    {
                        if (int.TryParse(evt.newValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out var chosen))
                        {
                            Write(valueProperty, chosen);
                        }
                    });
                    host.Add(sizeField);
                    break;

                default:
                    var names = new List<string>(ImportSettingInfo.Choices(setting));
                    var index = valueProperty.intValue >= 0 && valueProperty.intValue < names.Count ? valueProperty.intValue : 0;
                    var choice = new DropdownField(names, index);
                    choice.RegisterValueChangedCallback(evt => Write(valueProperty, names.IndexOf(evt.newValue)));
                    host.Add(choice);
                    break;
            }
        }

        private static void Write(SerializedProperty valueProperty, int value)
        {
            if (value < 0)
            {
                return;
            }

            valueProperty.intValue = value;
            valueProperty.serializedObject.ApplyModifiedProperties();
        }
    }
}
