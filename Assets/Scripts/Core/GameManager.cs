using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Core
{
    /// <summary>
    /// [패턴: 단일 진입점(싱글톤) + Observer] 씬을 넘어 유지되는 게임 흐름 관리자. FSM을 소유하고, 상태 전이에 맞춰 씬을 이동한다.
    /// 상태가 바뀌면 FSM의 StateChanged 이벤트를 구독한 시스템들(UI · 사운드 · 대사)이 각자 반응한다 — 매니저는 그들을 모른다.
    /// 만드는 곳은 씬 진입점(GameBootstrap) 하나뿐이고, 다른 코드는 Current로 읽기만 한다 — 어느 씬에서 플레이를 시작해도 진입점이 만든다.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        static GameManager instance;

        /// <summary>이미 있는 GameManager. 없으면 null (새로 만들지 않는다). 모든 시스템은 이것만 쓴다.</summary>
        public static GameManager Current => instance;

        /// <summary>없으면 만든다. 씬 진입점(GameBootstrap)에서만 부른다.</summary>
        public static GameManager EnsureCreated()
        {
            if (instance == null)
            {
                var go = new GameObject(nameof(GameManager));
                instance = go.AddComponent<GameManager>();
            }
            return instance;
        }

        public GameStateMachine StateMachine { get; private set; }

        public GameState CurrentState => StateMachine.Current;

        /// <summary>
        /// 실행 중 상태 전이 요청. 매니저를 새로 만들지 않는다:
        /// 씬 전환 중(이전 매니저 파괴 직후) 불리면 엉뚱한 초기 상태의 매니저가 생기기 때문. 매니저가 없으면 false.
        /// </summary>
        public static bool TryChangeState(GameState next) => instance != null && instance.StateMachine.TryChangeState(next);

        /// <summary>현재 상태가 state인지. 매니저가 없으면 false (새로 만들지 않음).</summary>
        public static bool IsIn(GameState state) => instance != null && instance.CurrentState == state;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            instance = null;
        }

        void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);

            // 에디터에서 InGame 씬을 바로 실행한 경우에도 상태가 맞도록 현재 씬으로 초기 상태를 정한다.
            var initial = SceneManager.GetActiveScene().name == SceneNames.InGame ? GameState.Play : GameState.Title;
            StateMachine = new GameStateMachine(initial);
            StateMachine.StateChanged += OnStateChanged;
            Time.timeScale = TimeScalePolicy.For(initial);
        }

        void OnDestroy()
        {
            if (instance == this)
                instance = null;
        }

        /// <summary>타이틀의 [게임 시작] → 새 런 시작.</summary>
        public bool StartGame()
        {
            return StateMachine.TryChangeState(GameState.Play);
        }

        void OnStateChanged(GameState previous, GameState next)
        {
            // Pause·LevelUp 등에서 게임 시간을 멈춘다. 각 시스템은 상태를 몰라도 deltaTime만으로 정지된다.
            Time.timeScale = TimeScalePolicy.For(next);

            // 새 판 시작(타이틀 · 결과 화면 → Play)만 씬을 새로 읽는다. Pause/LevelUp → Play는 같은 씬에서 이어서
            bool startsNewRun = previous is GameState.Title or GameState.GameOver or GameState.GameClear;
            if (next == GameState.Play && startsNewRun)
                SceneManager.LoadScene(SceneNames.InGame);
            else if (next == GameState.Title)
                SceneManager.LoadScene(SceneNames.Title);
        }
    }
}
