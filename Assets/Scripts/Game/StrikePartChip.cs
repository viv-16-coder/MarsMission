// AI-assisted: Claude Code
using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace MarsMission
{
    /// <summary>
    /// A repair part in the Strike inventory tray. Drag it onto the hull breach (or just click it) to place it.
    /// Dropped anywhere else, it glides back to its slot.
    /// </summary>
    public sealed class StrikePartChip : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        private const float ReturnSeconds = 0.25f;
        private const float DragScale = 1.15f;

        /// <summary>The breach rect that accepts the drop.</summary>
        public RectTransform DropTarget;
        /// <summary>Called once when the part is placed on the breach.</summary>
        public Action<StrikePartChip> OnPlaced;

        private RectTransform rect;
        private RectTransform parent;
        private Vector2 home;
        private bool dragging;
        private bool placed;

        private void Awake()
        {
            rect = (RectTransform)transform;
            parent = rect.parent as RectTransform;
        }

        /// <summary>Sets the slot position the chip returns to.</summary>
        public void SetHome(Vector2 anchoredPosition)
        {
            home = anchoredPosition;
            if (!dragging) rect.anchoredPosition = home;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (placed) return;
            dragging = true;
            rect.SetAsLastSibling();
            rect.localScale = new Vector3(DragScale, DragScale, 1f);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!dragging || parent == null) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, eventData.position, eventData.pressEventCamera, out var local))
            {
                // Chips are anchored to the parent's bottom-left corner.
                rect.anchoredPosition = local - parent.rect.min;
            }
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!dragging) return;
            dragging = false;
            rect.localScale = Vector3.one;
            if (DropTarget != null && RectTransformUtility.RectangleContainsScreenPoint(DropTarget, eventData.position, eventData.pressEventCamera))
            {
                Place();
                return;
            }
            var from = rect.anchoredPosition;
            Tween.To(0f, 1f, ReturnSeconds, Ease.OutCubic, t =>
            {
                if (rect != null && !dragging && !placed) rect.anchoredPosition = Vector2.Lerp(from, home, t);
            });
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!eventData.dragging) Place();
        }

        private void Place()
        {
            if (placed) return;
            placed = true;
            OnPlaced?.Invoke(this);
        }
    }
}
