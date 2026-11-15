// AI-assisted: Claude Code
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MarsMission
{
    /// <summary>
    /// Button behaviour made by <see cref="UIKit.Button"/>: hover scale 1.05, press 0.97, glow on hover,
    /// click and hover sounds, and a disabled state (faded, no click, tooltips still work).
    /// </summary>
    public sealed class KitButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        private const float IdleGlowPrimary = 0.2f;
        private const float HoverGlow = 0.35f;

        /// <summary>Called when the button is clicked while interactable.</summary>
        public Action OnClick;

        /// <summary>The button's text label.</summary>
        public UILabel Label { get; private set; }
        /// <summary>The rounded background image.</summary>
        public Image Fill { get; private set; }
        /// <summary>The 1 px border image.</summary>
        public Image Border { get; private set; }

        private Image glow;
        private Color glowBase;
        private CanvasGroup group;
        private RectTransform rect;
        private bool interactable = true;
        private bool hovered;
        private bool pressed;
        private float scale = 1f;
        private float glowLevel;
        private float idleGlow;

        internal void Init(Image fill, Image border, Image glowImage, UILabel label, bool primary)
        {
            Fill = fill;
            Border = border;
            glow = glowImage;
            glowBase = glowImage.color;
            Label = label;
            idleGlow = primary ? IdleGlowPrimary : 0f;
            glowLevel = idleGlow;
            group = GetComponent<CanvasGroup>();
            rect = (RectTransform)transform;
            ApplyGlow();
        }

        /// <summary>Button text.</summary>
        public string Text
        {
            get => Label.Text;
            set => Label.Text = value;
        }

        /// <summary>When false the button is faded and ignores clicks.</summary>
        public bool Interactable
        {
            get => interactable;
            set
            {
                interactable = value;
                if (group != null) group.alpha = value ? 1f : Style.DisabledAlpha;
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            float k = 1f - Mathf.Exp(-Style.UiSharpness * dt);
            float targetScale = !interactable ? 1f : pressed ? Style.ButtonPressScale : hovered ? Style.ButtonHoverScale : 1f;
            float targetGlow = interactable && hovered ? HoverGlow : idleGlow;
            if (Mathf.Abs(scale - targetScale) > 0.0005f)
            {
                scale = Mathf.Lerp(scale, targetScale, k);
                rect.localScale = new Vector3(scale, scale, 1f);
            }
            if (Mathf.Abs(glowLevel - targetGlow) > 0.002f)
            {
                glowLevel = Mathf.Lerp(glowLevel, targetGlow, k);
                ApplyGlow();
            }
        }

        private void ApplyGlow()
        {
            if (glow != null) glow.color = Palette.WithAlpha(glowBase, glowBase.a * glowLevel);
        }

        private void OnDisable()
        {
            hovered = false;
            pressed = false;
            scale = 1f;
            glowLevel = idleGlow;
            if (rect != null) rect.localScale = Vector3.one;
            ApplyGlow();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            hovered = true;
            if (interactable) AudioSynth.Play(Sfx.UiHover);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            hovered = false;
            pressed = false;
        }

        public void OnPointerDown(PointerEventData eventData) => pressed = true;

        public void OnPointerUp(PointerEventData eventData) => pressed = false;

        public void OnPointerClick(PointerEventData eventData)
        {
            AudioSynth.NotifyUserGesture();
            if (!interactable) return;
            AudioSynth.Play(Sfx.UiClick);
            OnClick?.Invoke();
        }
    }
}
