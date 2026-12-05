using Game.Weapons;

namespace Game.Dialogue
{
    /// <summary>SKILL_MAXED: 스킬이 최대 레벨이 된 순간 (중).</summary>
    public class SkillMaxedTrigger : DialogueTrigger
    {
        protected override DialogueSituation Situation => DialogueSituation.SKILL_MAXED;
        protected override DialoguePriority Priority => DialoguePriority.Mid;

        void OnEnable()
        {
            if (Director.Inventory != null)
                Director.Inventory.WeaponUpgraded += OnUpgraded;
        }

        void OnDisable()
        {
            if (Director.Inventory != null)
                Director.Inventory.WeaponUpgraded -= OnUpgraded;
        }

        void OnUpgraded(Weapon weapon, int level)
        {
            if (level >= weapon.Data.maxLevel)
                Raise(weapon.Data.displayName);
        }
    }
}
