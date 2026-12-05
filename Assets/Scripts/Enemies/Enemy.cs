using System;
using Game.Core;
using Game.Player;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>모든 적의 공통 부분(HP·피격·사망·풀 반환·접촉 데미지). 이동·공격은 EnemyBehaviour에 맡긴다.</summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class Enemy : MonoBehaviour
    {
        /// <summary>
        /// 적이 처치될 때 발행.
        /// 처치 수·XP 드롭·사운드는 이 이벤트를 구독해 붙인다 — Enemy는 누가 듣는지 모른다
        /// </summary>
        public static event Action<Enemy> Killed;

        /// <summary>(실제로 깎인 양) — 보스 HP 바 · 보스전 측정용</summary>
        public event Action<float> Damaged;

        [SerializeField] EnemyData data;

        Rigidbody2D body;
        EnemyBehaviour behaviour;
        Transform target;
        Action<Enemy> releaseToPool;
        ContactFilter2D enemyFilter;

        public EnemyData Data => data;
        public float CurrentHp { get; private set; }
        public bool IsAlive => CurrentHp > 0f && gameObject.activeInHierarchy;
        public bool IsKnockedBack { get; private set; }

        /// <summary>
        /// 이 개체의 이동속도.
        /// 생성 시점에 웨이브가 정해, 같은 종류라도 나온 시기에 따라 다르다
        /// </summary>
        public float MoveSpeed { get; private set; }

        /// <summary>이 적을 꺼낸 스포너. 다른 적을 부르는 행동(저주술사 소환)이 쓴다. 테스트에서 직접 놓으면 없을 수 있다.</summary>
        public IEnemySource Source { get; private set; }

        public void SetSource(IEnemySource source) => Source = source;

        Vector2 knockbackTarget;
        float knockbackSpeed;

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            behaviour = GetComponent<EnemyBehaviour>();
            enemyFilter.SetLayerMask(LayerMask.GetMask(GameLayers.Enemy));
        }

        void OnEnable()
        {
            CurrentHp = data != null ? data.maxHp : 1f;
            IsKnockedBack = false; // 넉백 중 처치된 적이 밀리는 상태로 다시 나오지 않게
            EnemyRegistry.Register(this);
        }

        void OnDisable()
        {
            EnemyRegistry.Unregister(this);
            target = null;
            releaseToPool = null;
            if (body != null)
                body.linearVelocity = Vector2.zero;
        }

        /// <summary>스폰 직후 호출. release는 처치 시 풀로 되돌리는 콜백.</summary>
        public void Init(Transform chaseTarget, Action<Enemy> release) => Init(chaseTarget, release, data != null ? data.moveSpeed : 0f);

        /// <summary>moveSpeed: 이번 개체의 이동속도 (생성될 때 정해져 웨이브가 바뀌어도 유지).</summary>
        public void Init(Transform chaseTarget, Action<Enemy> release, float moveSpeed)
        {
            target = chaseTarget;
            releaseToPool = release;
            MoveSpeed = Mathf.Max(0f, moveSpeed);
            if (behaviour != null)
                behaviour.ResetState();
        }

        /// <summary>
        /// 목표 위치까지 주어진 속도로 밀려난다.
        /// 무기는 "누구를 어디로"만 요청하고 이동은 적이 처리해, 다른 스킬·보스 패턴도 같은 넉백을 쓴다
        /// </summary>
        public bool TryKnockback(Vector2 targetPosition, float speed)
        {
            if (!IsAlive || speed <= 0f || (data != null && data.knockbackImmune))
                return false;

            knockbackTarget = targetPosition;
            knockbackSpeed = speed;
            IsKnockedBack = true;
            if (behaviour != null)
                behaviour.OnKnockback();
            return true;
        }

        // 도착 스텝에 false를 돌려 경직 없이 같은 스텝부터 원래 행동을 재개한다
        bool StepKnockback()
        {
            var toTarget = knockbackTarget - body.position;
            float distance = toTarget.magnitude;
            if (distance > knockbackSpeed * Time.fixedDeltaTime)
            {
                body.linearVelocity = toTarget / distance * knockbackSpeed;
                return true;
            }
            body.position = knockbackTarget;
            body.linearVelocity = Vector2.zero;
            IsKnockedBack = false;
            return false;
        }

        void FixedUpdate()
        {
            if (IsKnockedBack && StepKnockback())
                return;

            if (target == null || data == null || behaviour == null)
            {
                body.linearVelocity = Vector2.zero;
                return;
            }
            behaviour.Tick(target, Time.fixedDeltaTime);
            body.linearVelocity += Separation();
        }

        static readonly Collider2D[] neighbours = new Collider2D[16];

        // 적끼리 물리 충돌 대신 약한 분리 힘만 준다: 몸으로 밀면 1~2마리만 닿지만, 겹치게 두면 포위 시 여러 마리가 동시에 닿는다
        Vector2 Separation()
        {
            if (data.separationStrength <= 0f || data.separationRadius <= 0f)
                return Vector2.zero;
            int count = Physics2D.OverlapCircle(body.position, data.separationRadius, enemyFilter, neighbours);
            var push = Vector2.zero;
            for (int i = 0; i < count; i++)
            {
                var away = body.position - (Vector2)neighbours[i].transform.position;
                float dist = away.magnitude;
                if (neighbours[i].attachedRigidbody == body || dist >= data.separationRadius)
                    continue;
                // 완전히 겹치면 방향이 없으므로 임의 방향
                var dir = dist > 0.0001f ? away / dist : UnityEngine.Random.insideUnitCircle.normalized;
                // 가까울수록 세게 민다: 거리 0 → 1, 반경 끝 → 0으로 줄어드는 선형 가중치
                push += dir * (1f - dist / data.separationRadius);
            }
            return push * data.separationStrength;
        }

        // 적마다 따로 호출되므로 포위되면 마리 수만큼 자연히 합산된다 (상한·무적 시간 없음)
        void OnCollisionStay2D(Collision2D collision)
        {
            if (data == null || data.contactDps <= 0f || !IsAlive || IsKnockedBack)
                return;
            if (collision.gameObject.TryGetComponent(out PlayerHealth player))
                player.TakeDamage(data.contactDps * Time.fixedDeltaTime);
        }

        public void TakeDamage(float amount)
        {
            if (!IsAlive || amount <= 0f)
                return;

            float dealt = Mathf.Min(amount, CurrentHp);
            CurrentHp -= amount;
            Damaged?.Invoke(dealt);
            if (CurrentHp <= 0f)
                Die();
        }

        void Die()
        {
            CurrentHp = 0f;
            var release = releaseToPool;
            Killed?.Invoke(this);

            if (release != null)
                release(this);
            else
                gameObject.SetActive(false);
        }
    }
}
