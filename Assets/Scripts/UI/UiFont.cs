using UnityEngine;

namespace Game.UI
{
    /// <summary>공용 글꼴 종류 (읽기용 · 붓글씨).</summary>
    public enum UiFontKind { Body, Brush }

    /// <summary>게임 공용 글꼴 설정 (읽기용 · 붓글씨). 내장 글꼴은 WebGL에서 한글이 빠지므로 한글 글리프가 있는 글꼴을 이 에셋 한곳에서 지정한다.</summary>
    [CreateAssetMenu(menuName = "Game/UI Font", fileName = "UiFont")]
    public class UiFont : ScriptableObject
    {
        [Tooltip("읽기용: 버튼 · 카드 · HUD · 말풍선 · 확인창")]
        [SerializeField] Font body;
        [Tooltip("붓글씨: 타이틀 제목 · 웨이브 배너 · 보스 이름 · 결과 제목 · 레벨 업")]
        [SerializeField] Font brush;

        static UiFont loaded;

        public static Font Body => Get(UiFontKind.Body);
        public static Font Brush => Get(UiFontKind.Brush);

        public static Font Get(UiFontKind kind)
        {
            if (loaded == null)
                loaded = Resources.Load<UiFont>(nameof(UiFont));
            var font = loaded == null ? null : kind == UiFontKind.Brush && loaded.brush != null ? loaded.brush : loaded.body;
            if (font != null)
                return font;
            Debug.LogWarning("Resources/UiFont 에셋이 없어 내장 글꼴을 씁니다 (WebGL에서 한글이 안 보임)");
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }
    }
}
