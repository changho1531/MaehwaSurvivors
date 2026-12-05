using Game.Core;
using Game.Progression;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>결과 화면 종류별 제목 · 색 · 배경 데이터.</summary>
    [System.Serializable]
    public class ResultStyle
    {
        public string title = "게임 오버";
        public Color titleColor = Color.white;
        public Color backgroundColor = new(0f, 0f, 0f, 0.75f);
    }

    /// <summary>
    /// 게임오버 · 클리어 결과 화면. 멈춘 게임 화면 위로 페이드인하고 생존 시간 · 처치 수를 보여 준다.
    /// 같은 화면을 쓰고 제목 · 색 · 배경만 ResultStyle로 바꾼다. 게임 시간이 멈춰 있어 페이드는 실시간, 버튼 연타는 첫 입력만.
    /// </summary>
    public class ResultScreen : MonoBehaviour
    {
        [SerializeField] RunStats stats;
        [SerializeField] GameObject panel;
        [SerializeField] CanvasGroup group;
        [SerializeField] Text timeText;
        [SerializeField] Text killsText;
        [SerializeField] Button retryButton;
        [SerializeField] Button titleButton;
        [Tooltip("일시정지 화면과 같은 페이드 설정 (7-C 규칙 1)")]
        [SerializeField] UiSettings settings;
        [Header("제목 · 색 · 배경 (11절 MU-C-001 / 002 통합)")]
        [SerializeField] Text headerText;
        [SerializeField] Image background;
        [SerializeField] ResultStyle gameOverStyle = new();
        [SerializeField] ResultStyle gameClearStyle = new() { title = "게임 클리어", titleColor = new Color(0.788f, 0.635f, 0.294f), backgroundColor = new Color(0.12f, 0.06f, 0.04f, 0.8f) };
        [SerializeField] ResultStyle earlyClearStyle = new() { title = "조기 소환 클리어", titleColor = new Color(0.788f, 0.482f, 0.580f), backgroundColor = new Color(0.12f, 0.06f, 0.04f, 0.8f) };

        float fadeElapsed;
        bool choiceMade;

        public GameObject Panel => panel;
        public CanvasGroup Group => group;
        public Text TimeText => timeText;
        public Text KillsText => killsText;
        public Text HeaderText => headerText;
        public Button RetryButton => retryButton;
        public Button TitleButton => titleButton;
        public float FadeSeconds => settings.fadeSeconds;

        void Awake()
        {
            retryButton.onClick.AddListener(() => Choose(GameState.Play));
            titleButton.onClick.AddListener(() => Choose(GameState.Title));
            panel.SetActive(false);
        }

        void OnEnable()
        {
            if (GameManager.Current != null)
                GameManager.Current.StateMachine.StateChanged += OnStateChanged;
        }

        void OnDisable()
        {
            if (GameManager.Current != null)
                GameManager.Current.StateMachine.StateChanged -= OnStateChanged;
        }

        void OnStateChanged(GameState previous, GameState next)
        {
            if (next == GameState.GameOver)
                Show(cleared: false);
            else if (next == GameState.GameClear)
                Show(cleared: true);
        }

        void Show(bool cleared)
        {
            bool early = cleared && stats.BossSummonedEarly;
            string elapsed = RunStats.Format(stats.Elapsed);
            ResultStyle style;
            string timeLine;
            if (!cleared)
            {
                style = gameOverStyle;
                timeLine = $"생존 시간  {elapsed}";
            }
            else if (early)
            {
                style = earlyClearStyle;
                timeLine = $"클리어 시간  {elapsed}   (보스 소환 {RunStats.Format(stats.BossSummonedAt)})";
            }
            else
            {
                style = gameClearStyle;
                timeLine = $"클리어 시간  {elapsed}";
            }

            if (headerText != null)
            {
                headerText.text = style.title;
                headerText.color = style.titleColor;
            }
            if (background != null)
                background.color = style.backgroundColor;

            timeText.text = timeLine;
            killsText.text = $"처치 수  {stats.Kills}";
            fadeElapsed = 0f;
            group.alpha = 0f;
            choiceMade = false;
            panel.SetActive(true);
            if (headerText != null)
                UiTween.PopIn(headerText.transform, 1.6f, 0.45f, settings.fadeSeconds * 0.5f);
        }

        void Update()
        {
            if (!panel.activeSelf || group.alpha >= 1f)
                return;
            fadeElapsed += Time.unscaledDeltaTime;
            group.alpha = Mathf.Clamp01(fadeElapsed / settings.fadeSeconds);
        }

        void Choose(GameState next)
        {
            if (choiceMade)
                return;
            choiceMade = true;
            retryButton.interactable = false;
            titleButton.interactable = false;
            // 씬을 다시 불러와 적·구슬·투사체를 풀째로 정리한다
            GameManager.TryChangeState(next);
        }
    }
}
