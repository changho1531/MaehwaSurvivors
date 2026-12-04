using UnityEngine;

namespace Game.UI
{
    public enum UiFontKind { Body, Brush }

    /// <summary>
    /// 게임 공용 글꼴 설정 — 읽기용(Body) · 붓글씨(Brush) 두 개를 이 에셋 한 곳에서 관리한다.
    /// 씬 글자는 UiFontRole이, 코드로 만드는 글자(말풍선 · 보스 이름 · 무기 슬롯 · 회복 숫자)는 Body/Brush를 직접 읽는다.
    /// 왜: 내장 LegacyRuntime.ttf는 WebGL에서 OS 글꼴 대체가 없어 한글이 빠진다 → 한글 글리프가 있는 글꼴로 교체.
    /// 에셋은 Resources/UiFont.asset 하나 (글꼴 파일 자체는 Art/Fonts에 두고 참조만 한다).
    /// </summary>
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
