using System;
using System.Collections.Generic;
using UnityEngine;

namespace ArcherGame.Core
{
    /// <summary>Простой пул компонентов. Get/Release не аллоцируют после прогрева.</summary>
    public sealed class ObjectPool<T> where T : Component
    {
        readonly Func<T> _factory;
        readonly Stack<T> _free;
        readonly Transform _root;

        public int ActiveCount { get; private set; }

        public ObjectPool(string name, Func<T> factory, int prewarm, Transform parent)
        {
            _factory = factory;
            _free = new Stack<T>(Mathf.Max(prewarm, 8));
            var go = new GameObject("Pool_" + name);
            if (parent != null) go.transform.SetParent(parent, false);
            _root = go.transform;
            for (int i = 0; i < prewarm; i++)
            {
                var item = _factory();
                item.gameObject.SetActive(false);
                item.transform.SetParent(_root, false);
                _free.Push(item);
            }
        }

        public T Get()
        {
            T item = null;
            while (_free.Count > 0 && item == null) item = _free.Pop(); // пропускаем уничтоженные
            if (item == null) item = _factory();
            item.gameObject.SetActive(true);
            ActiveCount++;
            return item;
        }

        public void Release(T item)
        {
            if (item == null) return;
            item.gameObject.SetActive(false);
            item.transform.SetParent(_root, false);
            _free.Push(item);
            if (ActiveCount > 0) ActiveCount--;
        }
    }
}
