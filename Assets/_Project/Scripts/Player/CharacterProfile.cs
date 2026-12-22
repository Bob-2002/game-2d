using UnityEngine;

namespace PixelAdventure2D.Player
{
    public enum CharacterType
    {
        NinjaFrog = 0,
        MaskDude = 1,
        VirtualGuy = 2,
        PinkMan = 3
    }

    /// <summary>
    /// Hồ sơ dữ liệu của 4 nhân vật trong bộ tài nguyên Pixel Adventure 1.
    /// Mỗi nhân vật có thư mục Sprite riêng và 1 kỹ năng đặc trưng phục vụ thuyết trình OOP/Data-Driven.
    /// </summary>
    [System.Serializable]
    public class CharacterProfile
    {
        public CharacterType Type;
        public string DisplayName;
        public string FolderName;
        public string PassiveDescription;
        public float MoveSpeed;
        public float JumpForce;
        public float DoubleJumpMultiplier;
        public float TrampolineMultiplier;
        public bool HasStartShield;
        public bool CanAirDash;
        public float FruitMagnetRadius;
        public Color ThemeColor;

        private static readonly CharacterProfile[] Profiles = new CharacterProfile[]
        {
            new CharacterProfile
            {
                Type = CharacterType.NinjaFrog,
                DisplayName = "Ninja Frog (Ếch Nhẫn Giả)",
                FolderName = "Ninja Frog",
                PassiveDescription = "Nhảy đúp cao +18% & Trượt tường êm",
                MoveSpeed = 7.6f,
                JumpForce = 12.6f,
                DoubleJumpMultiplier = 1.18f,
                TrampolineMultiplier = 1.0f,
                HasStartShield = false,
                CanAirDash = false,
                FruitMagnetRadius = 0f,
                ThemeColor = new Color(0.3f, 0.95f, 0.45f)
            },
            new CharacterProfile
            {
                Type = CharacterType.MaskDude,
                DisplayName = "Mask Dude (Thổ Dân Mặt Nạ)",
                FolderName = "Mask Dude",
                PassiveDescription = "Có 1 Khiên Hộ Mệnh chặn bẫy mỗi màn",
                MoveSpeed = 7.3f,
                JumpForce = 12.3f,
                DoubleJumpMultiplier = 1.0f,
                TrampolineMultiplier = 1.0f,
                HasStartShield = true,
                CanAirDash = false,
                FruitMagnetRadius = 0f,
                ThemeColor = new Color(1f, 0.72f, 0.25f)
            },
            new CharacterProfile
            {
                Type = CharacterType.VirtualGuy,
                DisplayName = "Virtual Guy (Chiến Binh Ảo)",
                FolderName = "Virtual Guy",
                PassiveDescription = "Chạy nhanh + Kỹ năng Lướt (Left Shift / K)",
                MoveSpeed = 8.4f,
                JumpForce = 12.3f,
                DoubleJumpMultiplier = 1.0f,
                TrampolineMultiplier = 1.0f,
                HasStartShield = false,
                CanAirDash = true,
                FruitMagnetRadius = 0f,
                ThemeColor = new Color(0.25f, 0.85f, 1f)
            },
            new CharacterProfile
            {
                Type = CharacterType.PinkMan,
                DisplayName = "Pink Man (Siêu Nhân Hồng)",
                FolderName = "Pink Man",
                PassiveDescription = "Từ trường hút Trái cây + Bật lò xo cao +20%",
                MoveSpeed = 7.6f,
                JumpForce = 12.4f,
                DoubleJumpMultiplier = 1.05f,
                TrampolineMultiplier = 1.2f,
                HasStartShield = false,
                CanAirDash = false,
                FruitMagnetRadius = 3.8f,
                ThemeColor = new Color(1f, 0.45f, 0.78f)
            }
        };

        public static CharacterProfile Get(CharacterType type)
        {
            int idx = Mathf.Clamp((int)type, 0, Profiles.Length - 1);
            return Profiles[idx];
        }

        public static int Count => Profiles.Length;
    }
}
