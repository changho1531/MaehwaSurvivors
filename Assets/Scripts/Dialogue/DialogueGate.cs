using System.Collections.Generic;

namespace Game.Dialogue
{
    /// <summary>
    /// 대사 요청 허용 판단 (13절 규칙 1 · 3 · 8). 시간은 호출하는 쪽이 넘겨준다(실시간) — 그래서 EditMode에서 바로 검증된다.
    /// 최소 간격 · 요청 1건 · 연속 실패 자동 중지는 모두 Groq 한도와 "꺼진 서버를 계속 두드리지 않기"를 위한 것.
    /// </summary>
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

        public bool CanRequest(float now) => !InFlight && now >= pausedUntil && now - lastShownAt >= minInterval;

        public void OnSent() => InFlight = true;

        /// <summary>대사가 화면에 떴다. 최소 간격은 이때부터 잰다.</summary>
        public void OnShown(float now)
        {
            InFlight = false;
            failStreak = 0;
            lastShownAt = now;
        }

        /// <summary>응답이 왔지만 쓰지 않음(게임 오버 등). 실패도 성공도 아니다.</summary>
        public void OnDiscarded() => InFlight = false;

        public void OnFailed(float now)
        {
            InFlight = false;
            if (++failStreak < failuresBeforePause)
                return;
            failStreak = 0;
            pausedUntil = now + pauseSeconds;
        }

        /// <summary>같은 순간 여러 상황 중 우선순위가 가장 높은 것, 같으면 먼저 생긴 것 (규칙 2). 없으면 -1.</summary>
        public static int PickIndex(IReadOnlyList<DialoguePriority> priorities)
        {
            int best = -1;
            for (int i = 0; i < priorities.Count; i++)
                if (best < 0 || priorities[i] > priorities[best])
                    best = i;
            return best;
        }
    }
}
