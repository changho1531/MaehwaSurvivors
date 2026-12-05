using System;
using UnityEngine;

namespace Game.Visuals
{
    /// <summary>
    /// 원형으로 한 번 터지는 이펙트 (낙매진각 내려찍기 등).
    /// 그림 속 원이 판정 반경과 같게 스케일해 "보이는 원 = 밀려나는 테두리"로 보여 준다
    /// </summary>
    public class BurstEffect : MonoBehaviour
    {
        [SerializeField] FrameAnimation art;
        [Tooltip("아트 스케일 1일 때 그림 속 원의 반경(월드 단위)")]
        [SerializeField, Min(0.01f)] float artRadiusAtScale1 = 1.71f;
        [SerializeField, Min(0.05f)] float seconds = 0.6f;

        float remaining;
        Action<BurstEffect> release;

        public FrameAnimation Art => art;

        /// <summary>그림 크기 그대로 1회 재생 (저주 시전 · 소환 연기). 풀에서 꺼냈으면 끝날 때 releaseToPool로 돌려보낸다.</summary>
        public void Play(Vector2 position, Action<BurstEffect> releaseToPool = null) => Play(position, artRadiusAtScale1, releaseToPool);

        // overrideSeconds > 0이면 프리팹 길이 대신 이 시간 동안 재생
        public void Play(Vector2 position, float radius, Action<BurstEffect> releaseToPool = null, float overrideSeconds = 0f)
        {
            release = releaseToPool;
            transform.position = position;
            float duration = overrideSeconds > 0f ? overrideSeconds : seconds;
            remaining = duration;
            if (art != null)
            {
                art.transform.localScale = Vector3.one * (radius / artRadiusAtScale1);
                art.SetDuration(duration);
            }
            gameObject.SetActive(false); // 쿨타임이 짧아도 첫 프레임부터 다시 재생되게
            gameObject.SetActive(true);
        }

        void Update()
        {
            remaining -= Time.deltaTime;
            if (remaining > 0f)
                return;
            if (release != null)
                release(this);
            else
                gameObject.SetActive(false);
        }
    }
}
