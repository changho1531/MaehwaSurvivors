using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Player
{
    // Kinematic 바디라 적에게 밀리지 않는다
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerMovement : MonoBehaviour
    {
        [Tooltip("※ 예시값")]
        [SerializeField] float moveSpeed = 5f;

        Rigidbody2D body;

        // 매화보 적용 전 속도. 화살·XP 끌림처럼 플레이어 기준 값은 이것을 써서 매화보로 함께 흔들리지 않게
        public float MoveSpeed => moveSpeed;

        // 매화보만 바꾼다
        public float SpeedMultiplier { get; set; } = 1f;

        // 저주만 바꾼다. 매화보 배율과 따로 곱해 서로 덮어쓰지 않는다
        public float SlowMultiplier { get; set; } = 1f;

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
