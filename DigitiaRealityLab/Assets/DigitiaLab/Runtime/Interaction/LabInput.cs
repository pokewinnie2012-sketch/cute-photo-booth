#if ENABLE_INPUT_SYSTEM && DIGITIA_INPUT_SYSTEM
#define DIGITIA_USE_NEW_INPUT
#endif
using UnityEngine;
#if DIGITIA_USE_NEW_INPUT
using UnityEngine.InputSystem;
#endif

namespace Digitia.Lab.Interaction
{
    /// <summary>Keys used by the laboratory. Kept small so it maps cleanly onto either input backend.</summary>
    public enum LabKey
    {
        W, A, S, D, Q, E, Space, LeftShift, LeftCtrl, Tab, Escape,
        P, R, F, H, G, Delete, Period, LeftBracket, RightBracket,
        Alpha1, Alpha2, Alpha3, Alpha4, F1
    }

    /// <summary>
    /// Thin keyboard/mouse facade that works with the legacy Input Manager and with the
    /// Input System package, whichever the project has enabled. Mouse coordinates are in
    /// screen pixels (origin bottom-left), deltas in pixels, scroll in "notches".
    /// </summary>
    public static class LabInput
    {
#if !DIGITIA_USE_NEW_INPUT && !ENABLE_LEGACY_INPUT_MANAGER
        [RuntimeInitializeOnLoadMethod]
        static void ReportMissingInput() => Debug.LogError(
            "[DigitiaLab] No usable input backend. Set Project Settings > Player > Active Input Handling to 'Both' " +
            "(or install the Input System package).");
#endif

        public static bool GetKey(LabKey key)
        {
#if DIGITIA_USE_NEW_INPUT
            var kb = Keyboard.current;
            return kb != null && kb[ToKey(key)].isPressed;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKey(ToKeyCode(key));
#else
            return false;
#endif
        }

        public static bool GetKeyDown(LabKey key)
        {
#if DIGITIA_USE_NEW_INPUT
            var kb = Keyboard.current;
            return kb != null && kb[ToKey(key)].wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(ToKeyCode(key));
#else
            return false;
#endif
        }

        /// <summary>0 = left, 1 = right, 2 = middle.</summary>
        public static bool GetMouseButton(int button)
        {
#if DIGITIA_USE_NEW_INPUT
            var b = MouseButton(button);
            return b != null && b.isPressed;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetMouseButton(button);
#else
            return false;
#endif
        }

        public static bool GetMouseButtonDown(int button)
        {
#if DIGITIA_USE_NEW_INPUT
            var b = MouseButton(button);
            return b != null && b.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetMouseButtonDown(button);
#else
            return false;
#endif
        }

        public static bool GetMouseButtonUp(int button)
        {
#if DIGITIA_USE_NEW_INPUT
            var b = MouseButton(button);
            return b != null && b.wasReleasedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetMouseButtonUp(button);
#else
            return false;
#endif
        }

        public static Vector2 MousePosition
        {
            get
            {
#if DIGITIA_USE_NEW_INPUT
                return Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
#elif ENABLE_LEGACY_INPUT_MANAGER
                return Input.mousePosition;
#else
                return Vector2.zero;
#endif
            }
        }

        /// <summary>Mouse movement this frame in (approximate) pixels. Works while the cursor is locked.</summary>
        public static Vector2 MouseDelta
        {
            get
            {
#if DIGITIA_USE_NEW_INPUT
                return Mouse.current != null ? Mouse.current.delta.ReadValue() : Vector2.zero;
#elif ENABLE_LEGACY_INPUT_MANAGER
                // Default Input Manager axes are pixel delta * 0.1.
                return new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 10f;
#else
                return Vector2.zero;
#endif
            }
        }

        /// <summary>Vertical scroll in notches (positive = away from user).</summary>
        public static float ScrollDelta
        {
            get
            {
#if DIGITIA_USE_NEW_INPUT
                if (Mouse.current == null) return 0f;
                float y = Mouse.current.scroll.ReadValue().y;
                return Mathf.Abs(y) > 10f ? y / 120f : y;
#elif ENABLE_LEGACY_INPUT_MANAGER
                return Input.mouseScrollDelta.y;
#else
                return 0f;
#endif
            }
        }

#if DIGITIA_USE_NEW_INPUT
        static UnityEngine.InputSystem.Controls.ButtonControl MouseButton(int button)
        {
            var m = Mouse.current;
            if (m == null) return null;
            switch (button)
            {
                case 0: return m.leftButton;
                case 1: return m.rightButton;
                default: return m.middleButton;
            }
        }

        static Key ToKey(LabKey key)
        {
            switch (key)
            {
                case LabKey.W: return Key.W;
                case LabKey.A: return Key.A;
                case LabKey.S: return Key.S;
                case LabKey.D: return Key.D;
                case LabKey.Q: return Key.Q;
                case LabKey.E: return Key.E;
                case LabKey.Space: return Key.Space;
                case LabKey.LeftShift: return Key.LeftShift;
                case LabKey.LeftCtrl: return Key.LeftCtrl;
                case LabKey.Tab: return Key.Tab;
                case LabKey.Escape: return Key.Escape;
                case LabKey.P: return Key.P;
                case LabKey.R: return Key.R;
                case LabKey.F: return Key.F;
                case LabKey.H: return Key.H;
                case LabKey.G: return Key.G;
                case LabKey.Delete: return Key.Delete;
                case LabKey.Period: return Key.Period;
                case LabKey.LeftBracket: return Key.LeftBracket;
                case LabKey.RightBracket: return Key.RightBracket;
                case LabKey.Alpha1: return Key.Digit1;
                case LabKey.Alpha2: return Key.Digit2;
                case LabKey.Alpha3: return Key.Digit3;
                case LabKey.Alpha4: return Key.Digit4;
                case LabKey.F1: return Key.F1;
                default: return Key.None;
            }
        }
#else
        static KeyCode ToKeyCode(LabKey key)
        {
            switch (key)
            {
                case LabKey.W: return KeyCode.W;
                case LabKey.A: return KeyCode.A;
                case LabKey.S: return KeyCode.S;
                case LabKey.D: return KeyCode.D;
                case LabKey.Q: return KeyCode.Q;
                case LabKey.E: return KeyCode.E;
                case LabKey.Space: return KeyCode.Space;
                case LabKey.LeftShift: return KeyCode.LeftShift;
                case LabKey.LeftCtrl: return KeyCode.LeftControl;
                case LabKey.Tab: return KeyCode.Tab;
                case LabKey.Escape: return KeyCode.Escape;
                case LabKey.P: return KeyCode.P;
                case LabKey.R: return KeyCode.R;
                case LabKey.F: return KeyCode.F;
                case LabKey.H: return KeyCode.H;
                case LabKey.G: return KeyCode.G;
                case LabKey.Delete: return KeyCode.Delete;
                case LabKey.Period: return KeyCode.Period;
                case LabKey.LeftBracket: return KeyCode.LeftBracket;
                case LabKey.RightBracket: return KeyCode.RightBracket;
                case LabKey.Alpha1: return KeyCode.Alpha1;
                case LabKey.Alpha2: return KeyCode.Alpha2;
                case LabKey.Alpha3: return KeyCode.Alpha3;
                case LabKey.Alpha4: return KeyCode.Alpha4;
                case LabKey.F1: return KeyCode.F1;
                default: return KeyCode.None;
            }
        }
#endif
    }
}
