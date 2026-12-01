using System;
using System.Collections.Generic;

namespace Game.Hot.Framework
{

    /// <summary>
    /// 可被对象池化的纯 C# 对象接口
    /// </summary>
    public interface IPoolable
    {
        void OnSpawn();
        void OnDespawn();
    }

    /// <summary>
    /// 纯 C# 泛型对象池
    /// </summary>
    public static class ClassPool
    {
        private interface IInternalPool
        {
            void Clear();
        }

        private class Pool<T> : IInternalPool where T : class, new()
        {
            private readonly Stack<T> _stack = new Stack<T>();
            private readonly int _maxCapacity;

            public Pool (int maxCapacity = 128)
            {
                _maxCapacity = maxCapacity;
            }

            public T Spawn()
            {
                T item = _stack.Count > 0 ? _stack.Pop() : new T();
                if(item is IPoolable poolable)
                {
                    poolable.OnSpawn();
                }
                return item;
            }

            public void Despawn(T item)
            {
                if (item == null) return;
                if(item is IPoolable poolable)
                {
                    poolable.OnDespawn();
                }
                if(_stack.Count < _maxCapacity)
                {
                    _stack.Push(item);
                }
            }

            public void Clear() => _stack.Clear();
        }

        private static readonly Dictionary<Type, IInternalPool> _pools = new Dictionary<Type, IInternalPool>();

        public static T Spawn<T>() where T : class, new()
        {
            var type = typeof(T);
            if(!_pools.TryGetValue(type, out var pool))
            {
                pool = new Pool<T>();
                _pools.Add(type, pool);
            }
            return ((Pool<T>)pool).Spawn();
        }

        public static void Despawn<T>(T item) where T : class, new()
        {
            if(item == null) return;
            if(_pools.TryGetValue(typeof(T), out var pool))
            {
                ((Pool<T>)pool).Despawn(item);
            }
        }

        public static void ClearAll()
        {
            foreach(var kv in _pools)
            {
                kv.Value.Clear();
            }
            _pools.Clear();
        }
    }
}