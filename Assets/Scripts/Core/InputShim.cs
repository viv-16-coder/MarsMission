// AI-assisted: Claude Code
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace MarsMission
{
    /// <summary>Keys the game uses, independent of the active input backend.</summary>
    public enum GameKey { Left, Right, Up, Down, Interact, Drop, Map, Windows, Dashboard, Pause, Thrust, Audit,
        Slot1, Slot2, Slot3, Slot4, Slot5, Slot6, Labels, Objective, ZoomIn, ZoomOut }

    /// <summary>
    /// Keyboard and pointer access that works under the new Input System or the legacy Input Manager.
    /// On-screen touch buttons feed the same keys through SetVirtual.
    /// </summary>
    public static class InputShim
    {
        private static readonly bool[] virtualHeld = new bool[32];
        private static readonly bool[] virtualPressed = new bool[32];

        /// <summary>Holds or releases a key from an on-screen button.</summary>
        public static void SetVirtual(GameKey key, bool held)
        {
            if (held && !virtualHeld[(int)key]) virtualPressed[(int)key] = true;
            virtualHeld[(int)key] = held;
        }

        /// <summary>Call once at the end of each frame (done by the screen manager tick owner).</summary>
        public static void EndFrame()
        {
            for (int i = 0; i < virtualPressed.Length; i++) virtualPressed[i] = false;
        }

        /// <summary>True while the key is held.</summary>
        public static bool Held(GameKey key) => virtualHeld[(int)key] || Raw(key, false);

        /// <summary>True on the frame the key went down.</summary>
        public static bool Pressed(GameKey key) => virtualPressed[(int)key] || Raw(key, true);

        /// <summary>-1, 0 or +1 from Left/Right.</summary>
        public static float Horizontal => (Held(GameKey.Right) ? 1f : 0f) - (Held(GameKey.Left) ? 1f : 0f);

        /// <summary>-1, 0 or +1 from Down/Up.</summary>
        public static float Vertical => (Held(GameKey.Up) ? 1f : 0f) - (Held(GameKey.Down) ? 1f : 0f);

#if ENABLE_INPUT_SYSTEM
        private static bool K(UnityEngine.InputSystem.Controls.KeyControl k, bool down) => k != null && (down ? k.wasPressedThisFrame : k.isPressed);

        private static bool Raw(GameKey key, bool down)
        {
            var kb = Keyboard.current;
            if (kb == null) return false;
            switch (key)
            {
                case GameKey.Left: return K(kb.aKey, down) || K(kb.leftArrowKey, down);
                case GameKey.Right: return K(kb.dKey, down) || K(kb.rightArrowKey, down);
                case GameKey.Up: return K(kb.wKey, down) || K(kb.upArrowKey, down);
                case GameKey.Down: return K(kb.sKey, down) || K(kb.downArrowKey, down);
                case GameKey.Interact: return K(kb.eKey, down) || K(kb.spaceKey, down);
                case GameKey.Thrust: return K(kb.wKey, down) || K(kb.upArrowKey, down) || K(kb.spaceKey, down);
                case GameKey.Drop: return K(kb.qKey, down);
                case GameKey.Map: return K(kb.mKey, down);
                case GameKey.Windows: return K(kb.vKey, down);
                case GameKey.Dashboard: return K(kb.tabKey, down);
                case GameKey.Pause: return K(kb.escapeKey, down) || K(kb.pKey, down);
                case GameKey.Audit: return K(kb.f9Key, down);
                case GameKey.Labels: return K(kb.lKey, down);
                case GameKey.Objective: return K(kb.oKey, down);
                case GameKey.ZoomIn: return K(kb.equalsKey, down) || K(kb.numpadPlusKey, down);
                case GameKey.ZoomOut: return K(kb.minusKey, down) || K(kb.numpadMinusKey, down);
                case GameKey.Slot1: return K(kb.digit1Key, down);
                case GameKey.Slot2: return K(kb.digit2Key, down);
                case GameKey.Slot3: return K(kb.digit3Key, down);
                case GameKey.Slot4: return K(kb.digit4Key, down);
                case GameKey.Slot5: return K(kb.digit5Key, down);
                case GameKey.Slot6: return K(kb.digit6Key, down);
                default: return false;
            }
        }

        /// <summary>Pointer position in screen pixels.</summary>
        public static Vector2 PointerPosition
        {
            get
            {
                if (Mouse.current != null) return Mouse.current.position.ReadValue();
                if (Touchscreen.current != null) return Touchscreen.current.primaryTouch.position.ReadValue();
                return Vector2.zero;
            }
        }

        /// <summary>Mouse wheel movement this frame (positive = away from you).</summary>
        public static float Scroll => Mouse.current != null ? Mathf.Clamp(Mouse.current.scroll.ReadValue().y, -1f, 1f) : 0f;

        /// <summary>True while the primary button or a touch is down.</summary>
        public static bool PointerHeld =>
            (Mouse.current != null && Mouse.current.leftButton.isPressed) ||
            (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed);

        /// <summary>True on the frame the primary button or a touch went down.</summary>
        public static bool PointerPressed =>
            (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) ||
            (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame);
#else
        private static bool G(KeyCode k, bool down) => down ? Input.GetKeyDown(k) : Input.GetKey(k);

        private static bool Raw(GameKey key, bool down)
        {
            switch (key)
            {
                case GameKey.Left: return G(KeyCode.A, down) || G(KeyCode.LeftArrow, down);
                case GameKey.Right: return G(KeyCode.D, down) || G(KeyCode.RightArrow, down);
                case GameKey.Up: return G(KeyCode.W, down) || G(KeyCode.UpArrow, down);
                case GameKey.Down: return G(KeyCode.S, down) || G(KeyCode.DownArrow, down);
                case GameKey.Interact: return G(KeyCode.E, down) || G(KeyCode.Space, down);
                case GameKey.Thrust: return G(KeyCode.W, down) || G(KeyCode.UpArrow, down) || G(KeyCode.Space, down);
                case GameKey.Drop: return G(KeyCode.Q, down);
                case GameKey.Map: return G(KeyCode.M, down);
                case GameKey.Windows: return G(KeyCode.V, down);
                case GameKey.Dashboard: return G(KeyCode.Tab, down);
                case GameKey.Pause: return G(KeyCode.Escape, down) || G(KeyCode.P, down);
                case GameKey.Audit: return G(KeyCode.F9, down);
                case GameKey.Labels: return G(KeyCode.L, down);
                case GameKey.Objective: return G(KeyCode.O, down);
                case GameKey.ZoomIn: return G(KeyCode.Equals, down) || G(KeyCode.KeypadPlus, down);
                case GameKey.ZoomOut: return G(KeyCode.Minus, down) || G(KeyCode.KeypadMinus, down);
                case GameKey.Slot1: return G(KeyCode.Alpha1, down);
                case GameKey.Slot2: return G(KeyCode.Alpha2, down);
                case GameKey.Slot3: return G(KeyCode.Alpha3, down);
                case GameKey.Slot4: return G(KeyCode.Alpha4, down);
                case GameKey.Slot5: return G(KeyCode.Alpha5, down);
                case GameKey.Slot6: return G(KeyCode.Alpha6, down);
                default: return false;
            }
        }

        public static Vector2 PointerPosition => Input.mousePosition;
        public static float Scroll => Mathf.Clamp(Input.mouseScrollDelta.y, -1f, 1f);
        public static bool PointerHeld => Input.GetMouseButton(0);
        public static bool PointerPressed => Input.GetMouseButtonDown(0);
#endif
    }
}
