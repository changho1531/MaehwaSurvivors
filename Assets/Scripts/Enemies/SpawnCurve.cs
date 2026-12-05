using UnityEngine;

namespace Game.Enemies
{
    /// <summary>경과 시간 → 스폰 간격. 밸런스를 코드가 아니라 에셋에서 조정한다.</summary>
    [CreateAssetMenu(menuName = "Game/Spawn Curve", fileName = "SpawnCurve")]
    public class SpawnCurve : ScriptableObject
    {
        [Tooltip("가로: 경과 시간(초), 세로: 스폰 간격(초). 마지막 키 이후는 마지막 값 유지")]
        public AnimationCurve intervalBySeconds = new(new Keyframe(0f, 1f), new Keyframe(120f, 0.57f), new Keyframe(300f, 0.25f));

        const float AbsoluteMin = 0.02f; // 곡선이 0 이하가 되면 한 프레임에 무한 스폰되는 사고 방지

        public float GetInterval(float seconds) => Mathf.Max(AbsoluteMin, intervalBySeconds.Evaluate(seconds));

        /// <summary>곡선의 하한(가장 빠른 간격). 디버그 "스폰 속도 최대"가 쓴다.</summary>
        public float Fastest
        {
            get
            {
                float min = float.PositiveInfinity;
                foreach (var key in intervalBySeconds.keys)
                    min = Mathf.Min(min, key.value);
                return Mathf.Max(AbsoluteMin, float.IsPositiveInfinity(min) ? 1f : min);
            }
        }
    }
}
