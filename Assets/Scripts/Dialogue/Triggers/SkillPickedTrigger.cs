using Game.Core;
using Game.Weapons;

namespace Game.Dialogue
{
    /// <summary>
    /// SKILL_PICKED: 대기 레벨업이 모두 끝나 Play로 돌아온 순간 1회 (중). 여러 장을 연달아 골랐으면 마지막 카드를 말한다.
    /// 카드 화면 밖(개발자 모드 획득 등)에서 생긴 획득 · 강화는 세지 않는다.
    /// </summary>
    public class SkillPickedTrigger : DialogueTrigger
    {
        protected override DialogueSituation Situation => DialogueSituation.SKILL_PICKED;
        protected override DialoguePriority Priority => DialoguePriority.Mid;

        string lastPick;

        void OnEnable()
        {
            if (Director.Inventory != null)
            {
                Director.Inventory.WeaponAcquired += OnAcquired;
                Director.Inventory.WeaponUpgraded += OnUpgraded;
            }
            if (Director.LevelUpFlow != null)
                Director.LevelUpFlow.ChoiceClosed += OnChoiceClosed;
        }

        void OnDisable()
        {
            if (Director.Inventory != null)
            {
                Director.Inventory.WeaponAcquired -= OnAcquired;
                Director.Inventory.WeaponUpgraded -= OnUpgraded;
            }
            if (Director.LevelUpFlow != null)
                Director.LevelUpFlow.ChoiceClosed -= OnChoiceClosed;
        }

        void OnAcquired(Weapon weapon) => Remember(weapon, "신규 획득");
        void OnUpgraded(Weapon weapon, int level) => Remember(weapon, "강화");

        void Remember(Weapon weapon, string kind)
        {
            if (GameManager.IsIn(GameState.LevelUp))
                lastPick = $"{weapon.Data.displayName} Lv{weapon.Level} {kind}";
        }

        void OnChoiceClosed()
        {
            if (lastPick != null)
                Raise(lastPick);
            lastPick = null;
        }
    }
}
