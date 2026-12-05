using System;
using DG.Tweening;
using UnityEngine;

namespace Game.Progression
{
    /// <summary>
    /// 경험치 구슬 1개.
    /// Update가 없다: 수천 개가 쌓여도 비용이 없도록 탐지·이동은 PlayerMagnet이 반경 안 구슬만 처리한다
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer), typeof(Collider2D))]
    public class XpOrb : MonoBehaviour
    {
        SpriteRenderer spriteRenderer;
        Vector3 baseScale;
        Action<XpOrb> releaseToPool;

        public int Value { get; private set; }

        /// <summary>PlayerMagnet이 끌어당기는 중인지.</summary>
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

        /// <summary>적이 떨굴 때: 0에서 제 크기로 튀어나온다 (게임 시간 — 일시정지 중 멈춤).</summary>
        public void PlaySpawnPop(float seconds)
        {
            if (seconds <= 0f)
                return;
            transform.DOKill();
            transform.localScale = Vector3.zero;
            transform.DOScale(baseScale, seconds).SetEase(Ease.OutBack);
        }

        /// <summary>습득 또는 일괄 제거 시 풀로 돌아간다.</summary>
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
