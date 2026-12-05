namespace Game.Core
{
    // 일시정지 규칙을 한곳에 모아, 각 시스템은 Time.deltaTime만 쓰면 Pause·LevelUp 중에 멈춘다
    public static class TimeScalePolicy
    {
        public static float For(GameState state)
        {
            return state is GameState.Pause or GameState.LevelUp or GameState.GameOver or GameState.GameClear ? 0f : 1f;
        }
    }
}
