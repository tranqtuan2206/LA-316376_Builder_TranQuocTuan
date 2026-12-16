using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace MazeOut.Gameplay
{
    /// <summary>
    /// Đọc "nhấn xuống" của chuột/cảm ứng, chạy được dù Active Input Handling là
    /// Input System (New), Input Manager (Old) hay Both.
    /// </summary>
    public static class PointerInput
    {
        public static bool TryGetPressDown(out Vector2 screenPosition)
        {
#if ENABLE_INPUT_SYSTEM
            // Pointer.current = thiết bị trỏ dùng gần nhất (Mouse, Pen hoặc Touchscreen).
            Pointer pointer = Pointer.current;
            if (pointer != null && pointer.press.wasPressedThisFrame)
            {
                screenPosition = pointer.position.ReadValue();
                return true;
            }
            screenPosition = default(Vector2);
            return false;
#else
            if (Input.GetMouseButtonDown(0))
            {
                screenPosition = Input.mousePosition;
                return true;
            }
            if (Input.touchCount > 0)
            {
                Touch touch = Input.GetTouch(0);
                if (touch.phase == TouchPhase.Began)
                {
                    screenPosition = touch.position;
                    return true;
                }
            }
            screenPosition = default(Vector2);
            return false;
#endif
        }
    }
}
