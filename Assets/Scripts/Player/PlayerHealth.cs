using System;
using Game.Core;
using UnityEngine;

namespace Game.Player
{
    // 데미지 공급원은 TakeDamage만 부르고 사망·GameOver 판정은 여기서만 한다. 연출·HUD는 이벤트 구독.
    public class PlayerHealth : MonoBehaviour
    {
        [SerializeField] PlayerData data;

        Health health;

        public event Action<float> Damaged;
        public event Action<float, float> HealthChanged;
        public event Action Died;
        public event Action<float> Healed;

        public PlayerData Data => data;
        public float CurrentHp => Health.Current;
        public float MaxHp => Health.Max;
        public bool IsDead => Health.IsDead;
        // 디버그 무적 (F2)
        public bool Invincible { get; set; }

        // 보스 처치 연출처럼 "이미 이긴" 동안. 디버그 무적과 따로 둔다
        public bool DamageLocked { get; set; }

        // 보스 처치와 같은 프레임이면 클리어 우선 판단에 쓴다
        public int DiedFrame { get; private set; } = -1;

        // 모든 데미지가 TakeDamage를 지나므로 공급원이 늘어도 감소를 따로 처리하지 않는다
        public float IncomingDamageMultiplier { get; set; } = 1f;
        public bool IsDamageReduced => IncomingDamageMultiplier < 1f;

        Health Health => health ??= new Health(data.maxHp);

        void Start()
        {
            HealthChanged?.Invoke(Health.Current, Health.Max);
        }

        public bool TakeDamage(float amount)
        {
            if (Time.timeScale <= 0f || Invincible || DamageLocked)
                return false;
            amount *= Mathf.Max(0f, IncomingDamageMultiplier);
            if (!Health.TryDamage(amount, out bool justDied))
                return false;

            Damaged?.Invoke(amount);
            HealthChanged?.Invoke(Health.Current, Health.Max);
            if (justDied)
            {
                DiedFrame = Time.frameCount;
                Died?.Invoke();
                // 같은 프레임에 레벨업이 겹쳐도 FSM이 GameOver → LevelUp을 막는다
                GameManager.TryChangeState(GameState.GameOver);
            }
            return true;
        }

        // 0이면 이벤트를 내지 않는다 (가득 차 있으면 표시 없음)
        public float Heal(float amount)
        {
            float healed = Health.Heal(amount);
            if (healed <= 0f)
                return 0f;

            Healed?.Invoke(healed);
            HealthChanged?.Invoke(Health.Current, Health.Max);
            return healed;
        }
    }
}
