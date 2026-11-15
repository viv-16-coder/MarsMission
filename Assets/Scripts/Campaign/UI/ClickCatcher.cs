// AI-assisted: Claude Code
using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace MarsMission
{
    /// <summary>Reports clicks and drags on a UI rect (used for click-to-move and brush minigames).</summary>
    public sealed class ClickCatcher : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        /// <summary>Local position inside this rect (from its pivot) when pressed.</summary>
        public Action<Vector2> OnDown;
        public Action<Vector2> OnDragTo;
        public Action OnUp;

        private Vector2 Local(PointerEventData e)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, e.position, e.pressEventCamera, out var p);
            return p;
        }

        public void OnPointerDown(PointerEventData e) => OnDown?.Invoke(Local(e));
        public void OnDrag(PointerEventData e) => OnDragTo?.Invoke(Local(e));
        public void OnPointerUp(PointerEventData e) => OnUp?.Invoke();
    }
}
