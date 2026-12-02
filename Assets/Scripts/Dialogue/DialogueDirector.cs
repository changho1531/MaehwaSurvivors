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
    /// AI 대사의 중심(지휘자). 한 번의 대사가 지나가는 순서:
    ///   [흐름 ①] 감지기(DialogueTrigger)가 상황을 Report로 알린다
    ///   [흐름 ②] DialogueGate가 "지금 요청해도 되나"(20초 간격 · 1건만 · 자동 중지)를 본다. 안 되면 바로 버림
    ///   [흐름 ③] 프레임 끝(LateUpdate)에 모인 상황 중 우선순위가 가장 높은 하나만 고른다
    ///   [흐름 ④] 게임 상태(체력 · 시간 · 레벨 · 무공)를 묶어 서버에 비동기 요청 (3초 제한)
    ///   [흐름 ⑥] 성공하면 말풍선. 실패하면 화면엔 아무것도 없고 에디터 콘솔에만 이유를 남긴다
    ///   ([흐름 ⑤]는 Spring Boot 서버 쪽)
    ///
    /// 게임 코어는 이 클래스를 모른다: 감지기가 기존 이벤트를 '구독만' 하므로(Observer)
    /// 대사를 꺼도, 서버가 꺼져 있어도 게임은 똑같이 돈다.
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

        /// <summary>이번 프레임에 들어온 상황 후보. LateUpdate에서 하나만 골라 쓰고 비운다.</summary>
        readonly List<(DialogueSituation situation, DialoguePriority priority, string detail)> pending = new();

        DialogueGate gate;
        IDialogueClient client;
        bool runEnded;

        // 감지기들이 구독 대상을 찾을 때 쓴다 (감지기마다 인스펙터 연결을 반복하지 않도록 한곳에 모음)
        public DialogueSettings Settings => settings;
        public PlayerHealth Health => playerHealth;
        public WeaponInventory Inventory => inventory;
        public WaveDirector Waves => waves;
        public LevelUpFlow LevelUpFlow => levelUpFlow;
        public SpeechBubble Bubble => bubble;

        /// <summary>판마다 새 ID → 서버 Chat Memory도 새 대화. 씬을 다시 읽으면 새로 만들어진다.</summary>
        public string RunId { get; } = Guid.NewGuid().ToString("N");

        /// <summary>테스트가 씬 로드 전에 넣는 가짜 클라이언트 — 서버 없이 규칙을 검증한다. 비어 있으면 설정의 서버 주소로 만든다.</summary>
        public static IDialogueClient ClientOverride { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => ClientOverride = null;

        /// <summary>감지 · 요청을 할지. 설정에서 꺼져 있거나 게임 오버 · 클리어 뒤에는 감지기도 쉰다.</summary>
        public bool IsOn => settings != null && settings.enabled && !runEnded;

        /// <summary>마지막으로 보낸 요청 (테스트 · 디버그용)</summary>
        public DialogueRequest LastRequest { get; private set; }

        /// <summary>마지막 응답: 성공이면 LastLine, 실패면 LastError (개발자 모드 시연 창에 표시)</summary>
        public string LastLine { get; private set; }
        public string LastError { get; private set; }

        /// <summary>지금 상황을 알리면 받아들여지는지 / 서버 응답을 기다리는 중인지 (시연 창 상태 표시)</summary>
        public bool CanRequestNow => IsOn && gate != null && gate.CanRequest(Now);
        public bool WaitingForReply => gate != null && gate.InFlight;

        // 간격 · 자동 중지는 Groq 호출 수를 줄이려는 것이라 일시정지와 상관없는 실제 시간으로 잰다
        static float Now => Time.unscaledTime;

        void Awake() => Configure(settings);

        /// <summary>설정을 바꾸고 요청 규칙을 처음 상태로 (테스트에서 수치를 줄일 때).</summary>
        public void Configure(DialogueSettings newSettings)
        {
            settings = newSettings;
            gate = settings != null
                ? new DialogueGate(settings.minIntervalSeconds, settings.failuresBeforePause, settings.pauseSeconds)
                : null;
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

        // FSM 상태 변화 구독: 게임이 끝나면 말풍선을 숨기고, 늦게 온 응답도 버린다
        void OnStateChanged(GameState previous, GameState next)
        {
            if (next is not (GameState.GameOver or GameState.GameClear))
                return;
            runEnded = true;
            if (bubble != null)
                bubble.Hide();
        }

        /// <summary>
        /// [흐름 ① → ②] 감지기가 상황을 알린다. 지금 요청할 수 없으면(간격 · 대기 중 · 중지) 바로 버리고 false.
        /// 반환값이 있는 이유: "한 판 1회" 상황(강적 첫 조우)은 받아들여졌을 때만 소진해야 다른 대사에 밀려 영영 사라지지 않는다.
        /// </summary>
        public bool Report(DialogueSituation situation, DialoguePriority priority, string detail = null)
        {
            if (!IsOn || gate == null || !gate.CanRequest(Now))
                return false;
            pending.Add((situation, priority, detail));
            return true;
        }

        // [흐름 ③ → ④] 같은 프레임에 생긴 상황들을 모아 하나만 골라 보낸다.
        // LateUpdate인 이유: 모든 감지기의 Update가 끝난 뒤에 골라야 같은 프레임 상황을 다 비교할 수 있다
        void LateUpdate()
        {
            if (pending.Count == 0)
                return;

            int pick = DialogueGate.PickIndex(pending.ConvertAll(p => p.priority));
            var request = BuildRequest(pending[pick].situation, pending[pick].detail);
            pending.Clear();
            if (!IsOn || !gate.CanRequest(Now))
                return;

            LastRequest = request;
            gate.OnSent();
            client ??= ClientOverride ?? new DialogueClient(settings.serverUrl, settings.timeoutSeconds);
            client.Send(request, OnResult); // 비동기: 게임은 멈추지 않고, 응답이 오면 OnResult가 불린다
        }

        // [흐름 ⑥] 서버 응답 처리
        void OnResult(DialogueResult result)
        {
            if (this == null)
                return; // 응답이 오기 전에 씬이 바뀌어 이 오브젝트가 사라짐

            if (runEnded)
            {
                gate.OnDiscarded(); // 결과 화면에는 말풍선을 띄우지 않는다
                return;
            }

            if (!result.Success)
            {
                gate.OnFailed(Now); // 연속 실패가 쌓이면 잠시 요청을 멈춘다
                LastError = result.Error;
                Warn(result.Error);
                return;
            }

            LastLine = result.Line;
            LastError = null;
            gate.OnShown(Now); // 다음 대사까지 최소 간격은 이때부터 잰다
            if (bubble != null)
                bubble.Show(result.Line, settings.BubbleSeconds(result.Line.Length));
        }

        // 서버가 상황에 맞는 말을 하도록 지금 게임 상태를 요청 JSON에 담는다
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
            {
                foreach (var weapon in inventory.Owned)
                    request.skills.Add(new SkillEntry { name = weapon.Data.displayName, level = weapon.Level });
            }
            return request;
        }

        // 부가 기능이라 플레이어에게 오류를 보여 주지 않는다. 빌드에서는 로그 호출 자체가 사라진다
        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        static void Warn(string reason) => Debug.LogWarning("[AI 대사] " + reason);
    }
}
