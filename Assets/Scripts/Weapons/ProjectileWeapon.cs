using System;
using Game.Enemies;
using Game.Player;
using Game.Pooling;
using UnityEngine;

namespace Game.Weapons
{
    /// <summary>투사체형 무기 (매화검기). 가장 가까운 적(없으면 바라보는 방향)으로 투사체를 풀에서 꺼내 쏜다. 사거리 대신 비행 거리로 제한한다.</summary>
    public class ProjectileWeapon : Weapon<ProjectileWeaponData>
    {
        ComponentPool<Projectile> pool;
        PlayerFacing facing;

        /// <summary>(투사체, 조준한 적 — 없으면 null)</summary>
        public event Action<Projectile, Enemy> Fired;

        public ComponentPool<Projectile> Pool => pool;

        protected override void OnInit()
        {
            facing = GetComponent<PlayerFacing>();
            var root = new GameObject($"[Pool] {Data.projectilePrefab.name}").transform;
            pool = new ComponentPool<Projectile>(Data.projectilePrefab, root, Data.prewarmCount);
        }

        protected override bool TryStartAttack()
        {
            var origin = Origin;
            var target = EnemyRegistry.FindNearest(origin, float.PositiveInfinity);

            Vector2 direction;
            if (target != null)
                direction = (Vector2)target.transform.position - origin;
            else
                direction = facing != null ? facing.Direction : PlayerFacing.Initial;
            if (direction == Vector2.zero)
                direction = PlayerFacing.Initial;

            float speed = Data.GetProjectileSpeed(Level);
            // 붙어 있는 적을 지나쳐 생성되면 못 맞히므로 적까지 거리보다 앞으로는 안 나간다
            float forward = target != null ? Mathf.Min(Data.spawnForwardDistance, direction.magnitude) : Data.spawnForwardDistance;
            var projectile = pool.Get(origin + direction.normalized * forward);
            projectile.Launch(direction, speed, Data.GetDamage(Level), Data.maxTravelDistance / speed, Data.GetPierce(Level), pool.Release);
            Fired?.Invoke(projectile, target);
            return true;
        }
    }
}
