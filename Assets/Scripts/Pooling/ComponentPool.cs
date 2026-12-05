using System.Collections.Generic;
using UnityEngine;

namespace Game.Pooling
{
    // [Object Pool] 초당 수십 개씩 생기고 사라지는 적·투사체·구슬을 Instantiate/Destroy하면 GC로 프레임이 튀므로, 꺼 두었다가 다시 켜서 쓴다
    public class ComponentPool<T> where T : Component
    {
        readonly T prefab;
        readonly Transform parent;
        readonly int maxActive;
        readonly Stack<T> inactive = new();
        readonly HashSet<T> active = new();
        readonly List<T> releaseBuffer = new();

        public int CountActive => active.Count;
        public int CountInactive => inactive.Count;

        public int TotalCreated { get; private set; }

        public ComponentPool(T prefab, Transform parent, int prewarmCount = 0, int maxActive = 0)
        {
            this.prefab = prefab;
            this.parent = parent;
            this.maxActive = maxActive;

            for (int i = 0; i < prewarmCount; i++)
                inactive.Push(Create());
        }

        public bool IsActive(T item) => active.Contains(item);

        public bool TryGet(Vector3 position, out T item)
        {
            if (maxActive > 0 && active.Count >= maxActive)
            {
                item = null;
                return false;
            }

            item = inactive.Count > 0 ? inactive.Pop() : Create();
            item.transform.SetPositionAndRotation(position, Quaternion.identity);
            active.Add(item);
            item.gameObject.SetActive(true);
            return true;
        }

        public T Get(Vector3 position)
        {
            TryGet(position, out var item);
            return item;
        }

        public void Release(T item)
        {
            // 이중 반환·파괴된 오브젝트 무시
            if (item == null || !active.Remove(item))
                return;

            item.gameObject.SetActive(false);
            inactive.Push(item);
        }

        public void ReleaseAll()
        {
            releaseBuffer.Clear();
            releaseBuffer.AddRange(active);
            foreach (var item in releaseBuffer)
                Release(item);
            releaseBuffer.Clear();
        }

        T Create()
        {
            var item = Object.Instantiate(prefab, parent);
            item.gameObject.SetActive(false);
            TotalCreated++;
            return item;
        }
    }
}
