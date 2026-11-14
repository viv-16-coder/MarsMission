// AI-assisted: Claude Code
using UnityEngine;
using UnityEngine.EventSystems;

namespace MarsMission
{
    /// <summary>Shows a shared tooltip above this UI object while the pointer is over it. Added by <see cref="UIKit.Tooltip"/>.</summary>
    public sealed class UITooltip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        /// <summary>The tooltip text ("Why this matters" and similar).</summary>
        public string Text;

        public void OnPointerEnter(PointerEventData eventData) => UIKit.ShowTooltip(this, Text, (RectTransform)transform);

        public void OnPointerExit(PointerEventData eventData) => UIKit.HideTooltip(this);

        private void OnDisable() => UIKit.HideTooltip(this);
    }
}
