using System;
using System.Collections;
using System.Collections.Generic;
using Game.Core;
using Game.Dialogue;
using Game.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Game.Tests.PlayMode
{
    /// <summary>
    /// [13절] AI 대사 (서버 없이 가짜 클라이언트로): 시작 대사 요청 내용, 성공 시 말풍선 · 표시 시간 후 사라짐,
    /// 실패 시 화면 표시 없음, 체력 위험 재감지, 게임 오버 뒤 온 응답은 버림, 꺼짐 스위치.
    /// </summary>
    public class DialogueTests
    {
        class FakeClient : IDialogueClient
        {
            public readonly List<DialogueRequest> Requests = new();
            public readonly List<Action<DialogueResult>> Pending = new();
            public Func<DialogueRequest, DialogueResult?> Reply = _ => DialogueResult.Ok("흡, 침착하자.");

            public void Send(DialogueRequest request, Action<DialogueResult> done)
            {
                Requests.Add(request);
                var result = Reply(request);
                if (result.HasValue)
                    done(result.Value);
                else
                    Pending.Add(done); // 응답 지연
            }
        }

        readonly InGameScene scene = new();
        FakeClient fake;
        DialogueDirector director;
        PlayerHealth health;
        DialogueSettings settings;

        [UnitySetUp]
        public IEnumerator Load()
        {
            fake = new FakeClient();
            DialogueDirector.ClientOverride = fake;
            yield return scene.Load();
            scene.StopSpawningAndClear();
            director = Object.FindFirstObjectByType<DialogueDirector>();
            health = scene.Player.GetComponent<PlayerHealth>();
            Assert.IsNotNull(director, "InGame 씬에 DialogueDirector가 없다");
        }

        [UnityTearDown]
        public IEnumerator Restore()
        {
            DialogueDirector.ClientOverride = null;
            if (settings != null)
                Object.Destroy(settings);
            Time.timeScale = 1f;
            yield return null;
        }

        // 원본 에셋을 건드리지 않게 복사본으로 간격을 없앤다
        void UseQuickSettings(float bubbleSeconds = 4f)
        {
            settings = Object.Instantiate(director.Settings);
            settings.minIntervalSeconds = 0f;
            settings.bubbleMinSeconds = settings.bubbleMaxSeconds = bubbleSeconds;
            director.Configure(settings);
        }

        [UnityTest]
        public IEnumerator D1_RunStart_RequestCarriesGameState_BubbleShows()
        {
            yield return null;
            Assert.AreEqual(1, fake.Requests.Count, "시작 직후 RUN_START 1건");
            var request = fake.Requests[0];
            Assert.AreEqual("RUN_START", request.situation);
            Assert.AreEqual(director.RunId, request.runId);
            Assert.AreEqual("player", request.speaker);
            Assert.AreEqual(100, request.hpPercent);
            Assert.AreEqual(scene.Inventory.Owned.Count, request.skills.Count, "보유 스킬이 담긴다");
            Assert.AreEqual(1, request.skills[0].level);

            Assert.IsTrue(director.Bubble.IsShowing);
            Assert.AreEqual("흡, 침착하자.", director.Bubble.CurrentLine);
            Assert.AreEqual("흡, 침착하자.", director.LastLine, "시연 창에 보여 줄 마지막 응답");
            Assert.AreEqual(director.Bubble.transform.parent, scene.Player.transform, "말풍선은 주인공 자식 (따라다님)");
        }

        [UnityTest]
        public IEnumerator D2_Bubble_HidesAfterDuration_GameTime()
        {
            UseQuickSettings(bubbleSeconds: 0.3f);
            health.TakeDamage(health.MaxHp * 0.8f);
            yield return null;
            Assert.IsTrue(director.Bubble.IsShowing);

            Time.timeScale = 0f;
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.IsTrue(director.Bubble.IsShowing, "일시정지 중에는 말풍선 시간도 멈춤");

            Time.timeScale = 1f;
            yield return new WaitForSeconds(0.5f);
            Assert.IsFalse(director.Bubble.IsShowing);
        }

        [UnityTest]
        public IEnumerator D3_Failure_NoBubble()
        {
            UseQuickSettings();
            director.Bubble.Hide();
            fake.Reply = _ => DialogueResult.Fail("연결 실패 (테스트)");
            LogAssert.ignoreFailingMessages = true; // 에디터 콘솔 경고는 의도된 것
            health.TakeDamage(health.MaxHp * 0.8f);
            yield return null;
            LogAssert.ignoreFailingMessages = false;
            Assert.AreEqual("LOW_HP", fake.Requests[^1].situation);
            Assert.IsFalse(director.Bubble.IsShowing, "실패하면 화면에 아무것도 없다 (규칙 7)");
            Assert.AreEqual("연결 실패 (테스트)", director.LastError, "실패 이유는 시연 창에서 볼 수 있다");
        }

        [UnityTest]
        public IEnumerator D4_LowHp_OncePerDrop_RearmsAfterRecover()
        {
            UseQuickSettings();
            int before = fake.Requests.Count;
            health.TakeDamage(health.MaxHp * 0.75f);
            yield return null;
            health.TakeDamage(1f);
            yield return null;
            Assert.AreEqual(before + 1, fake.Requests.Count, "30% 아래에 머무는 동안은 1회");

            health.Heal(health.MaxHp);
            yield return null;
            health.TakeDamage(health.MaxHp * 0.75f);
            yield return null;
            Assert.AreEqual(before + 2, fake.Requests.Count, "회복 후 다시 떨어지면 다시 1회");
            Assert.AreEqual("LOW_HP", fake.Requests[^1].situation);
        }

        [UnityTest]
        public IEnumerator D5_ResponseAfterGameOver_Discarded()
        {
            UseQuickSettings();
            director.Bubble.Hide();
            fake.Reply = _ => null; // 응답 지연
            health.TakeDamage(health.MaxHp * 0.75f);
            yield return null;
            Assert.AreEqual(1, fake.Pending.Count);

            health.TakeDamage(health.MaxHp);
            yield return null;
            Assert.IsTrue(GameManager.IsIn(GameState.GameOver));
            fake.Pending[0](DialogueResult.Ok("늦은 대사"));
            Assert.IsFalse(director.Bubble.IsShowing, "결과 화면에서는 말풍선 없음");
        }

        [UnityTest]
        public IEnumerator D7_EliteSeen_WhileOtherPending_SaidLaterNotLost()
        {
            UseQuickSettings();
            fake.Reply = _ => null; // 응답 지연
            health.TakeDamage(health.MaxHp * 0.75f);
            yield return null;
            Assert.AreEqual(1, fake.Pending.Count);

            var prefabs = new List<Game.Enemies.Enemy>();
            scene.Spawner.Waves.Table.CollectPrefabs(prefabs);
            var sorcerer = prefabs.Find(p => p.GetComponent<Game.Enemies.SorcererBehaviour>() != null);
            int before = fake.Requests.Count;
            scene.SpawnAt(new Vector2(3f, 1f), false, sorcerer);
            yield return null;
            yield return null;
            Assert.AreEqual(before, fake.Requests.Count, "응답을 기다리는 동안은 요청 없음 (규칙 3)");

            fake.Pending[0](DialogueResult.Ok("숨이 차오."));
            yield return null;
            yield return null;
            Assert.AreEqual("ELITE_SEEN", fake.Requests[^1].situation, "밀렸던 첫 조우는 화면 안에 있으면 다음 기회에 말한다");
            Game.Pooling.PrefabPools.ReleaseAll();
        }

        [UnityTest]
        public IEnumerator D8_Overwhelmed_WhileOtherPending_SaidLaterNotLost()
        {
            UseQuickSettings();
            settings.overwhelmedCount = 3;
            settings.overwhelmedSeconds = 0.1f;
            fake.Reply = _ => null; // 응답 지연
            health.TakeDamage(health.MaxHp * 0.75f);
            yield return null;
            Assert.AreEqual(1, fake.Pending.Count);

            int before = fake.Requests.Count;
            for (int i = 0; i < 3; i++)
                scene.SpawnAt(new Vector2(3f, i - 1f), false); // 화면 안, 몸에는 안 닿게
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(before, fake.Requests.Count, "응답을 기다리는 동안은 요청 없음");

            fake.Pending[0](DialogueResult.Ok("숨이 차오."));
            yield return null;
            yield return null;
            Assert.AreEqual("OVERWHELMED", fake.Requests[^1].situation, "밀렸던 압도 대사는 상태가 이어지면 다음 기회에 말한다");
            Game.Pooling.PrefabPools.ReleaseAll();
        }

        [UnityTest]
        public IEnumerator D6_Disabled_NoRequests()
        {
            UseQuickSettings();
            settings.enabled = false;
            int before = fake.Requests.Count;
            health.TakeDamage(health.MaxHp * 0.8f);
            yield return null;
            Assert.AreEqual(before, fake.Requests.Count, "꺼져 있으면 감지도 요청도 안 함 (규칙 9)");
        }
    }
}
