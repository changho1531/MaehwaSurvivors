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
    /// AI 대사의 중심(지휘자). 흐름: 감지기 Report → DialogueGate가 요청 가능 여부 판단 → LateUpdate에 우선순위 최고 하나 선택
    /// → 게임 상태를 담아 서버에 비동기 요청 → 성공 시 말풍선, 실패 시 콘솔 로그만.
    /// 감지기는 기존 이벤트를 구독만 하므로, 대사나 서버가 꺼져도 게임은 똑같이 돈다.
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

        public DialogueSettings Settings => settings;
        public PlayerHealth Health => playerHealth;
        public WeaponInventory Inventory => inventory;
        public WaveDirector Waves => waves;
        public LevelUpFlow LevelUpFlow => levelUpFlow;
        public SpeechBubble Bubble => bubble;

        /// <summary>판마다 새 ID → 서버 Chat Memory도 새 대화.</summary>
        public string RunId { get; } = Guid.NewGuid().ToString("N");

        /// <summary>테스트가 씬 로드 전에 넣는 가짜 클라이언트 — 서버 없이 규칙을 검증한다.</summary>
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

        // 호출 수 제한이 목적이라 일시정지와 무관한 실제 시간으로 잰다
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

        // 게임이 끝나면 말풍선을 숨기고 늦게 온 응답도 버린다
        void OnStateChanged(GameState previous, GameState next)
        {
            if (next is not (GameState.GameOver or GameState.GameClear))
                return;
            runEnded = true;
            if (bubble != null)
                bubble.Hide();
        }

        /// <summary>
        /// [흐름 ① → ②] 감지기가 상황을 알린다.
        /// 받아들여졌는지 돌려주는 이유: "한 판 1회" 상황은 받아들여졌을 때만 소진해야 다른 대사에 밀려 사라지지 않는다
        /// </summary>
        public bool Report(DialogueSituation situation, DialoguePriority priority, string detail = null)
        {
            if (!IsOn || gate == null || !gate.CanRequest(Now))
                return false;
            pending.Add((situation, priority, detail));
            return true;
        }

        // 모든 감지기의 Update가 끝난 뒤에 골라야 같은 프레임 상황을 다 비교할 수 있다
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
            // 처음 한 번만 만든다: client가 null일 때만(??=) 대입. 테스트용 가짜(ClientOverride)가 있으면 그것, 없으면(??) 진짜 클라이언트
            client ??= ClientOverride ?? new DialogueClient(settings.serverUrl, settings.timeoutSeconds);
            client.Send(request, OnResult);
        }

        void OnResult(DialogueResult result)
        {
            if (this == null)
                return; // 응답 전에 씬이 바뀜

            if (runEnded)
            {
                gate.OnDiscarded(); // 결과 화면에는 말풍선을 띄우지 않는다
                return;
            }

            if (!result.Success)
            {
                gate.OnFailed(Now);
                LastError = result.Error;
                Warn(result.Error);
                return;
            }

            LastLine = result.Line;
            LastError = null;
            gate.OnShown(Now); // 최소 간격은 화면에 뜬 때부터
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
            {
                foreach (var weapon in inventory.Owned)
                    request.skills.Add(new SkillEntry { name = weapon.Data.displayName, level = weapon.Level });
            }
            return request;
        }

        // 부가 기능이라 플레이어에게 오류를 보여 주지 않는다
        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        static void Warn(string reason) => Debug.LogWarning("[AI 대사] " + reason);
    }
}
