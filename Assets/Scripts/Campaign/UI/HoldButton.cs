// AI-assisted: Claude Code
using UnityEngine;
using UnityEngine.EventSystems;

namespace MarsMission
{
    /// <summary>An on-screen button that holds a GameKey while pressed (touch controls).</summary>
    public sealed class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public GameKey Key;
        public void OnPointerDown(PointerEventData e) => InputShim.SetVirtual(Key, true);
        public void OnPointerUp(PointerEventData e) => InputShim.SetVirtual(Key, false);
        public void OnPointerExit(PointerEventData e) => InputShim.SetVirtual(Key, false);
        private void OnDisable() => InputShim.SetVirtual(Key, false);
    }
}
