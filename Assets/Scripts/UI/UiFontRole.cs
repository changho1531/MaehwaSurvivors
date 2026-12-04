using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// 씬 · 프리팹의 Text가 어떤 공용 글꼴(읽기용/붓글씨)을 쓰는지 표시한다.
    /// 왜: Text마다 글꼴 파일을 직접 물리면 글꼴을 바꿀 때 전부 다시 연결해야 한다 → 역할만 적고 실제 글꼴은 UiFont 한 곳에서 받는다.
    /// </summary>
    [RequireComponent(typeof(Text))]
    public class UiFontRole : MonoBehaviour
    {
        [SerializeField] UiFontKind kind;

        void Awake() => GetComponent<Text>().font = UiFont.Get(kind);

#if UNITY_EDITOR
        // 에디터 화면도 실제 글꼴로 보이게 (씬에 저장되는 값도 같이 맞춰짐)
        void OnValidate()
        {
            var text = GetComponent<Text>();
            var font = UiFont.Get(kind);
            if (text != null && text.font != font)
                text.font = font;
        }
#endif
    }
}
