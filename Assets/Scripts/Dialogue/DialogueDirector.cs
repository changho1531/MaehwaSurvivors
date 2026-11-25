using System;
using System.Collections.Generic;
using Game.Core;
using Game.Enemies;
using Game.Player;
using Game.Progression;
using Game.Weapons;
using UnityEngine;

namespace Game.Dialogue
{
    /// <summary>
    /// AI 대사 진행 (설계서 13절). 감지기(DialogueTrigger)가 Report로 상황을 알리면 →
    /// 그 프레임 끝(LateUpdate)에 우선순위가 가장 높은 하나만 골라 → 게임 상태를 묶어 서버에 요청 → 성공하면 말풍선.
    /// 게임 코어는 이 클래스를 모른다: 감지기가 기존 이벤트를 구독만 하므로 대사를 꺼도, 서버가 꺼져 있어도 게임은 같다.
    /// 실패는 화면에 아무것도 띄우지 않고 에디터 콘솔에만 남긴다 (규칙 7).
    /// </summary>
    public class DialogueDirector : MonoBehaviour
    {
        [SerializeField] DialogueSettings settings;
        [SerializeField] SpeechBubble bubble;
        [Header("요청에 담을 게임 상태 · 감지기가 구독할 대상")]
        [SerializeField] PlayerHealth playerHealth;
        [SerializeField] PlayerLevel playerLevel;
        [SerializeField] WeaponInventory inventory;
        [SerializeField] WaveDirector waves;
        [SerializeField] LevelUpFlow levelUpFlow;

        readonly List<DialogueSituation> pendingSituations = new();
        readonly List<DialoguePriority> pendingPriorities = new();
        readonly List<string> pendingDetails = new();
        DialogueGate gate;
        bool runEnded;

        public DialogueSettings Settings => settings;
        public PlayerHealth Health => playerHealth;
        public WeaponInventory Inventory => inventory;
        public WaveDirector Waves => waves;
        public LevelUpFlow LevelUpFlow => levelUpFlow;
        public SpeechBubble Bubble => bubble;

        /// <summary>판마다 새 ID → 서버 Chat Memory도 새 대화 (재시작 예외). 씬을 다시 읽으면 새로 만들어진다.</summary>
        public string RunId { get; } = Guid.NewGuid().ToString("N");

        /// <summary>테스트가 씬 로드 전에 넣는 가짜 클라이언트 — 서버 없이 규칙을 검증한다. 비어 있으면 설정의 서버 주소로 만든다.</summary>
        public static IDialogueClient ClientOverride { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => ClientOverride = null;

        IDialogueClient client;

        /// <summary>감지 · 요청을 할지. 꺼져 있거나 게임 오버 · 클리어 뒤에는 감지기도 쉰다 (규칙 9).</summary>
        public bool IsOn => settings != null && settings.enabled && !runEnded;

        /// <summary>마지막으로 보낸 요청 (테스트 · 디버그용)</summary>
        public DialogueRequest LastRequest { get; private set; }

        static float Now => Time.unscaledTime; // 최소 간격 · 자동 중지는 Groq 한도 보호용이라 실시간

        void Awake() => Configure(settings);

        /// <summary>설정을 바꾸고 요청 규칙을 처음 상태로 (테스트에서 수치를 줄일 때).</summary>
        public void Configure(DialogueSettings newSettings)
        {
            settings = newSettings;
            gate = settings != null ? new DialogueGate(settings.minIntervalSeconds, settings.failuresBeforePause, settings.pauseSeconds) : null;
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
            if (next is not (GameState.GameOver or GameState.GameClear))
                return;
            // 결과 화면에는 말풍선 없음. 대기 중인 응답은 와도 버린다 (13절 예외)
            runEnded = true;
            if (bubble != null)
                bubble.Hide();
        }

        /// <summary>
        /// 감지기가 상황을 알린다. 지금 요청할 수 없으면(간격 · 대기 중 · 중지) 바로 버리고 false (규칙 1 · 3).
        /// "한 판 1회" 상황은 받아들여졌을 때만 소진해야 다른 대사에 밀려 영영 사라지지 않는다.
        /// </summary>
        public bool Report(DialogueSituation situation, DialoguePriority priority, string detail = null)
        {
            if (!IsOn || gate == null || !gate.CanRequest(Now))
                return false;
            pendingSituations.Add(situation);
            pendingPriorities.Add(priority);
            pendingDetails.Add(detail);
            return true;
        }

        // 같은 프레임에 생긴 상황들을 모아 하나만 고른다 (규칙 2)
        void LateUpdate()
        {
            if (pendingSituations.Count == 0)
                return;
            int pick = DialogueGate.PickIndex(pendingPriorities);
            var request = BuildRequest(pendingSituations[pick], pendingDetails[pick]);
            pendingSituations.Clear();
            pendingPriorities.Clear();
            pendingDetails.Clear();
            if (!IsOn || !gate.CanRequest(Now))
                return;

            LastRequest = request;
            gate.OnSent();
            client ??= ClientOverride ?? new DialogueClient(settings.serverUrl, settings.timeoutSeconds);
            client.Send(request, OnResult);
        }

        void OnResult(DialogueResult result)
        {
            if (this == null)
                return; // 응답 전에 씬이 바뀜
            if (runEnded)
            {
                gate.OnDiscarded();
                return;
            }
            if (!result.Success)
            {
                gate.OnFailed(Now);
                Warn(result.Error);
                return;
            }
            gate.OnShown(Now);
            if (bubble != null)
                bubble.Show(result.Line, settings.BubbleSeconds(result.Line.Length));
        }

        DialogueRequest BuildRequest(DialogueSituation situation, string detail)
        {
            var request = new DialogueRequest { runId = RunId, situation = situation.ToString(), detail = detail ?? "" };
            if (playerHealth != null && playerHealth.MaxHp > 0f)
                request.hpPercent = Mathf.RoundToInt(playerHealth.CurrentHp / playerHealth.MaxHp * 100f);
            if (waves != null)
                request.elapsedSec = Mathf.FloorToInt(waves.Elapsed);
            if (playerLevel != null)
                request.playerLevel = playerLevel.Level;
            if (inventory != null)
                foreach (var weapon in inventory.Owned)
                    request.skills.Add(new SkillEntry { name = weapon.Data.displayName, level = weapon.Level });
            return request;
        }

        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        static void Warn(string reason) => Debug.LogWarning("[AI 대사] " + reason); // 빌드에서는 로그도 없음 (규칙 7)
    }
}
