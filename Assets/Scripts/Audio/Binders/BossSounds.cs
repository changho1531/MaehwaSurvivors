using System;
using System.Collections.Generic;
using Game.Enemies;
using Game.Enemies.Boss;
using UnityEngine;

namespace Game.Audio
{
    /// <summary>
    /// 보스: 등장 · 패턴 경고 · 패턴 실행 · 2페이즈 전환 · 처치.
    /// 패턴 → 소리는 코드 분기가 아니라 아래 표(패턴 데이터 에셋 → 소리 ID)로 정한다 → 패턴을 추가하면 표에 한 줄만 (OCP).
    /// 보스 패턴 코드는 사운드를 모르고, 공통 루프가 내는 "실행 시작 · 동작 끝" 이벤트만 듣는다.
    /// </summary>
    public class BossSounds : SoundBinder
    {
        [Serializable]
        public struct PatternSound
        {
            public BossPatternData pattern;
            public SoundId sound;
            [Tooltip("동작이 끝날 때까지 반복 재생 (혈풍선)")]
            public bool loopUntilActionEnd;
        }

        [SerializeField] BossSpawner spawner;
        [SerializeField] List<PatternSound> patternSounds = new();

        BossBehaviour behaviour;
        int loopHandle = -1;

        void OnEnable()
        {
            if (spawner == null)
                return;
            spawner.BossSpawned += OnBossSpawned;
            spawner.BossDefeated += OnBossDefeated;
        }

        void OnDisable()
        {
            if (spawner != null)
            {
                spawner.BossSpawned -= OnBossSpawned;
                spawner.BossDefeated -= OnBossDefeated;
            }
            UnbindBehaviour();
            StopLoop();
        }

        void OnBossSpawned(Enemy boss)
        {
            Play(SoundId.Boss_Appear); // BGM 전환은 MusicDirector가 같은 이벤트로
            UnbindBehaviour();
            behaviour = spawner.Behaviour;
            if (behaviour == null)
                return;
            behaviour.PatternStarted += OnPatternStarted;
            behaviour.PatternExecuted += OnPatternExecuted;
            behaviour.PatternActionEnded += OnPatternActionEnded;
            behaviour.PhaseTransitionStarted += OnPhaseTransition;
        }

        void UnbindBehaviour()
        {
            if (behaviour == null)
                return;
            behaviour.PatternStarted -= OnPatternStarted;
            behaviour.PatternExecuted -= OnPatternExecuted;
            behaviour.PatternActionEnded -= OnPatternActionEnded;
            behaviour.PhaseTransitionStarted -= OnPhaseTransition;
            behaviour = null;
        }

        void OnBossDefeated()
        {
            StopLoop(); // 처치 순간 진행 중이던 혈풍선은 즉시 중단된다
            Play(SoundId.Boss_Death);
        }

        static void OnPatternStarted(string name) => Play(SoundId.Boss_Telegraph);
        static void OnPhaseTransition() => Play(SoundId.Boss_PhaseTwo);

        void OnPatternExecuted(BossPattern pattern)
        {
            if (!TryFind(pattern, out var entry))
                return;
            if (!entry.loopUntilActionEnd)
            {
                Play(entry.sound);
                return;
            }
            StopLoop();
            if (AudioManager.Current != null)
                loopHandle = AudioManager.Current.PlayLoop(entry.sound);
        }

        void OnPatternActionEnded(BossPattern pattern)
        {
            if (TryFind(pattern, out var entry) && entry.loopUntilActionEnd)
                StopLoop();
        }

        bool TryFind(BossPattern pattern, out PatternSound found)
        {
            foreach (var entry in patternSounds)
                if (entry.pattern == pattern.Data)
                {
                    found = entry;
                    return true;
                }
            found = default;
            return false;
        }

        void StopLoop()
        {
            if (loopHandle >= 0 && AudioManager.Current != null)
                AudioManager.Current.StopLoop(loopHandle);
            loopHandle = -1;
        }
    }
}
