using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Player
{
    /// <summary>키보드 입력으로 플레이어를 이동시킨다. Kinematic 바디라 적에게 밀리지 않는다.</summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerMovement : MonoBehaviour
    {
        [Tooltip("※ 예시값")]
        [SerializeField] float moveSpeed = 5f;

        Rigidbody2D body;

        /// <summary>매화보 적용 전 속도. 화살·XP 끌림처럼 플레이어 기준 값은 이것을 써서 매화보로 함께 흔들리지 않게</summary>
        public float MoveSpeed => moveSpeed;

        /// <summary>이동속도 배율 (기본 1).</summary>
        public float SpeedMultiplier { get; set; } = 1f;

        /// <summary>
        /// 감속 배율 (기본 1).
        /// 저주만 바꾼다. 매화보 배율과 따로 곱해 서로 덮어쓰지 않는다
        /// </summary>
        public float SlowMultiplier { get; set; } = 1f;

        /// <summary>실제로 움직이는 속도 = 기본 속도 × 매화보 배율 × 감속 배율</summary>
        public float CurrentSpeed => moveSpeed * Mathf.Max(0f, SpeedMultiplier) * Mathf.Max(0f, SlowMultiplier);
        public Vector2 CurrentInput { get; private set; }

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
        }

        void Update()
        {
            CurrentInput = MoveInput.Read(Keyboard.current);
        }

        void FixedUpdate()
        {
            if (CurrentInput == Vector2.zero)
                return;

            body.MovePosition(body.position + CurrentInput * (CurrentSpeed * Time.fixedDeltaTime));
        }
    }
}
