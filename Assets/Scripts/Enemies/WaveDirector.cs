using System;
using UnityEngine;

namespace Game.Enemies
{
    // 경과 시간(게임 시간)으로 웨이브·보스 단계를 판단해 이벤트를 낸다. 배너·보스·대사는 구독만 하므로 이 클래스는 그들을 모른다.
    public class WaveDirector : MonoBehaviour
    {
        [SerializeField] WaveTable table;

        public event Action<int> WaveChanged;
        // (조기 소환 여부, 그때의 경과 시간)
        public event Action<bool, float> BossPhaseStarted;

        public WaveTable Table => table;
        public float Elapsed { get; private set; }
        public int CurrentWave { get; private set; } = 1;
        public bool IsBossPhase { get; private set; }
        public bool BossSummonedEarly { get; private set; }
        public float BossPhaseStartedAt { get; private set; }

        public bool CanSummonEarly => table != null && !IsBossPhase && Elapsed >= table.earlySummonSeconds;

        public WaveTable.Settings CurrentSettings
        {
            get
            {
                if (table == null)
                    return null;
                return IsBossPhase ? table.bossPhase : table.GetSettings(CurrentWave);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
                return;
            Advance(Elapsed + dt);
        }

        // 테스트·디버그에서 특정 시각으로 건너뛸 때도 쓴다
        public void Advance(float seconds)
        {
            Elapsed = Mathf.Max(Elapsed, seconds);
            if (table == null || IsBossPhase)
                return;

            if (Elapsed >= table.bossSeconds)
            {
                StartBossPhase(early: false);
                return;
            }

            int wave = table.GetWaveNumber(Elapsed);
            if (wave != CurrentWave)
            {
                // 이미 나와 있는 적은 생성 때 속도를 유지한다
                CurrentWave = wave;
                WaveChanged?.Invoke(wave);
            }
        }

        // 확인창 없이 바로, 되돌릴 수 없음
        public bool SummonBossEarly()
        {
            if (!CanSummonEarly || Time.timeScale <= 0f)
                return false;
            StartBossPhase(early: true);
            return true;
        }

        void StartBossPhase(bool early)
        {
            IsBossPhase = true;
            BossSummonedEarly = early;
            BossPhaseStartedAt = Elapsed;
            BossPhaseStarted?.Invoke(early, Elapsed);
        }
    }
}
