using System;
using System.Collections.Generic;
using Game.Enemies;
using Game.Pooling;
using UnityEngine;

namespace Game.Weapons
{
    // 화면 안의 무작위 적 자리에 DamageZone을 놓는다. 가장 가까운 적이 아니라 무작위라 근접 스킬이 닿지 않는 곳을 정리한다.
    public class RainWeapon : Weapon<RainWeaponData>
    {
        readonly List<Enemy> visible = new();
        ComponentPool<DamageZone> zonePool;

        public event Action<Vector2, bool> Cast;

        // 범위는 풀 오브젝트라 무기가 대신 전달한다
        public event Action<Vector2> Exploded;

        readonly HashSet<DamageZone> hooked = new(); // 재사용될 때 중복 구독 방지

        public ComponentPool<DamageZone> ZonePool => zonePool;

        protected override void OnInit()
        {
            var root = new GameObject($"[Pool] {Data.zonePrefab.name}").transform;
            zonePool = new ComponentPool<DamageZone>(Data.zonePrefab, root, Data.zonePrewarmCount);
        }

        protected override bool TryStartAttack()
        {
            var view = ViewRect(Camera.main, Origin);

            visible.Clear();
            foreach (var enemy in EnemyRegistry.Active)
                if (enemy != null && enemy.IsAlive && view.Contains(enemy.transform.position))
                    visible.Add(enemy);

            bool picked = visible.Count > 0;
            Vector2 center = picked
                ? visible[UnityEngine.Random.Range(0, visible.Count)].transform.position
                : new Vector2(UnityEngine.Random.Range(view.xMin, view.xMax), UnityEngine.Random.Range(view.yMin, view.yMax)); // 헛방이어도 리듬은 일정

            float explosion = Level >= Data.maxLevel ? Data.explosionDamage : 0f;
            var zone = zonePool.Get(center);
            if (hooked.Add(zone))
                zone.Ended += (exploded, _) =>
                {
                    if (exploded)
                        Exploded?.Invoke(zone.transform.position);
                };
            zone.Begin(Data.GetRadius(Level), Data.GetDuration(Level), Data.GetDamage(Level), zonePool.Release, explosion);
            Cast?.Invoke(center, picked);
            return true;
        }

        public static Rect ViewRect(Camera camera, Vector2 fallback)
        {
            if (camera == null)
                return new Rect(fallback, Vector2.zero);
            float height = camera.orthographicSize * 2f;
            var size = new Vector2(height * camera.aspect, height);
            return new Rect((Vector2)camera.transform.position - size * 0.5f, size);
        }
    }
}
