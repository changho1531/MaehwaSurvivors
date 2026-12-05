using UnityEngine;

namespace Game.Weapons
{
    /// <summary>
    /// [템플릿 메서드 + OCP] 공통 쿨타임 루프: 쿨타임 → TryStartAttack → 끝날 때까지 TickAttack → 다시 쿨타임.
    /// 하위 클래스는 "어떻게 공격하나"만 구현한다. 끝난 뒤에 쿨타임을 시작하므로 지속형 공격이 겹치지 않는다.
    /// </summary>
    [DefaultExecutionOrder(20)] // PlayerFacing(10)이 이번 프레임 방향을 정한 뒤에 공격한다
    public abstract class Weapon : MonoBehaviour
    {
        float cooldownRemaining;
        float cooldownTotal;

        public WeaponData Data { get; private set; }
        public int Level { get; private set; }
        public bool IsAttacking { get; private set; }

        /// <summary>
        /// 플레이어 원점(발 위치)에서 무기 원점(몸통 중앙)까지.
        /// 발밑이 아니라 몸통 중앙에서 칼이 나가 보이게
        /// </summary>
        public Vector2 OriginOffset { get; set; }

        /// <summary>투사체 발사 위치·부채꼴 판정 중심·이펙트 피벗의 공통 기준점.</summary>
        public Vector2 Origin => (Vector2)transform.position + OriginOffset;

        /// <summary>WeaponInventory가 무기를 붙인 직후 한 번 호출한다.</summary>
        public void Init(WeaponData data, int level)
        {
            Data = data;
            Level = level;
            OnInit();
        }

        /// <summary>
        /// 레벨 변경.
        /// 진행 중인 공격은 시작 때 수치로 끝까지, 다음 발동부터 새 수치
        /// </summary>
        public void SetLevel(int level)
        {
            Level = Mathf.Clamp(level, 1, Data.maxLevel);
            OnLevelChanged();
        }

        protected virtual void OnInit() { }

        /// <summary>
        /// 강화 직후.
        /// 공격형은 다음 발동 때 수치를 읽어 할 일이 없고, 상시형(매화보)만 여기서 갱신한다
        /// </summary>
        protected virtual void OnLevelChanged() { }

        /// <summary>
        /// 공격을 시작할 수 있으면 시작하고 true.
        /// false면 쿨타임 끝난 상태로 대기
        /// </summary>
        protected abstract bool TryStartAttack();

        /// <summary>진행 중인 공격을 dt만큼 진행하고, 끝났으면 true.</summary>
        protected virtual bool TickAttack(float dt) => true;

        protected virtual void Update()
        {
            float dt = Time.deltaTime;
            if (Data == null || dt <= 0f)
                return;

            if (IsAttacking)
            {
                if (!TickAttack(dt))
                    return;
                FinishAttack();
                // 쿨타임 0이면 같은 프레임에 다음 공격을 시작해 이펙트가 끊기지 않게
                if (cooldownRemaining > 0f)
                    return;
            }
            else if (cooldownRemaining > 0f)
            {
                cooldownRemaining -= dt;
                if (cooldownRemaining > 0f)
                    return; // 한 프레임 쉬면 쿨타임마다 1프레임씩 늦어진다
            }

            if (!TryStartAttack())
                return;

            IsAttacking = true;
            if (TickAttack(0f))
                FinishAttack();
        }

        /// <summary>
        /// HUD 무기 슬롯이 그릴 상태.
        /// 슬롯 UI는 무기 종류를 모르고 이것만 읽는다. 새 무기는 필요하면 이것이나 AttackRemainingRatio만 재정의한다
        /// </summary>
        public virtual WeaponSlotState GetSlotState()
        {
            if (IsAttacking)
                return new WeaponSlotState(1f, true, Mathf.Clamp01(AttackRemainingRatio), false);
            float progress = cooldownTotal > 0f ? 1f - Mathf.Clamp01(cooldownRemaining / cooldownTotal) : 1f;
            return new WeaponSlotState(progress, false, 0f, false);
        }

        /// <summary>진행 중인 공격의 남은 비율 (1 → 0).</summary>
        protected virtual float AttackRemainingRatio => 1f;

        void FinishAttack()
        {
            IsAttacking = false;
            cooldownRemaining = cooldownTotal = Data.GetCooldown(Level);
        }
    }

    /// <summary>데이터 타입을 고정한 무기 베이스. 하위 클래스가 매번 캐스팅하지 않게 한다.</summary>
    public abstract class Weapon<TData> : Weapon where TData : WeaponData
    {
        public new TData Data => (TData)base.Data;
    }
}
