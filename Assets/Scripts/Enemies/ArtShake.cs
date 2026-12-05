using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// 적 그림(자식)만 가로로 떠는 경고 동작 — 궁수 · 저주술사 · 보스가 같이 쓴다.
    /// 세로는 EnemyArtMotion 몫이라 x만 바꾸고, 몸통(물리 · 판정)은 건드리지 않는다.
    /// </summary>
    public sealed class ArtShake
    {
        readonly Transform art;
        float time;

        public ArtShake(Transform art) => this.art = art;

        /// <summary>시간 0부터: 시작 순간은 제자리 (sin 0)</summary>
        public void Restart() => time = 0f;

        public void Tick(float amplitude, float frequency, float dt)
        {
            time += dt;
            SetX(Offset(time, amplitude, frequency));
        }

        /// <summary>떨림을 멈추고 제자리로</summary>
        public void Stop()
        {
            time = 0f;
            SetX(0f);
        }

        public static float Offset(float time, float amplitude, float frequency) =>
            // sin(2π × 초당 횟수 × 시간): 1초에 frequency번 좌우로 왕복, 시간 0에서 0(제자리)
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
