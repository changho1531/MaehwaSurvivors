using Game.Visuals;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>정지 그림 1장뿐인 적을 걷는 것처럼: 이동 방향 좌우 반전 + 위아래 통통. 걷기 프레임이 있으면 그것을 재생한다.</summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class EnemyArtMotion : MonoBehaviour
    {
        [SerializeField] SpriteRenderer art;
        [Tooltip("원본 그림이 오른쪽을 보고 있으면 체크. 왼쪽으로 갈 때 반전한다")]
        [SerializeField] bool artFacesRight = true;
        [Tooltip("튀는 높이 (칸) ※")]
        [SerializeField, Min(0f)] float bobHeight = 0.06f;
        [Tooltip("초당 튀는 횟수 ※")]
        [SerializeField, Min(0f)] float bobsPerSecond = 4f;
        [Tooltip("이 속도보다 느리면 멈춘 것으로 본다 (반전·튀기 안 함)")]
        [SerializeField, Min(0f)] float moveThreshold = 0.1f;
        [Tooltip("(선택) 걷기 프레임. 있으면 움직이는 동안만 재생하고, 멈추면 정지 그림으로 돌아간다")]
        [SerializeField] FrameAnimation walk;

        Rigidbody2D body;
        float walkTime;
        Sprite idle;

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            if (art != null)
                idle = art.sprite;
        }

        void OnDisable()
        {
            walkTime = 0f;
            SetBob(0f);
        }

        void Update()
        {
            if (art == null)
                return;
            var v = body.linearVelocity;
            bool moving = v.sqrMagnitude > moveThreshold * moveThreshold;
            walkTime = moving ? walkTime + Time.deltaTime : 0f;
            SetWalking(moving);
            SetBob(BobOffset(walkTime, bobHeight, bobsPerSecond));
            // 세로로만 움직일 때는 직전 방향 유지 (깜빡임 방지)
            if (Mathf.Abs(v.x) > moveThreshold)
                art.flipX = ShouldFlip(v.x, artFacesRight);
        }

        /// <summary>
        /// |sin| 곡선: 바닥(0)에서 튀어 올랐다 내려오기를 반복.
        /// |sin|: 걷기 시작 순간이 0이라 튀지 않는다
        /// </summary>
        public static float BobOffset(float walkTime, float height, float bobsPerSecond) =>
            // |sin(π × 초당 횟수 × t)|: sin 반주기마다 0 → 1 → 0을 반복해 "바닥에서 튀어 오르기"가 된다
            Mathf.Abs(Mathf.Sin(walkTime * bobsPerSecond * Mathf.PI)) * height;

        public static bool ShouldFlip(float velocityX, bool artFacesRight) => artFacesRight ? velocityX < 0f : velocityX > 0f;

        void SetWalking(bool moving)
        {
            if (walk == null || walk.enabled == moving)
                return;
            walk.enabled = moving;
            if (!moving)
                art.sprite = idle;
        }

        void SetBob(float y)
        {
            if (art == null)
                return;
            var p = art.transform.localPosition;
            art.transform.localPosition = new Vector3(p.x, y, p.z);
        }
    }
}
