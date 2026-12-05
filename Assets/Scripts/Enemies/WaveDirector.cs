using System;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// 웨이브 진행.
    /// 경과 시간(게임 시간)으로 웨이브·보스 단계를 판단해 이벤트를 낸다. 배너·보스·대사는 구독만 하므로 이 클래스는 그들을 모른다.
    /// </summary>
    public class WaveDirector : MonoBehaviour
    {
        [SerializeField] WaveTable table;

        /// <summary>(새 웨이브 번호, 1부터)</summary>
        public event Action<int> WaveChanged;
        /// <summary>(조기 소환 여부, 그때의 경과 시간)</summary>
        public event Action<bool, float> BossPhaseStarted;

        public WaveTable Table => table;
        public float Elapsed { get; private set; }
        public int CurrentWave { get; private set; } = 1;
        public bool IsBossPhase { get; private set; }
        public bool BossSummonedEarly { get; private set; }
        public float BossPhaseStartedAt { get; private set; }

        /// <summary>[보스 소환] 버튼 표시 조건: 조기 소환 가능 시각 이후 + 아직 보스 단계 전</summary>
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

        /// <summary>경과 시간을 옮기고 그 사이 일어날 전환을 처리한다.</summary>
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

        /// <summary>확인창 없이 바로, 되돌릴 수 없음</summary>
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
