using DG.Tweening;
using UnityEngine;

namespace Game.UI
{
    /// <summary>UI 연출 공통. 다시 걸면 이전 트윈을 Complete해 크기가 누적되지 않고, SetLink로 씬 재시작 때 남은 트윈이 없다.</summary>
    public static class UiTween
    {
        /// <summary>from 배율에서 1로 커지며 나타남 (살짝 지나쳤다 돌아오는 OutBack).</summary>
        public static Tween PopIn(Transform target, float from = 0.6f, float seconds = 0.25f, float delay = 0f, bool unscaled = true)
        {
            target.DOComplete();
            target.localScale = Vector3.one * from;
            return target.DOScale(1f, seconds).SetEase(Ease.OutBack).SetDelay(delay)
                .SetUpdate(unscaled).SetLink(target.gameObject, LinkBehaviour.KillOnDestroy);
        }

        /// <summary>제자리에서 한 번 통통 (크기 펀치).</summary>
        public static Tween Punch(Transform target, float amount = 0.2f, float seconds = 0.3f, bool unscaled = true)
        {
            target.DOComplete();
            target.localScale = Vector3.one;
            return target.DOPunchScale(Vector3.one * amount, seconds, 6, 0.6f)
                .SetUpdate(unscaled).SetLink(target.gameObject, LinkBehaviour.KillOnDestroy);
        }

        /// <summary>가로 게이지의 오른쪽 끝(anchorMax.x)을 ratio로 옮긴다.</summary>
        public static Tween BarTo(RectTransform bar, float ratio, float seconds, float delay = 0f)
        {
            bar.DOKill();
            if (seconds <= 0f)
            {
                SetRight(bar, ratio);
                return null;
            }
            return DOTween.To(() => bar.anchorMax.x, x => SetRight(bar, x), ratio, seconds)
                .SetEase(Ease.OutCubic).SetDelay(delay).SetTarget(bar)
                .SetUpdate(true).SetLink(bar.gameObject, LinkBehaviour.KillOnDestroy);
        }

        static void SetRight(RectTransform bar, float x)
        {
            bar.anchorMin = Vector2.zero;
            bar.anchorMax = new Vector2(x, 1f);
            bar.offsetMin = Vector2.zero;
            bar.offsetMax = Vector2.zero;
        }
    }
}
