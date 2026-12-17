using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Runtime.UIKit
{
    /// <summary>
    /// A bar that shows a value out of a maximum and turns yellow, then red, as it gets low.
    /// Use it in UXML as <c>&lt;sk:StudioHealthBar value="60" max-value="100" /&gt;</c> (with <c>xmlns:sk="Studio.Runtime.UIKit"</c>),
    /// or from code with <see cref="SetValue"/>. Colors and sizes come from the theme variables.
    /// </summary>
    [UxmlElement]
    public partial class StudioHealthBar : VisualElement
    {
        private readonly VisualElement _fill;
        private readonly Label _label;
        private float _value = 100f;
        private float _maxValue = 100f;
        private float _lowThreshold = 0.5f;
        private float _criticalThreshold = 0.25f;
        private bool _showLabel = true;

        public StudioHealthBar()
        {
            AddToClassList("sk-healthbar");

            _fill = new VisualElement { name = "fill", pickingMode = PickingMode.Ignore };
            _fill.AddToClassList("sk-healthbar__fill");
            Add(_fill);

            _label = new Label { name = "label", pickingMode = PickingMode.Ignore };
            _label.AddToClassList("sk-healthbar__label");
            Add(_label);

            Refresh();
        }

        [UxmlAttribute("value")]
        public float Value
        {
            get => _value;
            set
            {
                _value = value;
                Refresh();
            }
        }

        [UxmlAttribute("max-value")]
        public float MaxValue
        {
            get => _maxValue;
            set
            {
                _maxValue = value;
                Refresh();
            }
        }

        [UxmlAttribute("low-threshold")]
        public float LowThreshold
        {
            get => _lowThreshold;
            set
            {
                _lowThreshold = value;
                Refresh();
            }
        }

        [UxmlAttribute("critical-threshold")]
        public float CriticalThreshold
        {
            get => _criticalThreshold;
            set
            {
                _criticalThreshold = value;
                Refresh();
            }
        }

        [UxmlAttribute("show-label")]
        public bool ShowLabel
        {
            get => _showLabel;
            set
            {
                _showLabel = value;
                Refresh();
            }
        }

        public float Fraction => HealthBarState.Fraction(_value, _maxValue);

        public HealthLevel Level => HealthBarState.Classify(Fraction, _lowThreshold, _criticalThreshold);

        /// <summary>Sets the current and the maximum value at once.</summary>
        public void SetValue(float value, float maxValue)
        {
            _value = value;
            _maxValue = maxValue;
            Refresh();
        }

        private void Refresh()
        {
            var fraction = Fraction;
            _fill.style.width = new Length(fraction * 100f, LengthUnit.Percent);

            var level = Level;
            EnableInClassList("sk-healthbar--low", level == HealthLevel.Low);
            EnableInClassList("sk-healthbar--critical", level == HealthLevel.Critical);

            _label.style.display = _showLabel ? DisplayStyle.Flex : DisplayStyle.None;
            _label.text = Mathf.CeilToInt(Mathf.Max(0f, _value)) + " / " + Mathf.CeilToInt(Mathf.Max(0f, _maxValue));
        }
    }
}
