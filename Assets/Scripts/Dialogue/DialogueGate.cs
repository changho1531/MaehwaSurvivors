using System.Collections.Generic;

namespace Game.Dialogue
{
    /// <summary>
    /// 대사 요청 문지기: "지금 서버에 요청해도 되나"만 판단한다.
    /// 최소 간격(시끄러움 · 무료 한도), 응답 대기 중 1건만, 연속 실패 시 잠시 중지(꺼진 서버를 계속 두드리지 않게).
    /// 시간을 밖에서 받는 순수 클래스라 EditMode에서 검증한다.
    /// </summary>
    public class DialogueGate
    {
        readonly float minInterval;
        readonly int failuresBeforePause;
        readonly float pauseSeconds;

        float lastShownAt = float.NegativeInfinity;
        float pausedUntil = float.NegativeInfinity;
        int failStreak;

        /// <summary>응답을 기다리는 요청이 있다.</summary>
        public bool InFlight { get; private set; }

        public DialogueGate(float minInterval, int failuresBeforePause, float pauseSeconds)
        {
            this.minInterval = minInterval;
            this.failuresBeforePause = failuresBeforePause;
            this.pauseSeconds = pauseSeconds;
        }

        public bool CanRequest(float now)
        {
            bool waiting = InFlight;
            bool paused = now < pausedUntil;
            bool tooSoon = now - lastShownAt < minInterval;
            return !waiting && !paused && !tooSoon;
        }

        public void OnSent() => InFlight = true;

        /// <summary>대사가 화면에 떴다. 최소 간격은 이때부터 잰다.</summary>
        public void OnShown(float now)
        {
            InFlight = false;
            failStreak = 0;
            lastShownAt = now;
        }

        /// <summary>응답은 왔지만 쓰지 않음(게임 오버 등) — 실패도 성공도 아니다</summary>
        public void OnDiscarded() => InFlight = false;

        public void OnFailed(float now)
        {
            InFlight = false;
            failStreak++;
            if (failStreak < failuresBeforePause)
                return;
            failStreak = 0;
            pausedUntil = now + pauseSeconds;
        }

        /// <summary>우선순위가 같으면 먼저 생긴 것. 없으면 -1</summary>
        public static int PickIndex(IReadOnlyList<DialoguePriority> priorities)
        {
            int best = -1;
            for (int i = 0; i < priorities.Count; i++)
            {
                if (best < 0 || priorities[i] > priorities[best])
                    best = i;
            }
            return best;
        }
    }
}
