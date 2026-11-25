namespace Game.Dialogue
{
    /// <summary>ALL_MAXED: 모든 스킬이 최대 레벨 = 성장 완료 (낮음).</summary>
    public class AllMaxedTrigger : DialogueTrigger
    {
        protected override DialogueSituation Situation => DialogueSituation.ALL_MAXED;
        protected override DialoguePriority Priority => DialoguePriority.Low;

        void OnEnable()
        {
            if (Director.Inventory != null)
                Director.Inventory.AllWeaponsMaxed += OnAllMaxed;
        }

        void OnDisable()
        {
            if (Director.Inventory != null)
                Director.Inventory.AllWeaponsMaxed -= OnAllMaxed;
        }

        void OnAllMaxed() => Raise();
    }
}
