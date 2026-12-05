using UnityEngine;

namespace Game.Enemies
{
    // [Strategy] 적의 이동·공격만 갈아 끼우는 컴포넌트. 새 적 유형 = 행동 클래스 1개 + 데이터, Enemy 수정 없음 (OCP).
    [RequireComponent(typeof(Enemy))]
    public abstract class EnemyBehaviour : MonoBehaviour
    {
        protected Enemy Owner { get; private set; }
        protected Rigidbody2D Body { get; private set; }

        protected virtual void Awake()
        {
            Owner = GetComponent<Enemy>();
            Body = GetComponent<Rigidbody2D>();
        }

        // 풀에서 꺼낼 때마다 이전 생애의 상태를 지운다
        public virtual void ResetState() { }

        public virtual void OnKnockback() { }

        // FixedUpdate에서 불려 게임 시간이 멈추면 같이 멈춘다
        public abstract void Tick(Transform target, float dt);
    }
}
