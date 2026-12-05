using System.Collections;
using Game.Enemies;
using Game.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests.PlayMode
{
    /// <summary>매화검기 Lv1로 제자리에서 2분 시점 화면 안 적 수를 측정한다. 무적 + 자석 끄기로 조건이 바뀌지 않게 한다.</summary>
    public class SpawnBalanceTests
    {
        const float MeasureAt = 120f;
        const int Target = 35;
        const int Tolerance = 8; // 무작위 스폰 편차 허용
        const float Speed = 4f; // 게임 시간 가속

        readonly InGameScene scene = new();

        [UnityTearDown]
        public IEnumerator Restore()
        {
            Time.timeScale = 1f;
            yield return null;
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator EnemiesOnScreenAtTwoMinutes_IsAboutOneFifthOfScreen()
        {
            yield return scene.Load();
            Object.FindFirstObjectByType<PlayerHealth>().Invincible = true;
            scene.Magnet.enabled = false; // 레벨업(무기 강화)이 일어나지 않게
            Time.timeScale = Speed;

            int samples = 0;
            float nextLog = 30f;
            while (scene.Spawner.Elapsed < MeasureAt)
            {
                if (scene.Spawner.Elapsed >= nextLog)
                {
                    Debug.Log($"[SpawnBalance] {nextLog:F0}s 화면 안 {CountOnScreen()} / 활성 {EnemyRegistry.Active.Count} / 간격 {scene.Spawner.CurrentInterval:F2}s");
                    nextLog += 30f;
                }
                samples++;
                yield return null;
            }

            int onScreen = CountOnScreen();
            Debug.Log($"[SpawnBalance] {MeasureAt:F0}s 화면 안 {onScreen} (목표 약 {Target}) / 활성 {EnemyRegistry.Active.Count} / 간격 {scene.Spawner.CurrentInterval:F2}s / 프레임 {samples}");
            Assert.AreEqual(1, scene.Inventory.Owned.Count, "무기 Lv1 하나로 측정");
            Assert.AreEqual(1, scene.Weapon.Level);
            Assert.That(onScreen, Is.InRange(Target - Tolerance, Target + Tolerance), "2분 시점 화면의 약 1/5이 적");
        }

        int CountOnScreen()
        {
            int count = 0;
            foreach (var enemy in EnemyRegistry.Active)
            {
                var v = scene.Camera.WorldToViewportPoint(enemy.transform.position);
                if (v.x is >= 0f and <= 1f && v.y is >= 0f and <= 1f)
                    count++;
            }
            return count;
        }
    }
}
