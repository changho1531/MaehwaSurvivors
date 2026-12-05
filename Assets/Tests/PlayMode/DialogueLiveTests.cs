using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Game.Core;
using Game.Dialogue;
using Game.Enemies;
using Game.Enemies.Boss;
using Game.Player;
using Game.Pooling;
using Game.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Game.Tests.PlayMode
{
    /// <summary>실제 대사 서버로 8종 상황을 일으켜 대사·응답 시간을 Library/TestResults/dialogue-live.txt에 남긴다. 서버가 꺼져 있으면 Ignore.</summary>
    public class DialogueLiveTests
    {
        const string ReportPath = "Library/TestResults/dialogue-live.txt";

        readonly InGameScene scene = new();
        readonly List<string> report = new();
        readonly List<string> problems = new();
        DialogueDirector director;
        DialogueSettings settings;
        string lastWarning;

        [UnitySetUp]
        public IEnumerator Load()
        {
            DialogueDirector.ClientOverride = null;
            Application.logMessageReceived += OnLog;
            yield return scene.Load();
            director = Object.FindFirstObjectByType<DialogueDirector>();
        }

        [UnityTearDown]
        public IEnumerator Restore()
        {
            Application.logMessageReceived -= OnLog;
            if (settings != null)
                Object.Destroy(settings);
            PrefabPools.ReleaseAll();
            Time.timeScale = 1f;
            yield return null;
        }

        void OnLog(string message, string stack, LogType type)
        {
            if (message.StartsWith("[AI 대사]"))
                lastWarning = message;
        }

        [UnityTest]
        public IEnumerator L1_AllSituations_WithLiveServer()
        {
            yield return WaitResult("RUN_START", director.LastRequest, Time.realtimeSinceStartup);
            if (!director.Bubble.IsShowing && lastWarning != null && lastWarning.Contains("Cannot connect"))
                Assert.Ignore("대사 서버가 꺼져 있어 건너뜀: " + lastWarning);

            // 간격 없이 확인하도록 설정 복사본
            settings = Object.Instantiate(director.Settings);
            settings.minIntervalSeconds = 0f;
            director.Configure(settings);
            scene.StopSpawningAndClear();
            DisableWeapons();

            var health = scene.Player.GetComponent<PlayerHealth>();
            var inventory = scene.Inventory;
            var start = inventory.Owned[0].Data;

            yield return Expect(DialogueSituation.SKILL_PICKED, null, () => scene.Level.AddXp(scene.Level.RequiredXp), ChooseFirstCard());
            DisableWeapons();

            yield return Expect(DialogueSituation.SKILL_MAXED, () =>
            {
                while (inventory.Upgrade(start)) { }
            });

            // 호신강 감소 배율을 되돌리고 깎는다
            yield return Expect(DialogueSituation.LOW_HP, () =>
            {
                health.IncomingDamageMultiplier = 1f;
                health.TakeDamage(health.MaxHp * 0.8f);
            });
            health.Invincible = true;

            yield return Expect(DialogueSituation.SURROUNDED, () =>
            {
                for (int i = 0; i < 5; i++)
                    scene.SpawnAt(Quaternion.Euler(0, 0, i * 72f) * Vector2.right * 0.4f, chase: false);
            });
            scene.Spawner.ReleaseAll();

            yield return Expect(DialogueSituation.OVERWHELMED, () =>
            {
                for (int i = 0; i < 42; i++)
                    scene.SpawnAt(Quaternion.Euler(0, 0, i * 360f / 42f) * Vector2.right * (2.5f + i % 3), chase: false);
            });
            scene.Spawner.ReleaseAll();

            var prefabs = new List<Enemy>();
            scene.Spawner.Waves.Table.CollectPrefabs(prefabs);
            var sorcerer = prefabs.Find(p => p.GetComponent<SorcererBehaviour>() != null);
            yield return Expect(DialogueSituation.ELITE_SEEN, () => scene.SpawnAt(new Vector2(3f, 1f), false, sorcerer));
            scene.Spawner.ReleaseAll();
            PrefabPools.ReleaseAll();

            var waves = scene.Spawner.Waves;
            yield return Expect(DialogueSituation.BOSS_SUMMONED, () =>
            {
                waves.Advance(waves.Table.earlySummonSeconds);
                Assert.IsTrue(waves.SummonBossEarly(), "조기 소환 실패");
            });

            var bossSpawner = Object.FindFirstObjectByType<BossSpawner>();
            yield return Expect(DialogueSituation.ELITE_SEEN, () =>
            {
                var boss = bossSpawner.Boss;
                var position = (Vector2)scene.Player.transform.position + new Vector2(3f, 1.5f);
                boss.transform.position = position;
                boss.GetComponent<Rigidbody2D>().position = position;
            });

            // 마지막 무기의 SKILL_MAXED와 같은 프레임
            yield return Expect(DialogueSituation.ALL_MAXED, () =>
            {
                foreach (var data in inventory.Catalog.weapons)
                {
                    inventory.Acquire(data);
                    while (inventory.Upgrade(data)) { }
                }
                DisableWeapons();
            });

            Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
            File.WriteAllText(ReportPath, string.Join("\n", report) + "\n", new UTF8Encoding(false));
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        IEnumerator ChooseFirstCard()
        {
            var flow = scene.LevelUpFlow;
            float end = Time.realtimeSinceStartup + 5f;
            while (!flow.CanAcceptChoice && Time.realtimeSinceStartup < end)
                yield return null;
            Assert.IsTrue(flow.Choose(0), "카드 선택 실패");
        }

        IEnumerator Expect(DialogueSituation expected, Action act) => Expect(expected, null, act, null);

        IEnumerator Expect(DialogueSituation expected, string _, Action act, IEnumerator then)
        {
            director.Bubble.Hide();
            lastWarning = null;
            var before = director.LastRequest;
            act();
            if (then != null)
                yield return then;

            // OVERWHELMED는 5초 지속이 필요해 넉넉히
            float end = Time.realtimeSinceStartup + 8f;
            while (director.LastRequest == before && Time.realtimeSinceStartup < end)
                yield return null;
            if (director.LastRequest == before)
            {
                problems.Add($"{expected}: 요청이 나가지 않음");
                report.Add($"{expected}\t(요청 없음)");
                yield break;
            }
            if (director.LastRequest.situation != expected.ToString())
                problems.Add($"{expected}: 다른 상황이 요청됨 {director.LastRequest.situation}");
            yield return WaitResult(expected.ToString(), director.LastRequest, Time.realtimeSinceStartup);
        }

        IEnumerator WaitResult(string expected, DialogueRequest request, float sentAt)
        {
            float end = sentAt + 4f;
            while (!director.Bubble.IsShowing && lastWarning == null && Time.realtimeSinceStartup < end)
                yield return null;
            float seconds = Time.realtimeSinceStartup - sentAt;
            string line = director.Bubble.IsShowing ? director.Bubble.CurrentLine : "(없음) " + lastWarning;
            if (!director.Bubble.IsShowing && !(lastWarning != null && lastWarning.Contains("Cannot connect")))
                problems.Add($"{expected}: 말풍선 없음 {lastWarning}");
            report.Add($"{request?.situation}\t{request?.detail}\t{seconds:0.00}초\t{line}");
            Debug.Log($"[대사 라이브] {request?.situation} ({request?.detail}) {seconds:0.00}초: {line}");
        }

        void DisableWeapons()
        {
            foreach (var weapon in scene.Inventory.Owned)
                weapon.enabled = false;
        }
    }
}
