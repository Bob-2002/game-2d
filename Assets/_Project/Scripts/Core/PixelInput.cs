using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PixelAdventure2D.Core
{
    /// <summary>
    /// Lớp trung gian đọc bàn phím tương thích đồng thời với Unity 6 InputSystem và Input cũ.
    /// Đảm bảo không bao giờ văng lỗi InvalidOperationException dù ProjectSettings đặt chế độ nào.
    /// </summary>
    public static class PixelInput
    {
        public static float GetHorizontal()
        {
            float h = 0f;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) h -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) h += 1f;
                if (Mathf.Abs(h) > 0.01f) return Mathf.Clamp(h, -1f, 1f);
            }
#endif
            try
            {
                if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) h -= 1f;
                if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) h += 1f;
            }
            catch { }
            return Mathf.Clamp(h, -1f, 1f);
        }

        public static bool GetJumpDown()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame || kb.jKey.wasPressedThisFrame))
                return true;
#endif
            try
            {
                return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.J);
            }
            catch { return false; }
        }

        public static bool GetJumpHeld()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null && (kb.spaceKey.isPressed || kb.wKey.isPressed || kb.upArrowKey.isPressed || kb.jKey.isPressed))
                return true;
#endif
            try
            {
                return Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.J);
            }
            catch { return false; }
        }

        public static bool GetDashDown()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null && (kb.leftShiftKey.wasPressedThisFrame || kb.rightShiftKey.wasPressedThisFrame || kb.kKey.wasPressedThisFrame))
                return true;
#endif
            try
            {
                return Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift) || Input.GetKeyDown(KeyCode.K);
            }
            catch { return false; }
        }

        public static bool GetRestartDown()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null && kb.rKey.wasPressedThisFrame)
                return true;
#endif
            try { return Input.GetKeyDown(KeyCode.R); }
            catch { return false; }
        }

        public static bool GetMenuToggleDown()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame))
                return true;
#endif
            try { return Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Tab); }
            catch { return false; }
        }

        /// <summary>
        /// Phím tắt F1..F4 để đổi nhanh 4 nhân vật ngay trong màn chơi. Trả về 0..3, hoặc -1 nếu không bấm.
        /// </summary>
        public static int GetCharacterHotkeyDown()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.f1Key.wasPressedThisFrame) return 0;
                if (kb.f2Key.wasPressedThisFrame) return 1;
                if (kb.f3Key.wasPressedThisFrame) return 2;
                if (kb.f4Key.wasPressedThisFrame) return 3;
            }
#endif
            try
            {
                if (Input.GetKeyDown(KeyCode.F1)) return 0;
                if (Input.GetKeyDown(KeyCode.F2)) return 1;
                if (Input.GetKeyDown(KeyCode.F3)) return 2;
                if (Input.GetKeyDown(KeyCode.F4)) return 3;
            }
            catch { }
            return -1;
        }

        /// <summary>
        /// Phím tắt 1..4 để chuyển nhanh giữa 4 màn chơi khi báo cáo đồ án. Trả về 1..4, hoặc -1 nếu không bấm.
        /// </summary>
        public static int GetStageHotkeyDown()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.digit1Key.wasPressedThisFrame) return 1;
                if (kb.digit2Key.wasPressedThisFrame) return 2;
                if (kb.digit3Key.wasPressedThisFrame) return 3;
                if (kb.digit4Key.wasPressedThisFrame) return 4;
            }
#endif
            try
            {
                if (Input.GetKeyDown(KeyCode.Alpha1)) return 1;
                if (Input.GetKeyDown(KeyCode.Alpha2)) return 2;
                if (Input.GetKeyDown(KeyCode.Alpha3)) return 3;
                if (Input.GetKeyDown(KeyCode.Alpha4)) return 4;
            }
            catch { }
            return -1;
        }
    }
}
