using System;
using System.Collections.Generic;
using UnityEngine;

namespace TileExplorer.Utilities
{
    /// <summary>
    /// Reusable component object pool preventing runtime Instantiate/Destroy churn.
    /// </summary>
    public sealed class ComponentPool<T> where T : Component
    {
        private readonly T prefab;
        private readonly Transform poolParent;
        private readonly Stack<T> available = new Stack<T>();
        private readonly Action<T> onGet;
        private readonly Action<T> onRelease;

        public int AvailableCount => available.Count;

        public ComponentPool(
            T prefab,
            Transform poolParent = null,
            int prewarmCount = 0,
            Action<T> onGet = null,
            Action<T> onRelease = null)
        {
            this.prefab = prefab != null ? prefab : throw new ArgumentNullException(nameof(prefab));
            this.poolParent = poolParent;
            this.onGet = onGet;
            this.onRelease = onRelease;

            for (int i = 0; i < prewarmCount; i++)
            {
                T instance = CreateInstance();
                Release(instance);
            }
        }

        public T Get(Transform parent = null)
        {
            T instance = available.Count > 0 ? available.Pop() : CreateInstance();
            if (parent != null)
            {
                instance.transform.SetParent(parent, false);
            }

            instance.gameObject.SetActive(true);
            onGet?.Invoke(instance);
            return instance;
        }

        public void Release(T instance)
        {
            if (instance == null)
            {
                return;
            }

            onRelease?.Invoke(instance);
            instance.gameObject.SetActive(false);
            if (poolParent != null)
            {
                instance.transform.SetParent(poolParent, false);
            }

            available.Push(instance);
        }

        private T CreateInstance()
        {
            return UnityEngine.Object.Instantiate(prefab, poolParent);
        }
    }
}
