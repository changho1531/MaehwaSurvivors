using Game.Enemies;
using UnityEngine;

namespace Game.Audio
{
    // 10분 자동 등장은 버튼 소리 없이 보스 등장 소리만
    public class WaveSounds : SoundBinder
    {
        [SerializeField] WaveDirector waves;

        void OnEnable()
        {
            if (waves == null)
                return;
            waves.WaveChanged += OnWaveChanged;
            waves.BossPhaseStarted += OnBossPhaseStarted;
        }

        void OnDisable()
        {
            if (waves == null)
                return;
            waves.WaveChanged -= OnWaveChanged;
            waves.BossPhaseStarted -= OnBossPhaseStarted;
        }

        static void OnWaveChanged(int wave) => Play(SoundId.Wave_Change);

        static void OnBossPhaseStarted(bool early, float at)
        {
            if (early)
                Play(SoundId.BossSummon_Button);
        }
    }
}
