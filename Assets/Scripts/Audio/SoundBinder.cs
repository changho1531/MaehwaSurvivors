using Game.Core;
using Game.Enemies;
using Game.Weapons;
using UnityEngine;

namespace Game.Audio
{
    /// <summary>
    /// [패턴: Observer] 사운드 연결부 공통 (설계서 7-L 구조). 기존 이벤트를 구독해 Play만 부른다 — 대사 감지기(DialogueTrigger)와 같은 방식.
    /// 연결부는 기능별로 나뉘어 있어, 새 무기 · 적의 소리는 연결부 클래스 하나를 추가하면 되고 기존 코드는 고치지 않는다 (OCP).
    /// AudioManager가 없으면(사운드 없는 테스트 씬 등) 아무 일도 하지 않는다.
    /// </summary>
    public abstract class SoundBinder : MonoBehaviour
    {
        protected static bool Play(SoundId id) => AudioManager.Current != null && AudioManager.Current.Play(id);

        protected static GameStateMachine Fsm => GameManager.Current != null ? GameManager.Current.StateMachine : null;
    }

    /// <summary>
    /// 적 종류 하나의 소리 연결부. 적은 풀에서 계속 꺼내지고 돌아가므로, EnemyRegistry의 등록 · 해제 이벤트로
    /// 그 종류(TBehaviour가 붙은 적)가 나올 때 구독하고 들어갈 때 해제한다. 스포너 · 적 코드는 사운드를 모른다.
    /// </summary>
    public abstract class EnemyTypeSounds<TBehaviour> : SoundBinder where TBehaviour : Component
    {
        protected abstract void Bind(TBehaviour target);
        protected abstract void Unbind(TBehaviour target);

        protected virtual void OnEnable()
        {
            EnemyRegistry.Added += OnAdded;
            EnemyRegistry.Removed += OnRemoved;
            foreach (var enemy in EnemyRegistry.Active)
                OnAdded(enemy);
        }

        protected virtual void OnDisable()
        {
            EnemyRegistry.Added -= OnAdded;
            EnemyRegistry.Removed -= OnRemoved;
            foreach (var enemy in EnemyRegistry.Active)
                OnRemoved(enemy);
        }

        void OnAdded(Enemy enemy)
        {
            if (enemy != null && enemy.TryGetComponent(out TBehaviour target))
            {
                Unbind(target); // 혹시 두 번 등록돼도 한 번만 듣게
                Bind(target);
            }
        }

        void OnRemoved(Enemy enemy)
        {
            if (enemy != null && enemy.TryGetComponent(out TBehaviour target))
                Unbind(target);
        }
    }

    /// <summary>
    /// 무기 종류 하나의 소리 연결부. 무기는 카드로 얻을 때 플레이어에 붙으므로 WeaponAcquired로 그 종류를 찾아 구독한다.
    /// 무기 코드는 사운드를 모르고, 자기 이벤트(발사 · 베기 · 막 켜짐 …)만 낸다.
    /// </summary>
    public abstract class WeaponTypeSounds<TWeapon> : SoundBinder where TWeapon : Weapon
    {
        [SerializeField] protected WeaponInventory inventory;

        TWeapon bound;

        protected abstract void Bind(TWeapon weapon);
        protected abstract void Unbind(TWeapon weapon);

        void OnEnable()
        {
            if (inventory == null)
                return;
            inventory.WeaponAcquired += OnAcquired;
            foreach (var weapon in inventory.Owned) // 시작 무기는 이 구독보다 먼저 붙는다
                OnAcquired(weapon);
        }

        void OnDisable()
        {
            if (inventory != null)
                inventory.WeaponAcquired -= OnAcquired;
            if (bound != null)
                Unbind(bound);
            bound = null;
        }

        void OnAcquired(Weapon weapon)
        {
            if (weapon is not TWeapon typed || typed == bound)
                return;
            if (bound != null)
                Unbind(bound);
            bound = typed;
            Bind(typed);
        }
    }
}
