using Game.Enemies;
using UnityEngine;

namespace Game.Progression
{
    // 생존 시간·처치 수. 시간은 웨이브와 같은 판 시계를 읽어 디버그로 시간을 건너뛰어도 어긋나지 않는다.
    // 씬과 함께 생성·파괴되므로 재도전 시 자연히 0부터.
    public class RunStats : MonoBehaviour
    {
        [Tooltip("판 시계. 생존 시간 = 웨이브 경과 시간")]
        [SerializeField] WaveDirector waves;

        public float Elapsed => waves != null ? waves.Elapsed : 0f;
        public int Kills { get; private set; }

        public bool Cleared { get; private set; }
        public bool BossSummonedEarly { get; private set; }
        public float BossSummonedAt { get; private set; }

        public void RecordClear(bool summonedEarly, float summonedAt)
        {
            Cleared = true;
            BossSummonedEarly = summonedEarly;
            BossSummonedAt = summonedAt;
        }

        void OnEnable() => Enemy.Killed += OnEnemyKilled;
        void OnDisable() => Enemy.Killed -= OnEnemyKilled;

        void OnEnemyKilled(Enemy enemy) => Kills++;

        // "mm:ss" (60분 넘으면 분이 그대로 늘어난다)
        public static string Format(float seconds)
        {
            int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return $"{total / 60:00}:{total % 60:00}";
        }
    }
}
