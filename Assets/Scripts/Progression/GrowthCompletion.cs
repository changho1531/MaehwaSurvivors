using Game.Weapons;
using UnityEngine;

namespace Game.Progression
{
    /// <summary>성장 완료 연결: 모든 무기가 최대 레벨이 되면 구슬 드롭 중지 + 경험치 바 MAX. 무기와 XP 시스템이 서로를 모르도록 연결만 맡는다.</summary>
    public class GrowthCompletion : MonoBehaviour
    {
        [SerializeField] WeaponInventory inventory;
        [SerializeField] XpDropper dropper;
        [SerializeField] PlayerLevel playerLevel;

        void OnEnable()
        {
            inventory.AllWeaponsMaxed += OnAllWeaponsMaxed;
            if (inventory.AllMaxed)
                OnAllWeaponsMaxed();
        }

        void OnDisable()
        {
            inventory.AllWeaponsMaxed -= OnAllWeaponsMaxed;
        }

        void OnAllWeaponsMaxed()
        {
            dropper.StopDropsAndClear();
            playerLevel.MarkMaxed();
        }
    }
}
