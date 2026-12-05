using UnityEngine;

namespace Game.CameraSystem
{
    // CameraFx의 Offset(흔들림·초점)만 더하고, 따라가기 규칙은 바꾸지 않는다
    public class CameraFollow : MonoBehaviour
    {
        [SerializeField] Transform target;
        [Tooltip("(선택) 카메라 연출. 비우면 같은 오브젝트에서 찾는다")]
        [SerializeField] CameraFx fx;

        void Awake()
        {
            if (fx == null)
                fx = GetComponent<CameraFx>();
        }

        void LateUpdate()
        {
            if (target == null)
                return;

            var p = target.position;
            var offset = fx != null ? fx.Offset : Vector3.zero;
            transform.position = new Vector3(p.x + offset.x, p.y + offset.y, transform.position.z);
        }
    }
}
