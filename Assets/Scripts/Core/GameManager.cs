using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Core
{
    // [싱글톤 + Observer] 씬을 넘어 유지되는 게임 흐름 관리자. FSM 상태 전이에 맞춰 씬을 옮기고, UI·사운드·대사는 StateChanged를 구독해 각자 반응한다.
    public class GameManager : MonoBehaviour
    {
        static GameManager instance;

        public static GameManager Current => instance;

        // GameBootstrap에서만 부른다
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

        // 새로 만들지 않는다: 씬 전환 중 불리면 엉뚱한 초기 상태의 매니저가 생기기 때문
        public static bool TryChangeState(GameState next) => instance != null && instance.StateMachine.TryChangeState(next);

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

            // 에디터에서 InGame 씬을 바로 실행해도 상태가 맞게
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

        public bool StartGame()
        {
            return StateMachine.TryChangeState(GameState.Play);
        }

        void OnStateChanged(GameState previous, GameState next)
        {
            // 각 시스템은 상태를 몰라도 deltaTime만으로 멈춘다
            Time.timeScale = TimeScalePolicy.For(next);

            // 새 판 시작만 씬을 다시 읽는다. Pause/LevelUp → Play는 같은 씬에서 이어서
            bool startsNewRun = previous is GameState.Title or GameState.GameOver or GameState.GameClear;
            if (next == GameState.Play && startsNewRun)
                SceneManager.LoadScene(SceneNames.InGame);
            else if (next == GameState.Title)
                SceneManager.LoadScene(SceneNames.Title);
        }
    }
}
