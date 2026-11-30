using Game.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Audio
{
    /// <summary>
    /// 효과음 재생기 + BGM 재생기 (설계서 7-L절). 공개하는 것은 Play(소리 ID)와 BGM 손잡이뿐이다.
    /// 요청 → ① 지금 상태에서 낼 수 있는 분류인가(SoundPolicy) → ② 간격 · 동시 수(SoundGate) → ③ 음성 풀로 재생.
    /// 게임 규칙 코드는 이 클래스를 모른다: 연결부(SoundBinder)가 기존 이벤트를 듣고 Play를 부른다 → 사운드를 꺼도 게임은 같다.
    /// GameManager처럼 씬 진입점(GameBootstrap)에서만 만들고 씬을 넘어 유지한다 — 타이틀 [게임 시작] 버튼 소리가 씬 이동에 끊기지 않게.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        static AudioManager instance;

        /// <summary>이미 있는 AudioManager. 없으면 null (새로 만들지 않는다). 연결부는 이것만 쓴다.</summary>
        public static AudioManager Current => instance;

        /// <summary>없으면 만든다. 씬 진입점(GameBootstrap)에서만 부른다.</summary>
        public static AudioManager EnsureCreated(SoundLibrary library)
        {
            if (instance == null && library != null)
            {
                var go = new GameObject(nameof(AudioManager));
                instance = go.AddComponent<AudioManager>();
                instance.Setup(library);
            }
            return instance;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => instance = null;

        SoundLibrary library;
        SoundGate gate;
        ISoundOutput realOutput;
        ISoundOutput output;

        public SoundLibrary Library => library;
        public BgmPlayer Music { get; private set; }

        /// <summary>실제로 소리를 내는 쪽. 테스트가 가짜로 바꾼다. null을 넣으면 원래 음성 풀로 돌아간다.</summary>
        public ISoundOutput Output
        {
            get => output;
            set => output = value ?? realOutput;
        }

        static float Now => Time.unscaledTime; // 간격은 실시간 (카드 · 일시정지 중에도 UI 소리 간격이 맞게)

        void Setup(SoundLibrary soundLibrary)
        {
            library = soundLibrary;
            gate = new SoundGate(library.risingStepSemitones, library.risingMaxSemitones, library.risingResetSeconds);
            realOutput = output = new AudioSourceOutput(transform, library.maxVoices);
            Music = new BgmPlayer(transform, library);
        }

        void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            DontDestroyOnLoad(gameObject);
            SceneManager.activeSceneChanged += OnSceneChanged;
        }

        void OnDestroy()
        {
            SceneManager.activeSceneChanged -= OnSceneChanged;
            if (instance == this)
            {
                instance = null;
                AudioListener.pause = false;
            }
        }

        // 씬 이동: 전투 소리 · 반복 소리 · BGM 정리 (7-L 예외). 버튼 소리만 끝까지 둔다. BGM은 새 씬의 연결부가 다시 튼다
        void OnSceneChanged(Scene previous, Scene next)
        {
            realOutput.StopAll(keepUi: true);
            Music.Stop();
            gate.Reset();
        }

        void Update()
        {
            // 일시정지: BGM · 전투 소리는 그 자리에서 멈췄다가 재개하면 이어서 (UI 음성만 ignoreListenerPause)
            AudioListener.pause = GameManager.Current != null && SoundPolicy.PausesCombat(GameManager.Current.CurrentState);
            Music.Tick(Time.unscaledDeltaTime);
        }

        /// <summary>효과음 1회. 낼 수 없으면(상태 · 간격 · 동시 수 · 음성 부족 · 클립 없음) 조용히 생략하고 false.</summary>
        public bool Play(SoundId id)
        {
            var entry = Resolve(id);
            if (entry == null || !gate.TryPlay(id, entry.Rule, Now, entry.clip.length, out float pitch))
                return false;
            if (entry.pitchJitter > 0f)
                pitch *= 1f + Random.Range(-entry.pitchJitter, entry.pitchJitter);
            return output.Play(id, entry.clip, entry.category, entry.volume * library.sfxVolume, pitch, false) >= 0;
        }

        /// <summary>반복 재생 (혈풍선처럼 길이가 정해지지 않은 소리). StopLoop에 돌려줄 번호, 못 내면 -1.</summary>
        public int PlayLoop(SoundId id)
        {
            var entry = Resolve(id);
            return entry == null ? -1 : output.Play(id, entry.clip, entry.category, entry.volume * library.sfxVolume, 1f, true);
        }

        public void StopLoop(int handle) => output.Stop(handle);

        SoundEntry Resolve(SoundId id)
        {
            var entry = library.Find(id);
            if (entry == null || entry.clip == null)
            {
                WarnMissing(id); // 클립이 빈 ID는 조용히 건너뜀, 경고는 에디터 콘솔에만 (7-L 예외)
                return null;
            }
            var state = GameManager.Current != null ? GameManager.Current.CurrentState : GameState.Play;
            return SoundPolicy.Allows(entry.category, state) ? entry : null;
        }

        readonly System.Collections.Generic.HashSet<SoundId> warned = new();

        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        void WarnMissing(SoundId id)
        {
            if (warned.Add(id)) // 같은 ID는 한 번만 (초당 수십 번 요청될 수 있음)
                Debug.LogWarning($"[사운드] {id}: 클립이 없어 건너뜀");
        }
    }
}
