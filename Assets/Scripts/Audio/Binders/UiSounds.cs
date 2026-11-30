using Game.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Audio
{
    /// <summary>
    /// UI: 버튼 클릭 · 일시정지 열기 / 닫기. 클릭 소리를 낼 버튼은 목록으로 지정한다
    /// (카드 · 재개 · 보스 소환 버튼은 각자 고유 소리가 따로 있어 목록에서 뺀다). 일시정지는 버튼이든 ESC든 FSM 전이 하나로 듣는다.
    /// </summary>
    public class UiSounds : SoundBinder
    {
        [Tooltip("누르면 UI_Click을 낼 버튼들")]
        [SerializeField] Button[] clickButtons;

        void Awake()
        {
            foreach (var button in clickButtons)
                if (button != null)
                    button.onClick.AddListener(OnClick);
        }

        void OnEnable()
        {
            if (Fsm != null)
                Fsm.StateChanged += OnStateChanged;
        }

        void OnDisable()
        {
            if (Fsm != null)
                Fsm.StateChanged -= OnStateChanged;
        }

        static void OnClick() => Play(SoundId.UI_Click);

        static void OnStateChanged(GameState previous, GameState next)
        {
            if (next == GameState.Pause)
                Play(SoundId.UI_Pause);
            else if (previous == GameState.Pause && next is GameState.Play or GameState.LevelUp)
                Play(SoundId.UI_Resume); // Pause → Title(확인창 [예])은 클릭 소리만
        }
    }
}
