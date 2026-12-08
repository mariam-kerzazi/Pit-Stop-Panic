// Works with BOTH Unity input back-ends:
//  - the new Input System package (default in new Unity 6 projects)
//  - the legacy Input Manager
// so the project runs no matter how "Active Input Handling" is set.
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
#define PSP_NEW_INPUT
#endif

using UnityEngine;
#if PSP_NEW_INPUT
using UnityEngine.InputSystem;
#endif

namespace PitStopPanic
{
    public static class GameInput
    {
#if PSP_NEW_INPUT
        static Keyboard Kb => Keyboard.current;
        static Mouse Ms => Mouse.current;
        static bool Held(Key k) => Kb != null && Kb[k].isPressed;
        static bool Down(Key k) => Kb != null && Kb[k].wasPressedThisFrame;

        public static Vector2 Move
        {
            get
            {
                float x = 0f, y = 0f;
                if (Held(Key.A) || Held(Key.LeftArrow)) x -= 1f;
                if (Held(Key.D) || Held(Key.RightArrow)) x += 1f;
                if (Held(Key.S) || Held(Key.DownArrow)) y -= 1f;
                if (Held(Key.W) || Held(Key.UpArrow)) y += 1f;
                return Vector2.ClampMagnitude(new Vector2(x, y), 1f);
            }
        }
        // Scaled so it matches the legacy "Mouse X/Y" axes (pixels * 0.1).
        public static Vector2 Look => Ms != null ? Ms.delta.ReadValue() * 0.1f : Vector2.zero;
        public static bool Sprint => Held(Key.LeftShift) || Held(Key.RightShift);
        public static bool Interact => Held(Key.E) || (Ms != null && Ms.leftButton.isPressed);
        public static bool InteractDown => Down(Key.E) || (Ms != null && Ms.leftButton.wasPressedThisFrame);
        public static bool Inspect => Held(Key.F) || (Ms != null && Ms.rightButton.isPressed);
        public static bool InspectDown => Down(Key.F) || (Ms != null && Ms.rightButton.wasPressedThisFrame);
        public static bool DropDown => Down(Key.Q);
        public static bool PauseDown => Down(Key.Escape) || Down(Key.P);
        public static bool ConfirmDown => Down(Key.Space) || Down(Key.Enter);
        public static bool RestartDown => Down(Key.R);
        public static bool MusicToggleDown => Down(Key.M);
#else
        public static Vector2 Move => Vector2.ClampMagnitude(
            new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")), 1f);
        public static Vector2 Look => new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"));
        public static bool Sprint => Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        public static bool Interact => Input.GetKey(KeyCode.E) || Input.GetMouseButton(0);
        public static bool InteractDown => Input.GetKeyDown(KeyCode.E) || Input.GetMouseButtonDown(0);
        public static bool Inspect => Input.GetKey(KeyCode.F) || Input.GetMouseButton(1);
        public static bool InspectDown => Input.GetKeyDown(KeyCode.F) || Input.GetMouseButtonDown(1);
        public static bool DropDown => Input.GetKeyDown(KeyCode.Q);
        public static bool PauseDown => Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P);
        public static bool ConfirmDown => Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return);
        public static bool RestartDown => Input.GetKeyDown(KeyCode.R);
        public static bool MusicToggleDown => Input.GetKeyDown(KeyCode.M);
#endif
    }
}
