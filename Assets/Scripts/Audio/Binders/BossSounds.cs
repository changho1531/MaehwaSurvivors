using System;
using System.Collections.Generic;
using Game.Enemies;
using Game.Enemies.Boss;
using UnityEngine;

namespace Game.Audio
{
    /// <summary>
    /// 보스 소리 연결부: 등장 · 패턴 경고 · 패턴 실행 · 2페이즈 전환 · 처치.
    /// 패턴 → 소리는 분기가 아니라 표(패턴 에셋 → 소리 ID)로 정해, 패턴을 추가해도 표에 한 줄만 늘린다.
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
            Play(SoundId.Boss_Appear); // BGM 전환은 MusicDirector가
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
            StopLoop();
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
