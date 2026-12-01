using System;
using System.Collections.Generic;
using UnityEngine;
using YooAsset;
using Game.AOT;
using Cysharp.Threading.Tasks;


namespace Game.Hot.Framework
{
    /// <summary>
    /// 资源句柄托管组 绑定宿主生命周期 批量释放
    /// </summary>
    public class AssetGroup
    {
        private readonly List<AssetHandle> _handles = new List<AssetHandle>();

        public async UniTask<T> LoadAssetAsync<T>(string location) where T : UnityEngine.Object
        {
            var package = YooAssetBoot.Package;
            if(package == null)
            {
                Debug.LogError("[AssetGroup] YooAssetBoot.Package 尚未初始化！");
                return null;
            }

            var handle = package.LoadAssetAsync<T>(location);
            await handle;

            if(handle.Status == EOperationStatus.Succeeded)
            {
                _handles.Add(handle);
                return handle.AssetObject as T;
            }

            Debug.LogError($"[AssetGroup] 加载资源失败：{location}，Error：{handle.Error}");
            handle.Release();
            return null;
        }

        public void ReleaseAll()
        {
            for(int i=0;i< _handles.Count; i++)
            {
                _handles[i]?.Release();
            }
            _handles.Clear();
        }
    }
}