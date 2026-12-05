using System;
using Game.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game.UI
{
    public class TitleMenu : MonoBehaviour
    {
        const string QuitMessage = "게임을 종료하시겠습니까?";

        [SerializeField] Button startButton;
        [SerializeField] Button exitButton;
        [SerializeField] ConfirmDialog confirm;

        // 테스트가 에디터를 끄지 않고 종료 요청만 확인하도록 교체 가능하게 둔다
        public static Action QuitHandler { get; set; } = QuitApplication;

        public Button StartButton => startButton;
        public Button ExitButton => exitButton;
        public ConfirmDialog Confirm => confirm;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            QuitHandler = QuitApplication;
        }

        void Awake()
        {
            startButton.onClick.AddListener(OnStartClicked);
            exitButton.onClick.AddListener(OnExitClicked);
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                OnEscape();
        }

        // 확인창이 떠 있으면 닫기 (일시정지 화면과 같은 규칙)
        public void OnEscape()
        {
            if (confirm.IsOpen)
                confirm.Cancel();
        }

        void OnStartClicked()
        {
            if (confirm.IsOpen)
                return; // 확인창이 떠 있는 동안 뒤 버튼을 받지 않는다
            if (GameManager.Current != null)
                GameManager.Current.StartGame();
        }

        void OnExitClicked()
        {
            confirm.Show(QuitMessage, () => QuitHandler?.Invoke());
        }

        static void QuitApplication()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
