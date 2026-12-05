using System.Collections;
using Game.Core;
using Game.Enemies;
using Game.Player;
using Game.Progression;
using Game.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Tests.PlayMode
{
    public class InGameScene
    {
        public PlayerMovement Player { get; private set; }
        public EnemySpawner Spawner { get; private set; }
        public ProjectileWeapon Weapon { get; private set; }
        public Camera Camera { get; private set; }

        public XpDropper XpDropper { get; private set; }
        public PlayerMagnet Magnet { get; private set; }
        public PlayerLevel Level { get; private set; }
        public LevelUpFlow LevelUpFlow { get; private set; }
        public WeaponInventory Inventory { get; private set; }
        public PlayerFacing Facing { get; private set; }

        public IEnumerator Load()
        {
            // 이전 테스트가 LevelUp 등에서 끝났을 수 있어 씬 간 유지되는 GameManager를 버리고 시간을 되돌린다
            var manager = Object.FindFirstObjectByType<GameManager>();
            if (manager != null)
                Object.Destroy(manager.gameObject);
            Time.timeScale = 1f;

            yield return SceneManager.LoadSceneAsync(SceneNames.InGame, LoadSceneMode.Single);
            yield return null;

            Player = Object.FindFirstObjectByType<PlayerMovement>();
            Spawner = Object.FindFirstObjectByType<EnemySpawner>();
            Weapon = Object.FindFirstObjectByType<ProjectileWeapon>();
            XpDropper = Object.FindFirstObjectByType<XpDropper>();
            Magnet = Object.FindFirstObjectByType<PlayerMagnet>();
            Level = Object.FindFirstObjectByType<PlayerLevel>();
            LevelUpFlow = Object.FindFirstObjectByType<LevelUpFlow>();
            Inventory = Object.FindFirstObjectByType<WeaponInventory>();
            Facing = Object.FindFirstObjectByType<PlayerFacing>();
            Camera = Camera.main;

            Assert.IsNotNull(Player, "InGame 씬에 PlayerMovement가 없다");
        }

        public void StopSpawningAndClear()
        {
            if (Spawner == null)
                return;
            Spawner.enabled = false;
            Spawner.ReleaseAll();
        }

        public Enemy ArcherPrefab
        {
            get
            {
                Assert.IsNotNull(Spawner.Waves, "스포너에 WaveDirector가 없다");
                var prefabs = new System.Collections.Generic.List<Enemy>();
                Spawner.Waves.Table.CollectPrefabs(prefabs);
                foreach (var prefab in prefabs)
                    if (prefab.GetComponent<ArcherBehaviour>() != null)
                        return prefab;
                Assert.Fail("웨이브 표에 궁수가 없다");
                return null;
            }
        }

        // chase=false면 제자리 고정, prefab이 없으면 기본 적
        public Enemy SpawnAt(Vector2 offset, bool chase, Enemy prefab = null)
        {
            prefab ??= Spawner.BasePrefab;
            var enemy = Spawner.Spawn(prefab);
            Assert.IsNotNull(enemy);
            var position = (Vector2)Player.transform.position + offset;
            enemy.transform.position = position;
            enemy.GetComponent<Rigidbody2D>().position = position;
            enemy.Init(chase ? Player.transform : null, Spawner.PoolOf(prefab).Release);
            return enemy;
        }
    }

    static class ListExtensions
    {
        public static T[] ToArrayCopy<T>(this System.Collections.Generic.IReadOnlyList<T> list)
        {
            var copy = new T[list.Count];
            for (int i = 0; i < list.Count; i++)
                copy[i] = list[i];
            return copy;
        }
    }
}
