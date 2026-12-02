using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Game.AOT;
using UnityEngine;
using YooAsset;

namespace Game.Hot.Framework
{
    public static class GameObjectPoolSystem
    {
        private class PrefabPool
        {
            public readonly string Location;
            public AssetHandle handle;
            public GameObject PrefabAsset;
            public readonly Stack<GameObject> InactiveObjects = new Stack<GameObject>();
            public readonly HashSet<GameObject> ActiveObjects = new HashSet<GameObject>();

            public PrefabPool(string location)
            {
                Location = location;
            }
        }

        private static Transform _poolRoot;
        private static readonly Dictionary<string, PrefabPool> _pools = new Dictionary<string, PrefabPool>();
        private static readonly Dictionary<GameObject, string> _instanceToLocation = new Dictionary<GameObject, string>();

        public static void Init()
        {
            var rootGo = new GameObject("[HotfixObjectPoolRoot]");
            Object.DontDestroyOnLoad(rootGo);
            _poolRoot = rootGo.transform;
        }

        /// <summary>
        /// 预热指定数量的预制体实例
        /// </summary>
        public static async UniTask PreloadAsync(string location, int count)
        {
            var pool = await GetOrCreatePoolAsync(location);
            if (pool == null) return; 

            for(int i = 0; i < count; i++)
            {
                var go = Object.Instantiate(pool.PrefabAsset, _poolRoot);
                go.SetActive(false);
                pool.InactiveObjects.Push(go);
                _instanceToLocation[go] = location;
            }
        }

        /// <summary>
        /// 异步从对象池去除 GameObject 实例
        /// </summary>
        public static async UniTask<GameObject> SpawnAsync(string location, Transform parent = null)
        {
            var pool = await GetOrCreatePoolAsync(location);
            if(pool == null || _poolRoot == null) return null;

            GameObject go = null;
            while(pool.InactiveObjects.Count > 0)
            {
                go = pool.InactiveObjects.Pop();
                if (go != null) break;
            }

            if(go == null)
            {
                go = Object.Instantiate(pool.PrefabAsset, parent);
                _instanceToLocation[go] = location;
            }
            else
            {
                go.transform.SetParent(parent, false);
            }

            go.SetActive(true);
            pool.ActiveObjects.Add(go);

            //触发预制体上实现 IPoolable 的组件初始化
            var poolables = go.GetComponents<IPoolable>();
            for(int i=0; i < poolables.Length; i++)
            {
                poolables[i].OnSpawn();
            }

            return go;
        }

        /// <summary>
        /// 回收GameObject实例到对象池 无需穿location 自动识别归属池
        /// </summary>
        /// <param name="go"></param>
        public static void Despawn(GameObject go)
        {
            if(go == null) return;

            if(!_instanceToLocation.TryGetValue(go, out var location) || 
                !_pools.TryGetValue(location, out var pool))
            {
                //非对象池创建的物体直接销毁兜底
                Object.Destroy(go);
                return;
            }

            if(!pool.ActiveObjects.Remove(go))
            {
                //防止同一帧回收同一个物体
                return;
            }

            var poolable = go.GetComponents<IPoolable>();
            for(int i = 0; i < poolable.Length; i++ )
            {
                poolable[i].OnDespawn();
            }

            go.SetActive(false);
            if(_poolRoot!=null)
            {
                go.transform.SetParent(_poolRoot, false);
            }
            pool.InactiveObjects.Push(go);
        }

        /// <summary>
        /// 清理指定路径的对象池并释放其 YooAsset 句柄 （清理关卡怪物/特效池）
        /// </summary>
        /// <param name="location"></param>
        public static void ClearPool(string location)
        {
            if(!_pools.TryGetValue(location, out var pool)) return;

            foreach(var go in pool.ActiveObjects)
            {
                if (go != null)
                {
                    _instanceToLocation.Remove(go);
                    Object.Destroy(go);
                }
            }
            pool.ActiveObjects.Clear();

            while(pool.InactiveObjects.Count > 0)
            {
                var go = pool.InactiveObjects.Pop();
                if(go != null)
                {
                    _instanceToLocation.Remove(go);
                    Object.Destroy(go);
                }
            }

            pool.handle?.Release();
            pool.handle = null;
            pool.PrefabAsset = null;
            _pools.Remove(location);
        }

        public static void Shutdown()
        {
            var keys = new List<string>(_pools.Keys);
            for(int i = 0; i < keys.Count; i++)
            {
                ClearPool(keys[i]);
            }

            _pools.Clear();
            _instanceToLocation.Clear();

            if(_poolRoot != null)
            {
                Object.Destroy(_poolRoot);
                _poolRoot = null;
            }
        }




        private static async UniTask<PrefabPool> GetOrCreatePoolAsync(string location)
        {
            if(_pools.TryGetValue(location, out var existing))
            {
                //等待正在进行中的首次加载 防止并发同时加载同一路径
                while(existing.PrefabAsset == null && existing.handle != null && !existing.handle.IsDone)
                {
                    await UniTask.Yield();
                }

                return existing.PrefabAsset != null ? existing : null;
            }

            var package = YooAssetBoot.Package;
            if(package == null)
            {
                Debug.LogError("[GameObjectPoolSystem] YooAssetBoot.Package 尚未初始化！");
                return null;
            }

            var pool = new PrefabPool(location);
            _pools.Add(location, pool);

            var handle = package.LoadAssetAsync<GameObject>(location);
            pool.handle = handle;
            await handle;

            // 加载途中被 ClearPool 或 Shutdown 释放
            if (!handle.IsValid)
            {
                // 只有当字典里存的依然是当前这个废弃 pool 时才移除，避免误删期间新建的同名池
                if (_pools.TryGetValue(location, out var currentPool) && currentPool == pool)
                {
                    _pools.Remove(location);
                }
                return null;
            }
            if (handle.Status != EOperationStatus.Succeeded)
            {
                Debug.LogError($"[GameObjectPoolSystem] 加载预制体失败: {location}, Error: {handle.Error}");
                handle.Release();
                _pools.Remove(location);
                return null;
            }

            pool.PrefabAsset = handle.AssetObject as GameObject;
            return pool;
        }
    }
}