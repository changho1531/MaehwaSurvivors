using UnityEngine;

namespace Game.Enemies
{
    // 그림(자식)만 가로로 떠는 경고 동작. 세로는 EnemyArtMotion 몫이라 x만 바꾸고, 몸통(물리·판정)은 건드리지 않는다.
    public sealed class ArtShake
    {
        readonly Transform art;
        float time;

        public ArtShake(Transform art) => this.art = art;

        public void Restart() => time = 0f;

        public void Tick(float amplitude, float frequency, float dt)
        {
            time += dt;
            SetX(Offset(time, amplitude, frequency));
        }

        public void Stop()
        {
            time = 0f;
            SetX(0f);
        }

        public static float Offset(float time, float amplitude, float frequency) =>
            Mathf.Sin(time * frequency * Mathf.PI * 2f) * amplitude;

        void SetX(float x)
        {
            if (art == null)
                return;
            var p = art.localPosition;
            art.localPosition = new Vector3(x, p.y, p.z);
        }
    }
}
