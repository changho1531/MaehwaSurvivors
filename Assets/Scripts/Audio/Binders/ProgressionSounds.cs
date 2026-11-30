using Game.Core;
using Game.Progression;
using Game.UI;
using Game.Weapons;
using UnityEngine;

namespace Game.Audio
{
    /// <summary>
    /// 성장: 레벨업(카드가 뜨기 직전) · 카드 한 장 등장 · 카드 선택 · 무공 Lv3 · 성장 완료.
    /// 성장 완료는 늘 마지막 무공의 Lv3와 같은 프레임에 오므로, 두 소리를 프레임 끝(LateUpdate)까지 모았다가 성장 완료만 낸다.
    /// </summary>
    public class ProgressionSounds : SoundBinder
    {
        [SerializeField] LevelUpFlow flow;
        [SerializeField] LevelUpCardView cardView;
        [SerializeField] WeaponInventory inventory;

        bool pendingSkillMax;
        bool pendingGrowth;

        void OnEnable()
        {
            if (Fsm != null)
                Fsm.StateChanged += OnStateChanged;
            if (flow != null)
                flow.CardChosen += OnCardChosen;
            if (cardView != null)
                cardView.CardAppeared += OnCardAppeared;
            if (inventory != null)
            {
                inventory.WeaponUpgraded += OnUpgraded;
                inventory.AllWeaponsMaxed += OnAllMaxed;
            }
        }

        void OnDisable()
        {
            if (Fsm != null)
                Fsm.StateChanged -= OnStateChanged;
            if (flow != null)
                flow.CardChosen -= OnCardChosen;
            if (cardView != null)
                cardView.CardAppeared -= OnCardAppeared;
            if (inventory != null)
            {
                inventory.WeaponUpgraded -= OnUpgraded;
                inventory.AllWeaponsMaxed -= OnAllMaxed;
            }
        }

        // Play → LevelUp 전이 = 카드가 처음 뜨기 직전. 연달아 고르는 다음 카드에는 다시 울리지 않는다
        static void OnStateChanged(GameState previous, GameState next)
        {
            if (previous == GameState.Play && next == GameState.LevelUp)
                Play(SoundId.LevelUp);
        }

        static void OnCardAppeared(int index) => Play(SoundId.Card_Appear);
        static void OnCardChosen(int index) => Play(SoundId.Card_Select);

        void OnUpgraded(Weapon weapon, int level)
        {
            if (level >= weapon.Data.maxLevel)
                pendingSkillMax = true;
        }

        void OnAllMaxed() => pendingGrowth = true;

        void LateUpdate()
        {
            if (pendingGrowth)
                Play(SoundId.Growth_Complete); // 같은 프레임의 Lv3 소리는 생략
            else if (pendingSkillMax)
                Play(SoundId.Skill_Max);
            pendingGrowth = pendingSkillMax = false;
        }
    }
}
