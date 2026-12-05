using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Audio
{
    public readonly struct SoundRule
    {
        public readonly float MinInterval;
        public readonly int MaxConcurrent;
        public readonly bool RisingPitch;

        public SoundRule(float minInterval, int maxConcurrent, bool risingPitch = false)
        {
            MinInterval = minInterval;
            MaxConcurrent = maxConcurrent;
            RisingPitch = risingPitch;
        }
    }

    // 처치·구슬 흡수가 초당 수십 번이라 "언제 소리를 생략하나"(최소 간격·동시 상한·연속 피치 상승)를 한곳에서 판단한다.
    // 시간을 인자로 받는 순수 클래스라 EditMode에서 검증한다.
    public class SoundGate
    {
        class Track
        {
            public float LastPlayed = float.NegativeInfinity;
            public float LastRequested = float.NegativeInfinity;
            public int Streak;
            public readonly List<float> EndTimes = new();
        }

        readonly Dictionary<SoundId, Track> tracks = new();
        readonly float stepSemitones;
        readonly float maxSemitones;
        readonly float resetSeconds;

        public SoundGate(float risingStepSemitones = 1f, float risingMaxSemitones = 12f, float risingResetSeconds = 0.5f)
        {
            stepSemitones = risingStepSemitones;
            maxSemitones = risingMaxSemitones;
            resetSeconds = risingResetSeconds;
        }

        // 허용되면 재생으로 기록하고 피치를 돌려준다
        public bool TryPlay(SoundId id, SoundRule rule, float now, float clipSeconds, out float pitch)
        {
            pitch = 1f;
            if (!tracks.TryGetValue(id, out var track))
                tracks[id] = track = new Track();

            // 간격 때문에 생략된 요청도 연속 획득으로 센다
            if (rule.RisingPitch)
            {
                track.Streak = now - track.LastRequested < resetSeconds ? track.Streak + 1 : 0;
                track.LastRequested = now;
            }

            if (rule.MinInterval > 0f && now - track.LastPlayed < rule.MinInterval)
                return false;

            for (int i = track.EndTimes.Count - 1; i >= 0; i--) // 람다 할당 회피
                if (track.EndTimes[i] <= now)
                    track.EndTimes.RemoveAt(i);
            if (rule.MaxConcurrent > 0 && track.EndTimes.Count >= rule.MaxConcurrent)
                return false;

            if (rule.RisingPitch)
                pitch = Mathf.Pow(2f, Mathf.Min(track.Streak * stepSemitones, maxSemitones) / 12f);

            track.LastPlayed = now;
            track.EndTimes.Add(now + Mathf.Max(0f, clipSeconds) / pitch);
            return true;
        }

        public int CountPlaying(SoundId id, float now)
        {
            if (!tracks.TryGetValue(id, out var track))
                return 0;
            int count = 0;
            foreach (var end in track.EndTimes)
                if (end > now)
                    count++;
            return count;
        }

        public void Reset() => tracks.Clear();
    }

    // 일시정지 중엔 UI만, 게임 끝 뒤엔 전투 소리 없음. 레벨업 중엔 게임 시간이 멈춰 있어 막지 않는다 (카드 결과 소리는 나야 함).
    public static class SoundPolicy
    {
        public static bool Allows(SoundCategory category, GameState state) => category switch
        {
            SoundCategory.Combat => state is not (GameState.Pause or GameState.GameOver or GameState.GameClear),
            _ => true,
        };

        public static bool PausesCombat(GameState state) => state == GameState.Pause;
    }
}
