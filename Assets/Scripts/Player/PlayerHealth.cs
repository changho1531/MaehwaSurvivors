using System;
using Game.Core;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// 플레이어 HP.
    /// 데미지 공급원은 TakeDamage만 부르고 사망·GameOver 판정은 여기서만 한다. 연출·HUD는 이벤트 구독.
    /// </summary>
    public class PlayerHealth : MonoBehaviour
    {
        [SerializeField] PlayerData data;

        Health health;

        /// <summary>(받은 데미지) — 피격 연출용</summary>
        public event Action<float> Damaged;
        /// <summary>(현재 HP, 최대 HP) — HUD용</summary>
        public event Action<float, float> HealthChanged;
        /// <summary>사망. 한 런에 1회만 발행된다.</summary>
        public event Action Died;
        /// <summary>(실제로 찬 양) — 회복 표시용</summary>
        public event Action<float> Healed;

        public PlayerData Data => data;
        public float CurrentHp => Health.Current;
        public float MaxHp => Health.Max;
        public bool IsDead => Health.IsDead;
        /// <summary>디버그 무적 (F2)</summary>
        public bool Invincible { get; set; }

        /// <summary>보스 처치 연출처럼 "이미 이긴" 동안. 디버그 무적과 따로 둔다</summary>
        public bool DamageLocked { get; set; }

        /// <summary>
        /// 사망한 프레임 (-1 = 살아 있음).
        /// 보스 처치와 같은 프레임이면 클리어 우선 판단에 쓴다
        /// </summary>
        public int DiedFrame { get; private set; } = -1;

        /// <summary>
        /// 받는 피해 배율 (기본 1, 자하호신강 막이 켜지면 1 − 감소율).
        /// 모든 데미지가 TakeDamage를 지나므로 공급원이 늘어도 감소를 따로 처리하지 않는다
        /// </summary>
        public float IncomingDamageMultiplier { get; set; } = 1f;
        public bool IsDamageReduced => IncomingDamageMultiplier < 1f;

        // 처음 읽을 때 만든다 (??= : null일 때만 대입)
        Health Health => health ??= new Health(data.maxHp);

        void Start()
        {
            HealthChanged?.Invoke(Health.Current, Health.Max);
        }

        /// <summary>데미지 적용. 사망 후·일시정지 중이면 무시하고 false.</summary>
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

        /// <summary>
        /// 회복.
        /// 0이면 이벤트를 내지 않는다 (가득 차 있으면 표시 없음)
        /// </summary>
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
