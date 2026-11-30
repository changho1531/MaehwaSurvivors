using System.Collections.Generic;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>현재 살아 있는 적 목록. 무기의 타겟 탐색이 씬 전체 검색 없이 이 목록만 본다.</summary>
    public static class EnemyRegistry
    {
        static readonly List<Enemy> active = new();

        public static IReadOnlyList<Enemy> Active => active;

        /// <summary>
        /// 적이 활성화됨 / 비활성화됨 (풀에서 꺼내짐 · 돌아감). 적 1마리의 개별 이벤트(피격 · 사격 등)를 듣고 싶은 쪽(사운드 등)이
        /// 스포너를 몰라도 구독 · 해제할 수 있게 한다. 적은 누가 듣는지 모른다 (Observer).
        /// </summary>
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

        /// <summary>원 안의 살아 있는 적을 result에 담는다. 처치되면 목록에서 빠지므로 범위 공격은 이 복사본을 돌며 때린다.</summary>
        public static void CollectInRadius(Vector2 center, float radius, List<Enemy> result)
        {
            result.Clear();
            foreach (var enemy in active)
                if (enemy != null && enemy.IsAlive && ((Vector2)enemy.transform.position - center).sqrMagnitude <= radius * radius)
                    result.Add(enemy);
        }

        /// <summary>from 기준 maxRange 이내에서 가장 가까운 적. 없으면 null.</summary>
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
