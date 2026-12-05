using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// [패턴: Strategy] 적의 "어떻게 움직이고 공격하나"만 갈아 끼우는 컴포넌트. HP · 피격 · 사망은 공통 Enemy가 맡는다.
    /// 새 적 유형 = 행동 클래스 1개 + 데이터, Enemy 수정 없음 (OCP).
    /// </summary>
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

        /// <summary>풀에서 꺼낼 때마다 이전 생애의 상태를 지운다</summary>
        public virtual void ResetState() { }

        /// <summary>넉백이 시작될 때 Enemy가 호출한다. 행동별로 진행 중이던 동작을 정리한다.</summary>
        public virtual void OnKnockback() { }

        /// <summary>
        /// 물리 스텝마다 Enemy가 호출한다.
        /// FixedUpdate에서 불려 게임 시간이 멈추면 같이 멈춘다
        /// </summary>
        public abstract void Tick(Transform target, float dt);
    }
}
