using Game.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// 일시정지 화면. ESC: 확인창 닫기 → 재개 → 일시정지 순.
    /// 재개는 FSM이 기억한 직전 상태로 가므로 어디서 멈췄는지 몰라도 된다. 화면 표시는 StateChanged 구독으로만 정해 버튼 · ESC가 같은 경로를 탄다.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        const string QuitToTitleMessage = "정말 나가시겠습니까?";

        [SerializeField] UiSettings settings;
        [SerializeField] GameObject panel;
        [SerializeField] CanvasGroup group;
        [SerializeField] Button resumeButton;
        [SerializeField] Button titleButton;
        [SerializeField] ConfirmDialog confirm;

        float fadeElapsed;

        public GameObject Panel => panel;
        public CanvasGroup Group => group;
        public Button ResumeButton => resumeButton;
        public Button TitleButton => titleButton;
        public ConfirmDialog Confirm => confirm;

        void Awake()
        {
            resumeButton.onClick.AddListener(Resume);
            titleButton.onClick.AddListener(AskQuitToTitle);
            panel.SetActive(false);
        }

        void OnEnable()
        {
            if (GameManager.Current == null)
                return;
            var fsm = GameManager.Current.StateMachine;
            fsm.StateChanged += OnStateChanged;
            panel.SetActive(fsm.Current == GameState.Pause);
        }

        void OnDisable()
        {
            if (GameManager.Current != null)
                GameManager.Current.StateMachine.StateChanged -= OnStateChanged;
        }

        void Update()
        {
            // timeScale 0 중에도 Update와 입력은 돌아간다
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                OnEscape();

            if (panel.activeSelf && group.alpha < 1f)
            {
                fadeElapsed += Time.unscaledDeltaTime;
                group.alpha = Mathf.Clamp01(fadeElapsed / settings.fadeSeconds);
            }
        }

        public void OnEscape()
        {
            if (confirm.IsOpen)
            {
                confirm.Cancel();
                return;
            }

            if (GameManager.IsIn(GameState.Pause))
                Resume(); // 페이드 도중이어도 즉시 재개
            else if (GameManager.IsIn(GameState.Play) || GameManager.IsIn(GameState.LevelUp))
                GameManager.TryChangeState(GameState.Pause);
        }

        public void Resume()
        {
            var manager = GameManager.Current;
            if (manager != null)
                manager.StateMachine.TryResume();
        }

        void AskQuitToTitle()
        {
            // 확인 시 현재 런을 버리고 타이틀로
            confirm.Show(QuitToTitleMessage, () => GameManager.TryChangeState(GameState.Title));
        }

        void OnStateChanged(GameState previous, GameState next)
        {
            if (next == GameState.Pause)
            {
                fadeElapsed = 0f;
                group.alpha = 0f;
                panel.SetActive(true);
            }
            else
            {
                panel.SetActive(false);
                if (confirm.IsOpen)
                    confirm.Cancel();
            }
        }
    }
}
