using System;
using System.Collections.Generic;

namespace Game.Core
{
    // [FSM] bool 플래그 여러 개로는 "일시정지 중 레벨업" 같은 잘못된 조합이 생기므로, 상태 하나 + 허용 전이표로 제한한다.
    // Pause는 진입 전 상태를 기억해 그 상태로만 재개한다.
    public class GameStateMachine
    {
        static readonly Dictionary<GameState, GameState[]> Transitions = new()
        {
            { GameState.Title, new[] { GameState.Play } },
            { GameState.Play, new[] { GameState.Pause, GameState.LevelUp, GameState.GameOver, GameState.GameClear } },
            { GameState.Pause, new[] { GameState.Play, GameState.LevelUp, GameState.Title } },
            { GameState.LevelUp, new[] { GameState.Play, GameState.Pause } },
            // 보스 처치와 사망이 같은 프레임이면 클리어 우선
            { GameState.GameOver, new[] { GameState.Play, GameState.Title, GameState.GameClear } },
            { GameState.GameClear, new[] { GameState.Play, GameState.Title } },
        };

        public event Action<GameState, GameState> StateChanged;

        public GameState Current { get; private set; }

        public GameState StateBeforePause { get; private set; } = GameState.Play;

        public GameStateMachine(GameState initial = GameState.Title)
        {
            Current = initial;
        }

        public static bool CanTransition(GameState from, GameState to)
        {
            return Transitions.TryGetValue(from, out var targets) && Array.IndexOf(targets, to) >= 0;
        }

        public bool TryChangeState(GameState next)
        {
            if (!CanTransition(Current, next))
                return false;
            if (Current == GameState.Pause && next != GameState.Title && next != StateBeforePause)
                return false;

            var previous = Current;
            if (next == GameState.Pause)
                StateBeforePause = previous;
            Current = next;
            StateChanged?.Invoke(previous, next);
            return true;
        }

        public bool TryResume()
        {
            return Current == GameState.Pause && TryChangeState(StateBeforePause);
        }
    }
}
