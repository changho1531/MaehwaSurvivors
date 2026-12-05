using Game.Enemies;
using UnityEngine;

namespace Game.Progression
{
    /// <summary>
    /// 이번 런의 기록: 생존 시간 · 처치 수. HUD와 결과 화면이 읽는다.
    /// 시간은 웨이브와 같은 판 시계를 읽어 디버그로 시간을 건너뛰어도 어긋나지 않는다.
    /// </summary>
    public class RunStats : MonoBehaviour
    {
        [Tooltip("판 시계. 생존 시간 = 웨이브 경과 시간")]
        [SerializeField] WaveDirector waves;

        public float Elapsed => waves != null ? waves.Elapsed : 0f;
        public int Kills { get; private set; }

        /// <summary>보스를 쓰러뜨렸는지 (결과 화면 제목 · 색)</summary>
        public bool Cleared { get; private set; }
        /// <summary>[보스 소환] 버튼으로 조기 소환한 판인지</summary>
        public bool BossSummonedEarly { get; private set; }
        /// <summary>보스가 나온 시각 (경과 시간)</summary>
        public float BossSummonedAt { get; private set; }

        /// <summary>보스 처치 시 BossSpawner가 기록한다.</summary>
        public void RecordClear(bool summonedEarly, float summonedAt)
        {
            Cleared = true;
            BossSummonedEarly = summonedEarly;
            BossSummonedAt = summonedAt;
        }

        void OnEnable() => Enemy.Killed += OnEnemyKilled;
        void OnDisable() => Enemy.Killed -= OnEnemyKilled;

        void OnEnemyKilled(Enemy enemy) => Kills++;

        /// <summary>"mm:ss" (60분 넘으면 분이 그대로 늘어난다)</summary>
        public static string Format(float seconds)
        {
            int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return $"{total / 60:00}:{total % 60:00}";
        }
    }
}
