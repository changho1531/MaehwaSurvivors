namespace Game.Dialogue
{
    /// <summary>
    /// ALL_MAXED: 모든 스킬이 최대 레벨 = 성장 완료 (높음).
    /// 마지막 스킬의 SKILL_MAXED(중)와 같은 프레임에 생기므로 그보다 높아야 들린다
    /// </summary>
    public class AllMaxedTrigger : DialogueTrigger
    {
        protected override DialogueSituation Situation => DialogueSituation.ALL_MAXED;
        protected override DialoguePriority Priority => DialoguePriority.High;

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
