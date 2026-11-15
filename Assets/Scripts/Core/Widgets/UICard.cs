// AI-assisted: Claude Code
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MarsMission
{
    /// <summary>
    /// A glass card made by <see cref="UIKit.Card"/>. Selectable cards scale slightly on hover and glow when selected.
    /// </summary>
    public sealed class UICard : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        private const float SelectedGlow = 0.9f;
        private const float HoverGlow = 0.4f;

        /// <summary>Called when a selectable, interactable card is clicked.</summary>
        public Action<UICard> OnClick;

        public UILabel Title { get; private set; }
        public UILabel Body { get; private set; }
        public Image Fill { get; private set; }

        private Image border;
        private Image glow;
        private CanvasGroup group;
        private RectTransform rect;
        private bool selectable;
        private bool selected;
        private bool hovered;
        private bool interactable = true;
        private float scale = 1f;
        private float glowLevel;

        internal void Init(Image fill, Image borderImage, Image glowImage, UILabel title, UILabel body, bool canSelect)
        {
            Fill = fill;
            border = borderImage;
            glow = glowImage;
            Title = title;
            Body = body;
            selectable = canSelect;
            group = GetComponent<CanvasGroup>();
            rect = (RectTransform)transform;
            Refresh();
        }

        /// <summary>Selected cards get a bright border and a cyan glow.</summary>
        public bool Selected
        {
            get => selected;
            set { selected = value; Refresh(); }
        }

        /// <summary>When false the card is faded and ignores clicks (tooltips still work).</summary>
        public bool Interactable
        {
            get => interactable;
            set
            {
                interactable = value;
                if (group != null) group.alpha = value ? 1f : Style.DisabledAlpha;
            }
        }

        private void Refresh()
        {
            if (border != null) border.color = selected ? Palette.Cyan : Palette.CyanBorderDim;
            ApplyGlow();
        }

        private void ApplyGlow()
        {
            if (glow != null) glow.color = Palette.WithAlpha(Palette.Cyan, glowLevel * Palette.UiGlowMax);
        }

        private void Update()
        {
            float k = 1f - Mathf.Exp(-Style.UiSharpness * Time.unscaledDeltaTime);
            bool live = selectable && interactable;
            float targetGlow = selected ? SelectedGlow : live && hovered ? HoverGlow : 0f;
            float targetScale = live && hovered ? Style.CardHoverScale : 1f;
            if (Mathf.Abs(glowLevel - targetGlow) > 0.002f)
            {
                glowLevel = Mathf.Lerp(glowLevel, targetGlow, k);
                ApplyGlow();
            }
            if (Mathf.Abs(scale - targetScale) > 0.0005f)
            {
                scale = Mathf.Lerp(scale, targetScale, k);
                rect.localScale = new Vector3(scale, scale, 1f);
            }
        }

        private void OnDisable()
        {
            hovered = false;
            scale = 1f;
            if (rect != null) rect.localScale = Vector3.one;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            hovered = true;
            if (selectable && interactable) AudioSynth.Play(Sfx.UiHover);
        }

        public void OnPointerExit(PointerEventData eventData) => hovered = false;

        public void OnPointerClick(PointerEventData eventData)
        {
            AudioSynth.NotifyUserGesture();
            if (!selectable || !interactable) return;
            AudioSynth.Play(Sfx.UiClick);
            OnClick?.Invoke(this);
        }
    }
}
