using System.Collections;
using System.Collections.Generic;
using Game.Audio;
using Game.Core;
using Game.Enemies.Boss;
using Game.Player;
using Game.Pooling;
using Game.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests.PlayMode
{
    /// <summary>
    /// [7-L] 사운드: 가짜 출력으로 바꿔 "이벤트 → 어떤 소리가 실제로 나갔나"를 확인한다.
    /// 처치 · 피격 간격 · 레벨업 · 카드 · 보스 등장(BGM 전환) · 혈풍선 반복 · 일시정지 중 전투 소리 차단 · 성장 완료 · 결과 소리.
    /// </summary>
    public class SoundTests
    {
        class FakeOutput : ISoundOutput
        {
            public readonly List<SoundId> Played = new();
            public readonly List<SoundId> Loops = new();
            public readonly List<int> Stopped = new();
            int next;

            public int Play(SoundId id, AudioClip clip, SoundCategory category, float volume, float pitch, bool loop)
            {
                (loop ? Loops : Played).Add(id);
                return next++;
            }

            public void Stop(int handle) => Stopped.Add(handle);
            public void StopAll(bool keepUi) { }
            public int Count(SoundId id) => Played.FindAll(p => p == id).Count;
        }

        readonly InGameScene scene = new();
        FakeOutput fake;
        AudioManager audio;
        BossSpawner bossSpawner;
        Game.Enemies.Enemy boss;

        [UnitySetUp]
        public IEnumerator Load()
        {
            yield return scene.Load();
            scene.StopSpawningAndClear();
            scene.Weapon.enabled = false; // 매화검기 발사 · 적 피격 소리가 섞이지 않게
            audio = AudioManager.Current;
            Assert.IsNotNull(audio, "GameBootstrap이 AudioManager를 만들지 않았다");
            fake = new FakeOutput();
            audio.Output = fake;
            bossSpawner = Object.FindFirstObjectByType<BossSpawner>();
        }

        [UnityTearDown]
        public IEnumerator Restore()
        {
            if (audio != null)
                audio.Output = null;
            Time.timeScale = 1f;
            PrefabPools.ReleaseAll();
            if (boss != null)
                Object.Destroy(boss.gameObject);
            boss = null;
            yield return null;
        }

        static IEnumerator WaitRealtime(float seconds)
        {
            float end = Time.unscaledTime + seconds;
            while (Time.unscaledTime < end)
                yield return null;
        }

        [UnityTest]
        public IEnumerator A1_플레이_시작하면_일반곡()
        {
            yield return null;
            Assert.AreEqual(BgmTrack.Normal, audio.Music.Current);
        }

        [UnityTest]
        public IEnumerator A2_적_처치하면_피격과_처치_소리()
        {
            var enemy = scene.SpawnAt(new Vector2(3f, 0f), chase: false);
            yield return null;
            enemy.TakeDamage(99999f);
            Assert.AreEqual(1, fake.Count(SoundId.Enemy_Hit));
            Assert.AreEqual(1, fake.Count(SoundId.Enemy_Die));
        }

        [UnityTest]
        public IEnumerator A3_매_프레임_피격돼도_피격음은_간격마다_한_번()
        {
            var health = scene.Player.GetComponent<PlayerHealth>();
            int frames = 0;
            float end = Time.unscaledTime + 0.6f;
            while (Time.unscaledTime < end)
            {
                health.TakeDamage(0.001f);
                frames++;
                yield return null;
            }
            int hurts = fake.Count(SoundId.Player_Hurt);
            Assert.That(hurts, Is.InRange(2, 3), $"0.6초 / 간격 0.25초 (프레임 {frames})");
            Assert.Less(hurts, frames);
        }

        [UnityTest]
        public IEnumerator A4_레벨업_카드_등장_선택_소리()
        {
            scene.Level.AddXp(scene.Level.RequiredXp);
            Assert.AreEqual(GameState.LevelUp, GameManager.Current.CurrentState);
            Assert.AreEqual(1, fake.Count(SoundId.LevelUp));
            yield return WaitRealtime(0.4f); // 입력 잠금 · 차례 등장
            Assert.AreEqual(2, fake.Count(SoundId.Card_Appear), "카드 2장 = 등장 소리 2번");
            Assert.IsTrue(scene.LevelUpFlow.Choose(0));
            Assert.AreEqual(1, fake.Count(SoundId.Card_Select));
        }

        [UnityTest]
        public IEnumerator A5_보스_등장하면_등장_소리와_보스곡()
        {
            boss = bossSpawner.SpawnBoss();
            yield return null;
            Assert.AreEqual(1, fake.Count(SoundId.Boss_Appear));
            Assert.AreEqual(BgmTrack.Boss, audio.Music.Current);
        }

        [UnityTest]
        public IEnumerator A6_혈풍선은_회전하는_동안만_반복_재생()
        {
            boss = bossSpawner.SpawnBoss();
            var behaviour = boss.GetComponent<BossBehaviour>();
            var p = (Vector2)scene.Player.transform.position + new Vector2(2.5f, 0f);
            boss.transform.position = p;
            boss.GetComponent<Rigidbody2D>().position = p;
            BossPattern whirl = null;
            foreach (var pattern in behaviour.Patterns)
                if (pattern.Data is WhirlwindPatternData)
                    whirl = pattern;
            Assert.IsNotNull(whirl);
            var health = scene.Player.GetComponent<PlayerHealth>();
            health.IncomingDamageMultiplier = 0f; // 회전 피해로 죽어 게임 오버가 되지 않게

            bool executed = false, ended = false;
            behaviour.PatternExecuted += x => executed |= x == whirl;
            behaviour.PatternActionEnded += x => ended |= x == whirl;
            behaviour.RequestPattern(whirl);

            float timeout = Time.unscaledTime + 10f;
            while (!executed && Time.unscaledTime < timeout)
                yield return new WaitForFixedUpdate();
            Assert.IsTrue(executed, "혈풍선 실행 시작");
            Assert.AreEqual(1, fake.Loops.FindAll(x => x == SoundId.Boss_Spin).Count);
            Assert.AreEqual(0, fake.Stopped.Count);
            Assert.GreaterOrEqual(fake.Count(SoundId.Boss_Telegraph), 1, "경고 소리");

            while (!ended && Time.unscaledTime < timeout)
                yield return new WaitForFixedUpdate();
            Assert.IsTrue(ended);
            Assert.IsTrue(whirl == behaviour.Current, "회전이 끝나도 어지러움 동안 패턴은 진행 중");
            Assert.AreEqual(1, fake.Stopped.Count, "회전이 멈추면 반복 소리도 멈춘다");
        }

        [UnityTest]
        public IEnumerator A7_일시정지_중에는_전투_소리가_나지_않고_UI_소리만()
        {
            Assert.IsTrue(GameManager.TryChangeState(GameState.Pause));
            yield return null;
            Assert.AreEqual(1, fake.Count(SoundId.UI_Pause));
            Assert.IsTrue(AudioListener.pause, "BGM · 전투 소리는 그 자리에서 멈춤");
            Assert.IsFalse(audio.Play(SoundId.Enemy_Die), "일시정지 중 전투 소리 차단");
            Assert.IsTrue(audio.Play(SoundId.UI_Click), "UI 소리는 난다");

            Assert.IsTrue(GameManager.Current.StateMachine.TryResume());
            yield return null;
            Assert.AreEqual(1, fake.Count(SoundId.UI_Resume));
            Assert.IsFalse(AudioListener.pause);
            Assert.IsTrue(audio.Play(SoundId.Enemy_Die));
        }

        [UnityTest]
        public IEnumerator A8_성장_완료_프레임에는_Lv3_소리_대신_성장_완료만()
        {
            var inventory = scene.Inventory;
            var catalog = inventory.Catalog.weapons;
            // 마지막 무기 하나만 남기고 전부 최대 레벨
            for (int i = 0; i < catalog.Count; i++)
                while (inventory.GetLevel(catalog[i]) < catalog[i].maxLevel - (i == catalog.Count - 1 ? 1 : 0))
                    inventory.Apply(catalog[i]);
            yield return null;
            Assert.IsFalse(inventory.AllMaxed);
            Assert.AreEqual(1, fake.Count(SoundId.Skill_Max), "같은 프레임의 여러 Lv3는 한 번");
            fake.Played.Clear();

            inventory.Apply(catalog[catalog.Count - 1]);
            yield return null;
            Assert.IsTrue(inventory.AllMaxed);
            Assert.AreEqual(1, fake.Count(SoundId.Growth_Complete));
            Assert.AreEqual(0, fake.Count(SoundId.Skill_Max));
        }

        [UnityTest]
        public IEnumerator A9_게임오버_뒤_페이드가_끝나면_결과_소리()
        {
            var health = scene.Player.GetComponent<PlayerHealth>();
            health.TakeDamage(99999f);
            Assert.AreEqual(GameState.GameOver, GameManager.Current.CurrentState);
            Assert.AreEqual(1, fake.Count(SoundId.Player_Death));
            Assert.AreEqual(BgmTrack.None, audio.Music.Current, "BGM 페이드아웃");
            Assert.AreEqual(0, fake.Count(SoundId.Result_GameOver), "페이드 중에는 아직");
            Assert.IsFalse(audio.Play(SoundId.Enemy_Die), "게임 오버 뒤 전투 소리 없음");
            yield return WaitRealtime(audio.Library.bgmFadeOutSeconds + 0.2f);
            Assert.AreEqual(1, fake.Count(SoundId.Result_GameOver));
        }
    }
}
