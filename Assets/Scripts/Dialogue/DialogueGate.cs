using System.Collections.Generic;

namespace Game.Dialogue
{
    // 대사 요청 가능 여부: 최소 간격(시끄러움·무료 한도), 응답 대기 중 1건만, 연속 실패 시 잠시 중지(꺼진 서버를 계속 두드리지 않게).
    // 시간을 밖에서 받는 순수 클래스라 EditMode에서 검증한다.
    public class DialogueGate
    {
        readonly float minInterval;
        readonly int failuresBeforePause;
        readonly float pauseSeconds;

        float lastShownAt = float.NegativeInfinity;
        float pausedUntil = float.NegativeInfinity;
        int failStreak;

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

        public void OnShown(float now)
        {
            InFlight = false;
            failStreak = 0;
            lastShownAt = now;
        }

        // 응답은 왔지만 쓰지 않음(게임 오버 등) — 실패도 성공도 아니다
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

        // 우선순위가 같으면 먼저 생긴 것. 없으면 -1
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
