using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>Text가 어떤 공용 글꼴을 쓰는지 표시한다. Text마다 글꼴을 직접 물리면 바꿀 때 전부 다시 연결해야 하므로, 역할만 적고 글꼴은 UiFont에서 받는다.</summary>
    [RequireComponent(typeof(Text))]
    public class UiFontRole : MonoBehaviour
    {
        [SerializeField] UiFontKind kind;

        void Awake() => GetComponent<Text>().font = UiFont.Get(kind);

#if UNITY_EDITOR
        // 에디터 화면도 실제 글꼴로 보이게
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
