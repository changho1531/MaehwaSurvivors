using System;
using Game.Player;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// 혈영궁수 행동: 사거리 밖이면 다가가고, 안이면 멈춰 떨림(쏘기 직전 신호) → 그 순간 플레이어 위치로 1발 → 대기를 반복한다.
    /// 가까이 와도 물러나지 않는다.
    /// </summary>
    public class ArcherBehaviour : EnemyBehaviour
    {
        [Tooltip("떨림 연출로 흔들 그림(자식). 몸통(물리)을 흔들지 않도록 그림만 움직인다")]
        [SerializeField] Transform art;

        RangedEnemyData data;
        PlayerHealth targetHealth;
        PlayerMovement targetMovement;
        Transform cachedTarget;
        float windupRemaining = -1f; // < 0 이면 떨림 중 아님
        float cooldownRemaining;
        ArtShake shake;

        /// <summary>(발사한 화살)</summary>
        public event Action<Arrow> Fired;

        public bool IsWindingUp => windupRemaining >= 0f;
        public RangedEnemyData Data => data;

        protected override void Awake()
        {
            base.Awake();
            data = Owner.Data as RangedEnemyData;
            shake = new ArtShake(art);
        }

        public override void ResetState()
        {
            windupRemaining = -1f;
            cooldownRemaining = 0f;
            shake.Stop();
        }

        // 넉백되면 그 발은 취소하되 발사 간격은 그대로 둔다
        public override void OnKnockback()
        {
            windupRemaining = -1f;
            shake.Stop();
        }

        public override void Tick(Transform target, float dt)
        {
            if (data == null)
                return;
            CacheTarget(target);
            cooldownRemaining -= dt;

            var toTarget = (Vector2)target.position - Body.position;
            if (toTarget.sqrMagnitude > data.attackRange * data.attackRange)
            {
                // 사거리 밖: 따라가고, 떨림 중이었으면 그 발은 취소
                windupRemaining = -1f;
                shake.Stop();
                Body.linearVelocity = toTarget.normalized * Owner.MoveSpeed;
                return;
            }

            Body.linearVelocity = Vector2.zero; // 사거리 안: 멈춰서 쏜다

            if (!IsWindingUp)
            {
                // 사거리를 들락날락하며 연사하지 못하게
                if (cooldownRemaining > 0f)
                    return;
                windupRemaining = data.windupSeconds;
                shake.Restart();
            }

            windupRemaining -= dt;
            shake.Tick(data.shakeAmplitude, data.shakeFrequency, dt);
            if (windupRemaining > 0f)
                return;

            Fire(toTarget);
            windupRemaining = -1f;
            shake.Stop();
            cooldownRemaining = data.fireInterval - data.windupSeconds; // 대기 + 다음 떨림 = 발사 간격
        }

        void Fire(Vector2 toTarget)
        {
            if (data.arrowPrefab == null)
                return;
            // 속도는 플레이어 최고 속도의 배수라 움직이면 피할 수 있다
            float playerSpeed = targetMovement != null ? targetMovement.MoveSpeed : 5f;
            var pool = Arrow.PoolFor(data.arrowPrefab);
            var arrow = pool.Get(Body.position);
            arrow.Launch(toTarget, playerSpeed * data.arrowSpeedMultiplier, data.arrowDamage, data.ArrowTravelDistance, targetHealth, pool.Release);
            Fired?.Invoke(arrow);
        }

        void CacheTarget(Transform target)
        {
            if (cachedTarget == target)
                return;
            cachedTarget = target;
            targetHealth = target.GetComponent<PlayerHealth>();
            targetMovement = target.GetComponent<PlayerMovement>();
        }
    }
}
