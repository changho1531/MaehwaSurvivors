namespace Game.Dialogue
{
    /// <summary>BOSS_SUMMONED: [보스 소환] 버튼으로 조기 소환한 직후 (낮음). 10분 자동 등장은 ELITE_SEEN이 맡는다.</summary>
    public class BossSummonedTrigger : DialogueTrigger
    {
        protected override DialogueSituation Situation => DialogueSituation.BOSS_SUMMONED;
        protected override DialoguePriority Priority => DialoguePriority.Low;

        void OnEnable()
        {
            if (Director.Waves != null)
                Director.Waves.BossPhaseStarted += OnBossPhase;
        }

        void OnDisable()
        {
            if (Director.Waves != null)
                Director.Waves.BossPhaseStarted -= OnBossPhase;
        }

        void OnBossPhase(bool early, float elapsed)
        {
            if (early)
                Raise($"{(int)elapsed / 60}분 {(int)elapsed % 60}초에 조기 소환");
        }
    }
}
