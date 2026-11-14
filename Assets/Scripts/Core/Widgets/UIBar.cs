// AI-assisted: Claude Code
using UnityEngine;
using UnityEngine.UI;

namespace MarsMission
{
    /// <summary>
    /// A labelled resource bar made by <see cref="UIKit.Bar"/>. The fill lerps smoothly, the readout counts up,
    /// and below <see cref="WarnBelow"/> (25 percent by default) the fill pulses in the danger colour.
    /// </summary>
    public sealed class UIBar : MonoBehaviour
    {
        private const float WarningPulseSpeed = 3f;
        private const float SnapEpsilon = 0.0005f;

        /// <summary>Warn when the fraction is below this (default 0.25). Set to 0 to disable.</summary>
        public float WarnBelow = Style.WarningFraction;
        /// <summary>Warn when the fraction is above this (default off). Use for loads such as mass.</summary>
        public float WarnAbove = 2f;
        /// <summary>If true the readout shows "value / max"; otherwise a percentage.</summary>
        public bool ShowValueAndMax;
        /// <summary>Text appended to the readout in value mode (for example " units").</summary>
        public string Suffix = string.Empty;

        /// <summary>The bar's name label.</summary>
        public UILabel NameLabel { get; private set; }
        /// <summary>The numeric readout label.</summary>
        public UILabel Readout { get; private set; }

        private RectTransform fillRect;
        private Image fill;
        private Gradient gradient;
        private float targetValue;
        private float maxValue = 1f;
        private float shownValue;
        private int lastReadoutKey = int.MinValue;
        private float time;

        internal void Init(UILabel nameLabel, UILabel readout, RectTransform fillRt, Image fillImage, Gradient g)
        {
            NameLabel = nameLabel;
            Readout = readout;
            fillRect = fillRt;
            fill = fillImage;
            gradient = g;
            Apply();
        }

        /// <summary>Sets the target value and maximum; the bar animates towards it.</summary>
        public void SetValue(float value, float max)
        {
            targetValue = value;
            maxValue = Mathf.Max(0.0001f, max);
        }

        /// <summary>Sets the value and jumps straight to it with no animation.</summary>
        public void SetInstant(float value, float max)
        {
            SetValue(value, max);
            shownValue = targetValue;
            Apply();
        }

        /// <summary>The current target fraction (value / max, clamped 0..1).</summary>
        public float Fraction => Mathf.Clamp01(targetValue / maxValue);

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            time += dt;
            if (Mathf.Abs(shownValue - targetValue) > SnapEpsilon * maxValue)
            {
                shownValue = Mathf.Lerp(shownValue, targetValue, 1f - Mathf.Exp(-Style.UiSharpness * 0.5f * dt));
            }
            else
            {
                shownValue = targetValue;
            }
            Apply();
        }

        private void Apply()
        {
            if (fill == null) return;
            float frac = Mathf.Clamp01(shownValue / maxValue);
            fillRect.anchorMax = new Vector2(frac, 1f);
            fill.enabled = frac > 0.001f;

            bool warning = frac < WarnBelow || frac > WarnAbove;
            var color = gradient.Evaluate(frac);
            if (warning)
            {
                float wave = 0.5f + 0.5f * Mathf.Sin(time * WarningPulseSpeed * Mathf.PI * 2f);
                color = Color.Lerp(color, Palette.Danger, 0.5f + 0.5f * wave);
            }
            fill.color = color;

            int key = ShowValueAndMax ? Mathf.RoundToInt(shownValue) * 100000 + Mathf.RoundToInt(maxValue) : Mathf.RoundToInt(frac * 100f);
            key = warning ? -key - 1 : key;
            if (key == lastReadoutKey || Readout == null) return;
            lastReadoutKey = key;
            Readout.Text = ShowValueAndMax
                ? Mathf.RoundToInt(shownValue) + " / " + Mathf.RoundToInt(maxValue) + Suffix
                : Mathf.RoundToInt(frac * 100f) + "%";
            Readout.Color = warning ? Palette.Danger : Palette.Text;
        }
    }
}
