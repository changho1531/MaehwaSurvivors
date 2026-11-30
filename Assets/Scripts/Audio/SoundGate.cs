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
    /// 재생 허용 규칙 (설계서 7-L절): 같은 소리 최소 간격 · 동시 재생 상한 · 연속 획득 피치 상승.
    /// 뱀서라이크는 처치 · 구슬 흡수가 초당 수십 번 일어나므로 "언제 소리를 생략하는가"를 여기 한곳에서 판단한다.
    /// Unity를 모르는 순수 클래스이고 시간을 인자로 받으므로 EditMode에서 프레임 없이 검증한다.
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
        /// now에 id를 재생해도 되는지. 되면 재생한 것으로 기록하고 기본 피치(연속 상승 반영, 1 = 원래)를 돌려준다.
        /// clipSeconds는 동시 재생 수를 세는 데 쓴다 (피치가 높으면 그만큼 빨리 끝난다).
        /// </summary>
        public bool TryPlay(SoundId id, SoundRule rule, float now, float clipSeconds, out float pitch)
        {
            pitch = 1f;
            if (!tracks.TryGetValue(id, out var track))
                tracks[id] = track = new Track();

            // 연속 상승은 "요청" 기준으로 센다: 간격 때문에 생략된 구슬도 연속으로 먹은 것이다
            if (rule.RisingPitch)
            {
                track.Streak = now - track.LastRequested < resetSeconds ? track.Streak + 1 : 0;
                track.LastRequested = now;
            }

            if (rule.MinInterval > 0f && now - track.LastPlayed < rule.MinInterval)
                return false;

            for (int i = track.EndTimes.Count - 1; i >= 0; i--) // 람다 없이 (초당 수십 번 불려 할당을 피한다)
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
    /// 게임 상태별로 낼 수 있는 소리 분류 (7-L 규칙 · 예외). 일시정지 중에는 UI만, 게임 오버 · 클리어 뒤에는 전투 소리를 새로 내지 않는다.
    /// 레벨업 카드 중에는 게임 시간이 멈춰 전투 소리가 원래 생기지 않으므로 막지 않는다 (무공 Lv3 같은 카드 결과 소리는 나야 한다).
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
