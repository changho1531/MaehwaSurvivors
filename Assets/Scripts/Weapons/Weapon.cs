using UnityEngine;

namespace Game.Weapons
{
    // [템플릿 메서드 + OCP] 공통 쿨타임 루프: 쿨타임 → TryStartAttack → 끝날 때까지 TickAttack → 다시 쿨타임.
    // 하위 클래스는 "어떻게 공격하나"만 구현한다. 끝난 뒤에 쿨타임을 시작하므로 지속형 공격이 겹치지 않는다.
    [DefaultExecutionOrder(20)] // PlayerFacing(10)이 이번 프레임 방향을 정한 뒤에 공격한다
    public abstract class Weapon : MonoBehaviour
    {
        float cooldownRemaining;
        float cooldownTotal;

        public WeaponData Data { get; private set; }
        public int Level { get; private set; }
        public bool IsAttacking { get; private set; }

        // 발밑이 아니라 몸통 중앙에서 칼이 나가 보이게
        public Vector2 OriginOffset { get; set; }

        public Vector2 Origin => (Vector2)transform.position + OriginOffset;

        public void Init(WeaponData data, int level)
        {
            Data = data;
            Level = level;
            OnInit();
        }

        // 진행 중인 공격은 시작 때 수치로 끝까지, 다음 발동부터 새 수치
        public void SetLevel(int level)
        {
            Level = Mathf.Clamp(level, 1, Data.maxLevel);
            OnLevelChanged();
        }

        protected virtual void OnInit() { }

        // 공격형은 다음 발동 때 수치를 읽어 할 일이 없고, 상시형(매화보)만 여기서 갱신한다
        protected virtual void OnLevelChanged() { }

        // false면 쿨타임 끝난 상태로 대기
        protected abstract bool TryStartAttack();

        // 끝났으면 true. 즉발형은 기본 구현 그대로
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

        // 슬롯 UI는 무기 종류를 모르고 이것만 읽는다. 새 무기는 필요하면 이것이나 AttackRemainingRatio만 재정의한다
        public virtual WeaponSlotState GetSlotState()
        {
            if (IsAttacking)
                return new WeaponSlotState(1f, true, Mathf.Clamp01(AttackRemainingRatio), false);
            float progress = cooldownTotal > 0f ? 1f - Mathf.Clamp01(cooldownRemaining / cooldownTotal) : 1f;
            return new WeaponSlotState(progress, false, 0f, false);
        }

        // 지속형(막·콤보)만 재정의
        protected virtual float AttackRemainingRatio => 1f;

        void FinishAttack()
        {
            IsAttacking = false;
            cooldownRemaining = cooldownTotal = Data.GetCooldown(Level);
        }
    }

    public abstract class Weapon<TData> : Weapon where TData : WeaponData
    {
        public new TData Data => (TData)base.Data;
    }
}
