using System.Collections.Generic;
using UnityEngine;

namespace Game.Enemies
{
    // 타겟 탐색이 씬 전체 검색 없이 이 목록만 본다
    public static class EnemyRegistry
    {
        static readonly List<Enemy> active = new();

        public static IReadOnlyList<Enemy> Active => active;

        // 사운드 등이 스포너를 몰라도 적 개체 이벤트를 구독·해제할 수 있게
        public static event System.Action<Enemy> Added;
        public static event System.Action<Enemy> Removed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Clear();
            Added = null;
            Removed = null;
        }

        public static void Clear()
        {
            active.Clear();
        }

        public static void Register(Enemy enemy)
        {
            if (active.Contains(enemy))
                return;
            active.Add(enemy);
            Added?.Invoke(enemy);
        }

        public static void Unregister(Enemy enemy)
        {
            if (active.Remove(enemy))
                Removed?.Invoke(enemy);
        }

        // 처치되면 목록에서 빠지므로 범위 공격은 이 복사본을 돌며 때린다
        public static void CollectInRadius(Vector2 center, float radius, List<Enemy> result)
        {
            result.Clear();
            foreach (var enemy in active)
                if (enemy != null && enemy.IsAlive && ((Vector2)enemy.transform.position - center).sqrMagnitude <= radius * radius)
                    result.Add(enemy);
        }

        public static Enemy FindNearest(Vector2 from, float maxRange)
        {
            Enemy nearest = null;
            float bestSqr = maxRange * maxRange;

            foreach (var enemy in active)
            {
                if (enemy == null || !enemy.IsAlive)
                    continue;

                float sqr = ((Vector2)enemy.transform.position - from).sqrMagnitude;
                if (sqr <= bestSqr)
                {
                    bestSqr = sqr;
                    nearest = enemy;
                }
            }

            return nearest;
        }
    }
}
