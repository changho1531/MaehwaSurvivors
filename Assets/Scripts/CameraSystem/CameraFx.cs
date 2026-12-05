using DG.Tweening;
using UnityEngine;

namespace Game.CameraSystem
{
    // 카메라 연출 (DOTween). Offset과 화면 크기만 바꾸고 위치는 CameraFollow가 정해, 따라가기와 연출이 섞이지 않는다.
    [RequireComponent(typeof(Camera))]
    public class CameraFx : MonoBehaviour
    {
        Camera cam;
        float baseSize;
        Vector3 shake;
        Vector3 focus;

        public Vector3 Offset => shake + focus;
        public bool IsShaking => DOTween.IsTweening(ShakeId);
        public float BaseSize => baseSize;

        object ShakeId => this;
        string FocusId => nameof(focus) + GetInstanceID();

        void Awake()
        {
            cam = GetComponent<Camera>();
            baseSize = cam.orthographicSize;
        }

        void OnDestroy() => DOTween.Kill(ShakeId);

        public void Shake(float strength, float seconds, bool unscaled = false)
        {
            DOTween.Kill(ShakeId);
            DOTween.Shake(() => shake, v => shake = v, seconds, strength, 18, 90f, true, true)
                .SetId(ShakeId).SetUpdate(unscaled).SetLink(gameObject)
                .OnKill(() => shake = Vector3.zero);
        }

        // 되돌리지 않는다 — 끝나는 장면(보스 처치)용
        public void FocusAndZoom(Vector2 offset, float sizeFactor, float seconds, bool unscaled = true)
        {
            DOTween.Kill(FocusId);
            DOTween.To(() => focus, v => focus = v, (Vector3)offset, seconds).SetEase(Ease.OutCubic)
                .SetId(FocusId).SetUpdate(unscaled).SetLink(gameObject);
            cam.DOKill();
            cam.DOOrthoSize(baseSize * sizeFactor, seconds).SetEase(Ease.OutCubic).SetUpdate(unscaled).SetLink(gameObject);
        }

        public void ZoomPulse(float sizeFactor, float inSeconds, float outSeconds, bool unscaled = false)
        {
            cam.DOKill();
            cam.orthographicSize = baseSize;
            DOTween.Sequence()
                .Append(cam.DOOrthoSize(baseSize * sizeFactor, inSeconds).SetEase(Ease.OutQuad))
                .Append(cam.DOOrthoSize(baseSize, outSeconds).SetEase(Ease.InOutQuad))
                .SetTarget(cam).SetUpdate(unscaled).SetLink(gameObject);
        }
    }
}
