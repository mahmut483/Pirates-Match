using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Match3.Gameplay.Board
{
    // Kısa ömürlü tahta objelerinin havuzu. İşi biten obje kendini kapatır; kapalı obje
    // boştadır ve yeniden verilir. Get() kapalı döner: önce yerleştirilir, sonra açılır.
    public sealed class ComponentPool<T> where T : Component
    {
        private readonly T prefab;
        private readonly Transform parent;
        private readonly Action<T> created;
        private readonly List<T> items = new();

        public ComponentPool(T prefab, Transform parent, int prewarm, Action<T> created = null)
        {
            this.prefab = prefab;
            this.parent = parent;
            this.created = created;

            for (int i = 0; i < prewarm; i++) Create();
        }

        public int ActiveCount
        {
            get
            {
                int count = 0;

                foreach (T item in items)
                {
                    if (item.gameObject.activeSelf) count++;
                }

                return count;
            }
        }

        public T Get()
        {
            foreach (T item in items)
            {
                if (!item.gameObject.activeSelf) return item;
            }

            return Create();
        }

        // Kopya açık doğar: Awake'i çalışsın, sonra kapanıp sırasını beklesin.
        private T Create()
        {
            T item = Object.Instantiate(prefab, parent);

            created?.Invoke(item);
            item.gameObject.SetActive(false);
            items.Add(item);

            return item;
        }
    }
}
