using Game.Core;
using Game.Dialogue;
using Game.Enemies;
using Game.Enemies.Boss;
using Game.UI;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// 에디터 전용 개발자 모드 창 (Tools/Project/개발자 모드). 플레이 중 버튼으로 DebugKeys 기능과 보스 확인용 조작을 쓴다.
    /// DebugKeys처럼 기존 시스템의 공개 진입점만 호출한다 — 디버그 전용 우회 경로를 만들지 않는다.
    /// 에디터 폴더라 빌드에는 들어가지 않는다.
    /// </summary>
    public class DevModeWindow : EditorWindow
    {
        Vector2 scroll;

        [MenuItem("Tools/Project/개발자 모드")]
        static void Open() => GetWindow<DevModeWindow>("개발자 모드");

        void OnInspectorUpdate() => Repaint(); // 플레이 중 보스 HP · 패턴 표시 갱신

        void OnGUI()
        {
            if (!Application.isPlaying)
            {
                EditorGUILayout.HelpBox("플레이 모드에서 사용할 수 있습니다.", MessageType.Info);
                return;
            }
            var keys = FindFirstObjectByType<DebugKeys>();
            if (keys == null)
            {
                EditorGUILayout.HelpBox("InGame 씬에서 사용할 수 있습니다 (DebugKeys 없음).", MessageType.Info);
                return;
            }

            // 카드 선택 · 일시정지 · 결과 화면 중에는 상태가 꼬이지 않게 플레이 중에만 (DebugKeys와 같은 규칙)
            bool playing = GameManager.IsIn(GameState.Play);
            if (!playing)
                EditorGUILayout.HelpBox("게임 진행 중(Play 상태)에만 누를 수 있습니다.", MessageType.None);

            scroll = EditorGUILayout.BeginScrollView(scroll);
            using (new EditorGUI.DisabledScope(!playing))
            {
                DrawDialogueDemo();
                EditorGUILayout.Space();
                DrawPlayer(keys);
                EditorGUILayout.Space();
                DrawBoss();
            }
            EditorGUILayout.EndScrollView();
        }

        // ───────── AI 대사 시연 ─────────
        // 버튼은 감지기와 같은 입구(DialogueDirector.Report)로 상황을 넣는다 → 문지기 · 우선순위 · 서버 · 말풍선 흐름이 실제와 똑같다.
        // 시연 모드는 "20초 간격"만 줄인 설정 복사본을 쓴다 (원본 에셋은 그대로).

        const float DemoIntervalSeconds = 3f;
        const float DemoPauseSeconds = 5f;
        static bool demoMode;
        static DialogueSettings originalSettings;
        static DialogueSettings demoSettings;

        static void DrawDialogueDemo()
        {
            EditorGUILayout.LabelField("AI 대사 시연", EditorStyles.boldLabel);
            var director = FindFirstObjectByType<DialogueDirector>();
            if (director == null || director.Settings == null)
            {
                EditorGUILayout.HelpBox("DialogueDirector 또는 설정이 없습니다.", MessageType.Warning);
                return;
            }

            demoMode = EditorGUILayout.ToggleLeft($"시연 모드 (대사 간격 {director.Settings.minIntervalSeconds:0}초 → {DemoIntervalSeconds:0}초, 실패 시 쉬는 시간 {DemoPauseSeconds:0}초)", demoMode);
            ApplyDemoMode(director); // 재도전으로 씬이 다시 읽혀도 켜 둔 상태를 유지

            EditorGUILayout.LabelField("서버", director.Settings.serverUrl);
            EditorGUILayout.LabelField("상태", StatusText(director));

            EditorGUILayout.LabelField("상황 보내기 (실제 감지와 같은 입구 → 같은 흐름)");
            DrawSituationButtons(director);

            if (GUILayout.Button("요청 규칙 초기화 (간격 · 자동 중지 해제)"))
                director.Configure(director.Settings);

            DrawLastExchange(director);
        }

        static void ApplyDemoMode(DialogueDirector director)
        {
            bool applied = demoSettings != null && director.Settings == demoSettings;
            if (demoMode == applied)
                return;

            if (demoMode)
            {
                originalSettings = director.Settings;
                demoSettings = Instantiate(originalSettings);
                demoSettings.minIntervalSeconds = DemoIntervalSeconds;
                demoSettings.pauseSeconds = DemoPauseSeconds;
                director.Configure(demoSettings);
            }
            else if (originalSettings != null)
            {
                director.Configure(originalSettings);
            }
        }

        static string StatusText(DialogueDirector director)
        {
            if (!director.IsOn)
                return "꺼짐 (설정 꺼짐 또는 게임 종료)";
            if (director.WaitingForReply)
                return "서버 응답 기다리는 중…";
            if (director.CanRequestNow)
                return "준비됨 — 상황을 보내면 바로 요청";
            return "간격 · 자동 중지 대기 중 (보낸 상황은 버려짐)";
        }

        static void DrawSituationButtons(DialogueDirector director)
        {
            var weapons = director.Inventory != null ? director.Inventory.Owned : null;
            var lastWeapon = weapons != null && weapons.Count > 0 ? weapons[weapons.Count - 1] : null;
            var settings = director.Settings;

            // 우선순위 · detail 문구는 각 감지기(Triggers/*)가 보내는 것과 같게 맞춘다
            Send(director, "게임 시작", DialogueSituation.RUN_START, DialoguePriority.Low, null);
            if (lastWeapon != null)
            {
                Send(director, "무공 선택", DialogueSituation.SKILL_PICKED, DialoguePriority.Mid,
                    $"{lastWeapon.Data.displayName} Lv{lastWeapon.Level} 강화");
                Send(director, "무공 최대 레벨", DialogueSituation.SKILL_MAXED, DialoguePriority.Mid, lastWeapon.Data.displayName);
            }
            Send(director, "모든 무공 최대 레벨", DialogueSituation.ALL_MAXED, DialoguePriority.High, null);
            foreach (var elite in settings.elites)
                Send(director, $"강적 첫 조우: {elite.label}", DialogueSituation.ELITE_SEEN, DialoguePriority.High, elite.label);
            Send(director, "적에게 압도됨", DialogueSituation.OVERWHELMED, DialoguePriority.Mid, $"화면 안 적 {settings.overwhelmedCount}마리");
            Send(director, "포위당함", DialogueSituation.SURROUNDED, DialoguePriority.High, $"닿은 적 {settings.surroundedCount}마리");

            float elapsed = director.Waves != null ? director.Waves.Elapsed : 0f;
            Send(director, "보스 조기 소환", DialogueSituation.BOSS_SUMMONED, DialoguePriority.Low,
                $"{(int)elapsed / 60}분 {(int)elapsed % 60}초에 조기 소환");

            // 체력 위험은 요청에 실제 체력(%)이 담기므로 진짜로 체력을 깎아 LowHpTrigger가 감지하게 한다
            var health = director.Health;
            if (health == null)
                return;
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button($"체력 위험 (체력 {settings.lowHpRatio * 100f - 5f:0}%로 깎아 실제 감지)"))
                    DropHpBelowThreshold(health, settings.lowHpRatio - 0.05f);
                if (GUILayout.Button("체력 회복", GUILayout.Width(80)))
                    health.Heal(health.MaxHp); // 회복해야 체력 위험 감지가 다시 켜진다
            }
        }

        static void Send(DialogueDirector director, string label, DialogueSituation situation, DialoguePriority priority, string detail)
        {
            if (GUILayout.Button($"{label}  ({situation})"))
            {
                if (!director.Report(situation, priority, detail))
                    Debug.Log($"[AI 대사 시연] {situation}: 지금은 요청할 수 없어 버려짐 (간격 · 응답 대기 · 자동 중지)");
            }
        }

        static void DropHpBelowThreshold(Game.Player.PlayerHealth health, float targetRatio)
        {
            float damage = health.CurrentHp - health.MaxHp * targetRatio;
            if (damage <= 0f)
                return; // 이미 기준 아래
            bool wasInvincible = health.Invincible;
            health.Invincible = false; // 무적(F2)을 켜 둔 채 시연해도 깎이도록 잠깐만 끈다
            health.TakeDamage(damage);
            health.Invincible = wasInvincible;
        }

        static void DrawLastExchange(DialogueDirector director)
        {
            if (director.LastRequest == null)
                return;
            EditorGUILayout.LabelField("마지막 요청 JSON (Unity → 서버)");
            EditorGUILayout.TextArea(JsonUtility.ToJson(director.LastRequest, true));
            EditorGUILayout.LabelField("마지막 응답 (서버 → Unity)");
            if (director.LastError != null)
                EditorGUILayout.HelpBox("실패: " + director.LastError, MessageType.Warning);
            else if (director.LastLine != null)
                EditorGUILayout.HelpBox(director.LastLine, MessageType.None);
        }

        static void DrawPlayer(DebugKeys keys)
        {
            EditorGUILayout.LabelField("플레이어 · 무기 (F1~F5)", EditorStyles.boldLabel);
            if (GUILayout.Button("레벨업 (F1)")) keys.LevelUpNow();
            if (GUILayout.Button("무적 켜기/끄기 (F2)")) keys.ToggleInvincible();
            if (GUILayout.Button("보유 무기 최대 레벨 (F4)")) keys.MaxOwnedWeapons();
            if (GUILayout.Button("스폰 최대 켜기/끄기 (F5)")) keys.ToggleFastestSpawn();
            DrawWeaponPicker(keys.Inventory);
        }

        // 카탈로그(레벨업 카드에 나오는 무기 목록)에서 골라 바로 획득. 이미 보유한 무기는 레벨만 보여 주고 잠근다.
        static void DrawWeaponPicker(Game.Weapons.WeaponInventory inventory)
        {
            EditorGUILayout.LabelField("무기 획득 (F3 = 화산십이검)");
            if (inventory == null || inventory.Catalog == null)
            {
                EditorGUILayout.HelpBox("WeaponInventory 또는 카탈로그가 연결되지 않았습니다.", MessageType.Warning);
                return;
            }
            foreach (var data in inventory.Catalog.weapons)
            {
                if (data == null) continue;
                int level = inventory.GetLevel(data);
                using (new EditorGUI.DisabledScope(level > 0))
                    if (GUILayout.Button(level > 0 ? $"{data.displayName}  (보유 Lv{level})" : data.displayName))
                        inventory.Acquire(data);
            }
        }

        static void DrawBoss()
        {
            EditorGUILayout.LabelField("보스", EditorStyles.boldLabel);
            var waves = FindFirstObjectByType<WaveDirector>();
            var spawner = FindFirstObjectByType<BossSpawner>();
            var boss = spawner != null ? spawner.Boss : null;
            var behaviour = spawner != null ? spawner.Behaviour : null;

            if (boss == null || !boss.IsAlive)
            {
                using (new EditorGUI.DisabledScope(waves == null || waves.Table == null || waves.IsBossPhase))
                    if (GUILayout.Button("보스 단계로 건너뛰기 (10분 도달과 같은 흐름)"))
                        waves.Advance(waves.Table.bossSeconds);
                return;
            }

            EditorGUILayout.LabelField($"HP {boss.CurrentHp:0} / {behaviour.Data.maxHp:0}   {behaviour.Phase}페이즈   패턴: {(behaviour.Current != null ? behaviour.Current.Name : "-")}");

            float phase2Hp = behaviour.Data.maxHp * behaviour.Data.phase2HpRatio;
            using (new EditorGUI.DisabledScope(behaviour.Phase >= 2 || boss.CurrentHp <= phase2Hp))
                if (GUILayout.Button("2페이즈로 (HP를 전환선 아래로)"))
                    boss.TakeDamage(boss.CurrentHp - phase2Hp + 1f); // 평소 피격 경로 → 전환 연출도 그대로

            EditorGUILayout.LabelField("다음 패턴 지정 (쿨타임 · 거리 무시)");
            foreach (var pattern in behaviour.Patterns)
                if (GUILayout.Button($"{pattern.Name}  (쿨 {pattern.CooldownRemaining:0.0}초)"))
                    behaviour.RequestPattern(pattern);

            if (GUILayout.Button("보스 처치"))
                boss.TakeDamage(boss.CurrentHp);
        }
    }
}
