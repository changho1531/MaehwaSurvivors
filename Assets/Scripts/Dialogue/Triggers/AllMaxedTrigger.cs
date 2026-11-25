namespace Game.Dialogue
{
    /// <summary>
    /// ALL_MAXED: 모든 스킬이 최대 레벨 = 성장 완료 (높음).
    /// 성장 완료는 늘 마지막 스킬의 SKILL_MAXED(중)와 같은 프레임에 생기므로, 명세대로 낮음이면 절대 들리지 않는다 → 그보다 높게.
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
