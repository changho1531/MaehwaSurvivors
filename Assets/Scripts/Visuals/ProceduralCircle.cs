using UnityEngine;

namespace Game.Visuals
{
    /// <summary>
    /// 그림 없이 쓰는 원/링 스프라이트.
    /// 지름 1(월드 단위)이라 스케일 = 지름
    /// </summary>
    public static class ProceduralCircle
    {
        const int Size = 128;
        static Sprite disk;
        static Sprite ring;

        // 가장자리 12% 안쪽에서 부드럽게 사라지고, 가운데는 조금 옅게(0.55) 바깥으로 갈수록 진하게
        public static Sprite Disk => disk != null ? disk : disk = Create("ProceduralDisk", d => Mathf.Clamp01((1f - d) / 0.12f) * Mathf.Lerp(0.55f, 1f, d));
        // d = 0.92(지름의 92%) 지점이 가장 진하고 ±0.08 밖으로 갈수록 투명 → 얇은 고리
        public static Sprite Ring => ring != null ? ring : ring = Create("ProceduralRing", d => Mathf.Clamp01(1f - Mathf.Abs(d - 0.92f) / 0.08f));

        /// <summary>alpha(d): 중심 0 ~ 가장자리 1까지의 거리 d에 대한 투명도</summary>
        static Sprite Create(string name, System.Func<float, float> alpha)
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[Size * Size];
            float half = (Size - 1) * 0.5f;
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                // 픽셀이 중심에서 떨어진 거리를 반지름으로 나눈 값: 중심 0, 가장자리 1, 바깥 > 1
                float d = Mathf.Sqrt((x - half) * (x - half) + (y - half) * (y - half)) / half;
                float a = d > 1f ? 0f : alpha(d);
                pixels[y * Size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size);
            sprite.name = name;
            return sprite;
        }
    }
}
