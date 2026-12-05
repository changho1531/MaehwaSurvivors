using System.Collections.Generic;
using Game.Enemies;
using DG.Tweening;
using Game.Pooling;
using UnityEngine;

namespace Game.Progression
{
    // Enemy.Killed만 구독해 구슬을 만든다 — 적·무기 코드는 XP 시스템을 모른다
    public class XpDropper : MonoBehaviour
    {
        struct PendingDrop
        {
            public float Remaining;
            public Vector3 Position;
            public int Value;
            public Color Color;
        }

        [SerializeField] XpSettings settings;

        readonly List<PendingDrop> pending = new();
        ComponentPool<XpOrb> pool;

        public XpSettings Settings => settings;
        public ComponentPool<XpOrb> Pool => pool;
        public int PendingCount => pending.Count;

        public bool DropsStopped { get; private set; }

        void Awake()
        {
            // 한꺼번에 처치하면 구슬 연출이 수백 개라 트윈 용량을 미리 잡는다
            DOTween.SetTweensCapacity(1000, 100);
            var root = new GameObject("[Pool] XpOrbs").transform;
            // 상한 없음: 구슬은 습득 전까지 사라지지 않는다
            pool = new ComponentPool<XpOrb>(settings.orbPrefab, root, settings.prewarmCount);
        }

        void OnEnable()
        {
            Enemy.Killed += OnEnemyKilled;
        }

        void OnDisable()
        {
            Enemy.Killed -= OnEnemyKilled;
        }

        void OnEnemyKilled(Enemy enemy)
        {
            var data = enemy.Data;
            if (DropsStopped || data == null || data.xpAmount <= 0)
                return;

            // 적은 곧 풀로 돌아가 다른 곳에서 재사용되므로 위치를 지금 기록한다
            pending.Add(new PendingDrop
            {
                Remaining = settings.spawnDelay,
                Position = enemy.transform.position + Vector3.up * settings.spawnOffsetY,
                Value = data.xpAmount,
                Color = data.xpOrbColor
            });
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || pending.Count == 0)
                return;

            for (int i = pending.Count - 1; i >= 0; i--)
            {
                var drop = pending[i];
                drop.Remaining -= dt;
                if (drop.Remaining > 0f)
                {
                    pending[i] = drop;
                    continue;
                }

                SpawnOrb(drop.Position, drop.Value, drop.Color).PlaySpawnPop(settings.spawnPopSeconds);
                pending.RemoveAt(i);
            }
        }

        public XpOrb SpawnOrb(Vector3 position, int value, Color color)
        {
            var orb = pool.Get(position);
            orb.Init(value, color, pool.Release);
            return orb;
        }

        public void StopDropsAndClear()
        {
            DropsStopped = true;
            pending.Clear();
            pool.ReleaseAll();
        }
    }
}
