using System.Collections.Generic;
using UnityEngine;

namespace PixelAdventure2D.Core
{
    /// <summary>
    /// Thư viện tải và tự động cắt Sprite Sheet chuẩn Pixel-Perfect (FilterMode.Point, PPU = 32)
    /// trực tiếp từ thư mục Resources/PixelAdventure/.
    /// Hỗ trợ cả cắt dải ngang (Animation Strip) và cắt khối 9-Slice địa hình từ Terrain (16x16).png.
    /// </summary>
    public static class PixelSpriteLibrary
    {
        private static readonly Dictionary<string, Sprite[]> StripCache = new Dictionary<string, Sprite[]>();
        private static readonly Dictionary<string, Sprite> SingleCache = new Dictionary<string, Sprite>();
        private static Texture2D whiteFallbackTex;

        public static Texture2D LoadCrispTexture(string relativePath)
        {
            string cleanPath = relativePath.Replace("\\", "/");
            if (cleanPath.EndsWith(".png"))
                cleanPath = cleanPath.Substring(0, cleanPath.Length - 4);

            Texture2D tex = Resources.Load<Texture2D>("PixelAdventure/" + cleanPath);
            if (tex != null)
            {
                tex.filterMode = FilterMode.Point;
                tex.wrapMode = TextureWrapMode.Clamp;
            }
            return tex;
        }

        /// <summary>
        /// Tự động cắt một dải ảnh (Sprite Strip) thành mảng các frame hoạt ảnh theo kích thước frameWidth x frameHeight.
        /// Nếu không truyền frameWidth/frameHeight, hệ thống tự cắt theo khung vuông chiều cao ảnh (tex.height x tex.height).
        /// </summary>
        public static Sprite[] GetStrip(string relativePath, int frameWidth = 0, int frameHeight = 0, float ppu = 32f)
        {
            string key = $"{relativePath}_{frameWidth}x{frameHeight}_{ppu}";
            if (StripCache.TryGetValue(key, out Sprite[] cached) && cached != null && cached.Length > 0 && cached[0] != null)
            {
                return cached;
            }

            Texture2D tex = LoadCrispTexture(relativePath);
            if (tex == null)
            {
                Sprite fallback = GetFallbackSprite();
                return new Sprite[] { fallback };
            }

            int fh = frameHeight > 0 ? frameHeight : tex.height;
            int fw = frameWidth > 0 ? frameWidth : fh;

            if (fw > tex.width) fw = tex.width;
            if (fh > tex.height) fh = tex.height;

            int cols = Mathf.Max(1, tex.width / fw);
            int rows = Mathf.Max(1, tex.height / fh);

            List<Sprite> frames = new List<Sprite>(cols * rows);
            for (int r = rows - 1; r >= 0; r--)
            {
                for (int c = 0; c < cols; c++)
                {
                    Rect rect = new Rect(c * fw, r * fh, fw, fh);
                    Sprite sp = Sprite.Create(tex, rect, new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect);
                    sp.name = $"{tex.name}_{frames.Count}";
                    frames.Add(sp);
                }
            }

            Sprite[] result = frames.ToArray();
            StripCache[key] = result;
            return result;
        }

        public static Sprite GetSingle(string relativePath, float ppu = 32f)
        {
            string key = $"{relativePath}_{ppu}";
            if (SingleCache.TryGetValue(key, out Sprite cached) && cached != null)
                return cached;

            Sprite[] strip = GetStrip(relativePath, 0, 0, ppu);
            Sprite sp = (strip != null && strip.Length > 0) ? strip[0] : GetFallbackSprite();
            SingleCache[key] = sp;
            return sp;
        }

        /// <summary>
        /// Cắt khối địa hình 48x48 có hỗ trợ 9-Slice (border 16px mỗi cạnh) từ Terrain/Terrain (16x16).png
        /// giúp tạo bệ đất, gạch nhà máy, đá hầm ngục, vàng đấu trường với kích thước bất kỳ mà không bị méo viền.
        /// </summary>
        public static Sprite GetTerrain9Slice(int stageTheme)
        {
            string key = $"Terrain9Slice_{stageTheme}";
            if (SingleCache.TryGetValue(key, out Sprite cached) && cached != null)
                return cached;

            Texture2D tex = LoadCrispTexture("Terrain/Terrain (16x16)");
            if (tex == null)
                return GetFallbackSprite();

            // Tọa độ khối 48x48 trong Terrain (16x16).png (352x176):
            // Theme 1 (Rừng cỏ xanh): x=96, unityY=128
            // Theme 2 (Nhà máy gạch cam/nâu): x=96, unityY=64
            // Theme 3 (Hầm ngục đá tím): x=96, unityY=0
            // Theme 4 (Đấu trường Boss vàng kim): x=272, unityY=0
            // Theme 5 (Khối thép bạc): x=192, unityY=64
            Rect rect;
            switch (stageTheme)
            {
                case 1: rect = new Rect(96, 128, 48, 48); break;
                case 2: rect = new Rect(96, 64, 48, 48); break;
                case 3: rect = new Rect(96, 0, 48, 48); break;
                case 4: rect = new Rect(272, 0, 48, 48); break;
                default: rect = new Rect(192, 64, 48, 48); break;
            }

            Vector4 border = new Vector4(16, 16, 16, 16);
            Sprite sp = Sprite.Create(tex, rect, new Vector2(0.5f, 0.5f), 32f, 0, SpriteMeshType.FullRect, border);
            sp.name = key;
            SingleCache[key] = sp;
            return sp;
        }

        public static Sprite GetFallbackSprite()
        {
            if (whiteFallbackTex == null)
            {
                whiteFallbackTex = new Texture2D(16, 16);
                whiteFallbackTex.filterMode = FilterMode.Point;
                Color[] cols = new Color[256];
                for (int i = 0; i < cols.Length; i++) cols[i] = Color.white;
                whiteFallbackTex.SetPixels(cols);
                whiteFallbackTex.Apply();
            }
            return Sprite.Create(whiteFallbackTex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
        }
    }
}
