using System;
using Game.Player;
using UnityEngine;

namespace Game.Weapons
{
    /// <summary>
    /// 주기형 피해 감소막 (자하호신강). "막이 켜진 시간 = 공격 진행 시간"으로 봐서, 꺼진 뒤부터 쿨타임 · 중복 켜짐 방지가 공통 루프로 보장된다.
    /// 감소는 PlayerHealth의 받는 피해 배율 하나로 처리해 데미지 공급원은 막을 모른다.
    /// </summary>
    public class ShieldWeapon : Weapon<ShieldWeaponData>
    {
        PlayerHealth health;
        ShieldEffect effect;
        float remaining;
        float duration;
        bool healOnEnd; // 켜질 때 수치로 끝까지 (중간 레벨업은 다음 발동부터)

        /// <summary>(감소율, 지속시간)</summary>
        public event Action<float, float> ShieldStarted;
        /// <summary>(회복량, 0이면 회복 없음)</summary>
        public event Action<float> ShieldEnded;

        public bool IsShieldActive => IsAttacking;
        public ShieldEffect Effect => effect;

        protected override void OnInit()
        {
            health = GetComponent<PlayerHealth>();
            if (Data.effectPrefab != null)
            {
                // 플레이어를 따라다닌다 (바닥 고정 장판과 구분)
                effect = Instantiate(Data.effectPrefab, transform);
                effect.transform.localPosition = OriginOffset;
                effect.Bind(health);
            }
        }

        protected override bool TryStartAttack()
        {
            float reduction = Data.GetReduction(Level);
            duration = Data.GetDuration(Level);
            remaining = duration;
            healOnEnd = Level >= Data.maxLevel;

            if (health != null)
                health.IncomingDamageMultiplier = 1f - reduction;
            if (effect != null)
                effect.Begin(duration);

            ShieldStarted?.Invoke(reduction, duration);
            return true;
        }

        protected override float AttackRemainingRatio => duration > 0f ? remaining / duration : 0f;

        protected override bool TickAttack(float dt)
        {
            remaining -= dt;
            if (remaining > 0f)
                return false;

            EndShield();
            return true;
        }

        void EndShield()
        {
            float healed = 0f;
            if (health != null)
            {
                health.IncomingDamageMultiplier = 1f;
                if (healOnEnd && !health.IsDead)
                    healed = health.Heal(Data.GetHealAmount(Level, health.CurrentHp, health.MaxHp));
            }
            if (effect != null)
                effect.End(healed);
            ShieldEnded?.Invoke(healed);
        }

        void OnDestroy()
        {
            // 켜진 채 무기가 사라져도 감소가 남지 않게
            if (IsAttacking && health != null)
                health.IncomingDamageMultiplier = 1f;
        }
    }
}
