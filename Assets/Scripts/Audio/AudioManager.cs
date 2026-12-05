using Game.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Audio
{
    /// <summary>
    /// 효과음·BGM 재생기. 요청 → 상태 허용(SoundPolicy) → 간격·동시 수(SoundGate) → 음성 풀 재생.
    /// 게임 코드는 이 클래스를 모르고 연결부(SoundBinder)가 이벤트를 듣고 부른다. 씬을 넘어 유지해 버튼 소리가 씬 이동에 끊기지 않는다.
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

        /// <summary>
        /// 실제로 소리를 내는 쪽.
        /// 테스트가 가짜로 바꾼다. null이면 원래 음성 풀
        /// </summary>
        public ISoundOutput Output
        {
            get => output;
            set => output = value ?? realOutput;
        }

        static float Now => Time.unscaledTime; // 실시간: 일시정지 중에도 UI 소리 간격이 맞게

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

        // 버튼 소리만 남기고 정리. BGM은 새 씬의 연결부가 다시 튼다
        void OnSceneChanged(Scene previous, Scene next)
        {
            realOutput.StopAll(keepUi: true);
            Music.Stop();
            gate.Reset();
        }

        void Update()
        {
            // UI 음성만 ignoreListenerPause라 일시정지 중에도 난다
            AudioListener.pause = GameManager.Current != null && SoundPolicy.PausesCombat(GameManager.Current.CurrentState);
            Music.Tick(Time.unscaledDeltaTime);
        }

        /// <summary>
        /// 효과음 1회.
        /// 낼 수 없으면 조용히 생략하고 false
        /// </summary>
        public bool Play(SoundId id)
        {
            var entry = Resolve(id);
            if (entry == null || !gate.TryPlay(id, entry.Rule, Now, entry.clip.length, out float pitch))
                return false;
            if (entry.pitchJitter > 0f)
                pitch *= 1f + Random.Range(-entry.pitchJitter, entry.pitchJitter);
            return output.Play(id, entry.clip, entry.category, entry.volume * library.sfxVolume, pitch, false) >= 0;
        }

        /// <summary>길이가 정해지지 않은 소리용. StopLoop에 넘길 번호, 못 내면 -1</summary>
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
                WarnMissing(id);
                return null;
            }
            var state = GameManager.Current != null ? GameManager.Current.CurrentState : GameState.Play;
            return SoundPolicy.Allows(entry.category, state) ? entry : null;
        }

        readonly System.Collections.Generic.HashSet<SoundId> warned = new();

        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        void WarnMissing(SoundId id)
        {
            if (warned.Add(id)) // 초당 수십 번 요청될 수 있어 한 번만 경고
                Debug.LogWarning($"[사운드] {id}: 클립이 없어 건너뜀");
        }
    }
}
