using System;
using DG.Tweening;
using UnityEngine;

namespace Game.Progression
{
    // Update가 없다: 수천 개가 쌓여도 비용이 없도록 탐지·이동은 PlayerMagnet이 반경 안 구슬만 처리한다
    [RequireComponent(typeof(SpriteRenderer), typeof(Collider2D))]
    public class XpOrb : MonoBehaviour
    {
        SpriteRenderer spriteRenderer;
        Vector3 baseScale;
        Action<XpOrb> releaseToPool;

        public int Value { get; private set; }

        // 같은 구슬을 두 번 등록하지 않기 위한 표시
        public bool IsPulled { get; private set; }

        void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            baseScale = transform.localScale;
        }

        void OnDisable()
        {
            transform.DOKill();
            transform.localScale = baseScale; // 풀에서 다시 꺼낼 때 연출 중간 크기가 남지 않게
            IsPulled = false;
            releaseToPool = null;
        }

        public void Init(int value, Color color, Action<XpOrb> release)
        {
            Value = value;
            spriteRenderer.color = color;
            releaseToPool = release;
            IsPulled = false;
        }

        public void BeginPull()
        {
            transform.DOComplete();
            IsPulled = true;
        }

        public void PlaySpawnPop(float seconds)
        {
            if (seconds <= 0f)
                return;
            transform.DOKill();
            transform.localScale = Vector3.zero;
            transform.DOScale(baseScale, seconds).SetEase(Ease.OutBack);
        }

        public void Collect()
        {
            var release = releaseToPool;
            if (release != null)
                release(this);
            else
                gameObject.SetActive(false);
        }
    }
}
