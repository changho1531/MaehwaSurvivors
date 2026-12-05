using UnityEngine;

namespace Game.UI
{
    // 일시정지·결과 화면이 같은 페이드 값을 쓰도록 공유하는 설정
    [CreateAssetMenu(menuName = "Game/UI Settings", fileName = "UiSettings")]
    public class UiSettings : ScriptableObject
    {
        [Tooltip("결과·일시정지 화면 페이드인 시간(실시간 초)")]
        [Min(0.01f)] public float fadeSeconds = 0.5f;
    }
}
