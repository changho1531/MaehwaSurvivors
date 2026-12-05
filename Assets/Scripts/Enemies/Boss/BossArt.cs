using UnityEngine;

namespace Game.Enemies.Boss
{
    // 그림(자식)만 움직이는 경고 동작. 그림이 1장뿐이라 흔들기·크기·색으로 표현한다.
    public sealed class BossArt
    {
        static readonly Color Red = new(1f, 0.25f, 0.2f, 1f);

        readonly SpriteRenderer renderer;
        readonly Transform art;
        readonly Vector3 baseScale;
        readonly Color baseColor;
        readonly ArtShake shake;

        public BossArt(SpriteRenderer renderer)
        {
            this.renderer = renderer;
            art = renderer != null ? renderer.transform : null;
            baseScale = art != null ? art.localScale : Vector3.one;
            baseColor = renderer != null ? renderer.color : Color.white;
            shake = new ArtShake(art);
        }

        public Color BaseColor => baseColor;

        public void Shake(float amplitude, float frequency, float dt) => shake.Tick(amplitude, frequency, dt);

        public void Crouch(float amount)
        {
            if (art != null)
                art.localScale = new Vector3(baseScale.x * (1f + 0.12f * amount), baseScale.y * (1f - 0.18f * amount), baseScale.z);
        }

        public void Glow(float amount)
        {
            if (renderer != null)
                renderer.color = Color.Lerp(baseColor, Red, Mathf.Clamp01(amount));
        }

        public void SetAlpha(float alpha)
        {
            if (renderer == null)
                return;
            var c = renderer.color;
            c.a = alpha;
            renderer.color = c;
        }

        public void ResetPose()
        {
            shake.Stop();
            if (art == null)
                return;
            art.localScale = baseScale;
            art.localRotation = Quaternion.identity;
            renderer.color = baseColor;
        }
    }
}
