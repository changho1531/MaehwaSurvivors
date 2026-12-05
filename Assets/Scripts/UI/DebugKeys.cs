using Game.Core;
using Game.Enemies;
using Game.Player;
using Game.Progression;
using Game.Weapons;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game.UI
{
    // 시연용 디버그 키 (에디터·Development Build에서만). 기존 시스템의 공개 진입점만 불러 디버그 전용 우회 경로를 만들지 않는다.
    public class DebugKeys : MonoBehaviour
    {
        [SerializeField] PlayerLevel playerLevel;
        [SerializeField] PlayerHealth playerHealth;
        [SerializeField] WeaponInventory inventory;
        [SerializeField] EnemySpawner spawner;
        [Tooltip("F3으로 즉시 획득할 무기 (화산십이검)")]
        [SerializeField] WeaponData quickAcquireWeapon;
        [SerializeField] Text label;

        public WeaponInventory Inventory => inventory;

        void Awake()
        {
            if (!Debug.isDebugBuild)
            {
                if (label != null)
                    label.gameObject.SetActive(false);
                enabled = false;
                return;
            }
            RefreshLabel();
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            // 카드·일시정지·결과 화면 중에는 상태가 꼬이지 않게 플레이 중에만
            if (keyboard == null || !GameManager.IsIn(GameState.Play))
                return;

            if (keyboard.f1Key.wasPressedThisFrame) LevelUpNow();
            if (keyboard.f2Key.wasPressedThisFrame) ToggleInvincible();
            if (keyboard.f3Key.wasPressedThisFrame) AcquireQuickWeapon();
            if (keyboard.f4Key.wasPressedThisFrame) MaxOwnedWeapons();
            if (keyboard.f5Key.wasPressedThisFrame) ToggleFastestSpawn();
        }

        // F1: 평소와 같은 레벨업 흐름을 탄다
        public void LevelUpNow() => playerLevel.AddXp(playerLevel.RequiredXp);

        // F2
        public void ToggleInvincible()
        {
            playerHealth.Invincible = !playerHealth.Invincible;
            RefreshLabel();
        }

        // F3
        public void AcquireQuickWeapon() => inventory.Acquire(quickAcquireWeapon);

        // F4: 강화 이벤트·성장 완료 판정도 평소처럼 일어난다
        public void MaxOwnedWeapons()
        {
            foreach (var weapon in inventory.Owned)
                while (inventory.Upgrade(weapon.Data)) { }
        }

        // F5
        public void ToggleFastestSpawn()
        {
            spawner.ForceFastest = !spawner.ForceFastest;
            RefreshLabel();
        }

        void RefreshLabel()
        {
            if (label == null)
                return;
            label.text = "DEBUG"
                + (playerHealth != null && playerHealth.Invincible ? "  무적" : "")
                + (spawner != null && spawner.ForceFastest ? "  스폰 최대" : "");
        }
    }
}
