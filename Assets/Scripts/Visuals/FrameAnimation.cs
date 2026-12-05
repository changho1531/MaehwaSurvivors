using UnityEngine;

namespace Game.Visuals
{
    /// <summary>
    /// 스킬 이펙트 프레임 재생.
    /// 켜질 때마다 처음부터 재생해, 풀에서 다시 꺼낸 투사체도 별도 호출이 필요 없다.
    /// Animator 대신: 에셋 없이 프레임 배열만으로 되고 재생 길이를 무기 데이터에 맞출 수 있다.
    /// </summary>
    public class FrameAnimation : MonoBehaviour
    {
        [SerializeField] SpriteRenderer target;
        [Tooltip("재생 순서대로. 같은 스프라이트를 반복해 넣으면 왕복 루프가 된다")]
        [SerializeField] Sprite[] frames;
        [SerializeField, Min(0.1f)] float framesPerSecond = 12f;
        [SerializeField] bool loop = true;
        [Tooltip("반복할 때 처음으로 돌아가지 않고 이 프레임부터 반복 (앞부분 = 시작 연출 1회, 자하호신강)")]
        [SerializeField, Min(0)] int loopFromFrame;

        float time;

        public int CurrentFrame { get; private set; }
        public int FrameCount => frames == null ? 0 : frames.Length;

        /// <summary>한 번 재생에 걸리는 시간을 맞춘다 (화산십이검: 콤보 지속 시간 동안 1회).</summary>
        public void SetDuration(float seconds)
        {
            if (FrameCount > 0 && seconds > 0f)
                framesPerSecond = FrameCount / seconds;
        }

        void OnEnable()
        {
            time = 0f;
            Show(0);
        }

        void Update()
        {
            if (FrameCount == 0)
                return;
            time += Time.deltaTime;
            int index = (int)(time * framesPerSecond);
            Show(FrameIndex(index, FrameCount, loop, loopFromFrame));
        }

        /// <summary>
        /// 경과 프레임 수 → 보여 줄 프레임.
        /// 반복이면 첫 바퀴 뒤 loopFrom부터, 아니면 마지막 프레임에 멈춘다
        /// </summary>
        public static int FrameIndex(int elapsedFrames, int count, bool loop, int loopFrom = 0)
        {
            if (count <= 0)
                return 0;
            if (elapsedFrames < count)
                return elapsedFrames;
            if (!loop)
                return count - 1;
            loopFrom = Mathf.Clamp(loopFrom, 0, count - 1);
            // 첫 바퀴 뒤 지난 프레임 수를 반복 구간 길이(count − loopFrom)로 나눈 나머지 → 반복 구간 안의 위치
            // 예) 8프레임, loopFrom 3, 경과 10 → 3 + (10 − 8) % 5 = 5
            return loopFrom + (elapsedFrames - count) % (count - loopFrom);
        }

        void Show(int index)
        {
            if (FrameCount == 0 || target == null)
                return;
            CurrentFrame = index;
            target.sprite = frames[index];
        }
    }
}
