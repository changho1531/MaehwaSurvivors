using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Audio
{
    /// <summary>소리 1종의 재생 허용 규칙 (SoundEntry에서 만든다).</summary>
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

    /// <summary>
    /// 소리 재생 허용 규칙: 같은 소리 최소 간격 · 동시 재생 상한 · 연속 획득 피치 상승.
    /// 처치 · 구슬 흡수가 초당 수십 번이라 "언제 소리를 생략하나"를 한곳에서 판단한다. 시간을 인자로 받는 순수 클래스라 EditMode에서 검증한다.
    /// </summary>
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

        /// <summary>
        /// now에 id를 재생해도 되는지.
        /// 허용되면 재생으로 기록하고 피치를 돌려준다
        /// </summary>
        public bool TryPlay(SoundId id, SoundRule rule, float now, float clipSeconds, out float pitch)
        {
            pitch = 1f;
            if (!tracks.TryGetValue(id, out var track))
                tracks[id] = track = new Track();

            // 간격 때문에 생략된 요청도 연속 획득으로 센다
            if (rule.RisingPitch)
            {
                // 마지막 요청 뒤 resetSeconds 안에 또 오면 연속 횟수 +1, 아니면 0부터
                track.Streak = now - track.LastRequested < resetSeconds ? track.Streak + 1 : 0;
                track.LastRequested = now;
            }

            if (rule.MinInterval > 0f && now - track.LastPlayed < rule.MinInterval)
                return false;

            // 끝난 재생 기록을 지운 뒤 남은 수 = 지금 울리고 있는 수. 뒤에서부터 지워야 RemoveAt 후 인덱스가 밀리지 않는다
            for (int i = track.EndTimes.Count - 1; i >= 0; i--) // 람다 할당 회피
                if (track.EndTimes[i] <= now)
                    track.EndTimes.RemoveAt(i);
            if (rule.MaxConcurrent > 0 && track.EndTimes.Count >= rule.MaxConcurrent)
                return false;

            if (rule.RisingPitch)
                // 반음 n개 위 = 주파수 × 2^(n/12) (12반음 = 한 옥타브 = 2배). 연속으로 먹을수록 한 반음씩 올라가고 maxSemitones에서 멈춘다
                pitch = Mathf.Pow(2f, Mathf.Min(track.Streak * stepSemitones, maxSemitones) / 12f);

            track.LastPlayed = now;
            track.EndTimes.Add(now + Mathf.Max(0f, clipSeconds) / pitch);
            return true;
        }

        /// <summary>지금 울리고 있다고 기록된 수 (테스트용)</summary>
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

        /// <summary>씬 이동 등으로 소리를 모두 정리했을 때 기록도 지운다.</summary>
        public void Reset() => tracks.Clear();
    }

    /// <summary>
    /// 게임 상태별로 낼 수 있는 소리 분류.
    /// 일시정지 중엔 UI만, 게임 끝 뒤엔 전투 소리 없음. 레벨업 중엔 게임 시간이 멈춰 있어 막지 않는다 (카드 결과 소리는 나야 함).
    /// </summary>
    public static class SoundPolicy
    {
        public static bool Allows(SoundCategory category, GameState state) => category switch
        {
            SoundCategory.Combat => state is not (GameState.Pause or GameState.GameOver or GameState.GameClear),
            _ => true,
        };

        /// <summary>BGM · 전투 소리를 멈춰 둘 상태 (재개하면 이어서)</summary>
        public static bool PausesCombat(GameState state) => state == GameState.Pause;
    }
}
