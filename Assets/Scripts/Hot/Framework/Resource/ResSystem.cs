using Cysharp.Threading.Tasks;
using Game.AOT;
using System;
using System.Collections.Generic;
using UnityEngine;
using YooAsset;

namespace Game.Hot.Framework
{
    /// <summary>
    /// 全局资源管理
    /// 统一异步加载资源、场景切换
    /// </summary>
    public static class ResSystem
    {
        public static ResourcePackage Package => YooAssetBoot.Package;
        //全局常驻资源
        private static readonly AssetGroup _globalGroup = new AssetGroup();
        private static readonly Dictionary<string, SceneHandle> _additiveSceneHandles = new Dictionary<string, SceneHandle>();
        private static SceneHandle _currentMainSceneHandle;

        public static void Init()
        {
            _currentMainSceneHandle = null;
            _additiveSceneHandles.Clear();
        }

        #region 常规字长与二进制文件加载
        /// <summary>
        /// 加载全局常驻资源
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="location"></param>
        /// <returns></returns>
        public static UniTask<T> LoadGlobalAssetAsync<T>(string location) where T : UnityEngine.Object
        {
            return _globalGroup.LoadAssetAsync<T>(location);
        }

        /// <summary>
        /// 加载【常规构建管线】中的二进制/文本文件（如 .bytes / .json 后缀配置表）
        /// 读取数据后立即释放句柄
        /// </summary>
        public static async UniTask<byte[]> LoadByteAssetAsync(string location)
        {
            if(Package == null)
            {
                Debug.LogError("[ResSystem] YooAssetBoot.Package 尚未初始化！");
                return null;
            }

            var handle = Package.LoadAssetAsync<TextAsset>(location);
            await handle;

            byte[] data = null;
            if(handle.Status == EOperationStatus.Succeeded)
            {
                var textAsset = handle.AssetObject as TextAsset;
                data = textAsset?.bytes;
            }
            else
            {
                Debug.LogError($"[ResSystem] 加载二进制资源失败: {location}, Error: {handle.Error}");
            }

            handle.Release();
            return data;
        }

        /// <summary>
        /// 加载【原生构建管线】中的原生文件字节流（需配置 RawFileBuildPipeline）
        /// </summary>
        public static async UniTask<byte[]> LoadRawFileDataAsync(string location)
        {
            if(Package == null)
            {
                Debug.LogError("[ResSystem] YooAssetBoot.Package 尚未初始化！");
                return null;
            }

            var handle = Package.LoadAssetAsync<RawFileObject>(location);
            await handle;

            byte[] data = null;

            if(handle.Status == EOperationStatus.Succeeded)
            {
                var rawFile = handle.GetAssetObject<RawFileObject>();
                data = rawFile.GetBytes();
            }
            else
            {
                Debug.LogError($"[ResSystem] 加载原生文件失败: {location}, Error: {handle.Error}");
            }

            handle.Release();
            return data;
        }
        #endregion

        #region 场景加载与卸载

        public static async UniTask<bool> LoadSceneAsync(
            string location,
            UnityEngine.SceneManagement.LoadSceneMode loadSceneMode,
            Action<float> onProgress = null)
        {
            if(Package == null)
            {
                Debug.LogError("[ResSystem] YooAssetBoot.Package 尚未初始化");
                return false;
            }

            if(loadSceneMode == UnityEngine.SceneManagement.LoadSceneMode.Additive && _additiveSceneHandles.ContainsKey(location))
            {
                Debug.LogWarning($"[ResSystem] 叠加场景已处于加载状态: {location}");
                onProgress?.Invoke(1f);
                return true;
            }

            var handle = Package.LoadSceneAsync(location, loadSceneMode);
            
            while(!handle.IsDone)
            {
                onProgress?.Invoke(handle.Progress);
                await UniTask.Yield();
            }
            onProgress?.Invoke(1f);

            if(handle.Status == EOperationStatus.Succeeded)
            {
                if(loadSceneMode == UnityEngine.SceneManagement.LoadSceneMode.Single)
                {
                    //Single 模式下 Unity 自动销毁旧场景，置空旧句柄与叠加记录
                    _currentMainSceneHandle = handle;
                    _additiveSceneHandles.Clear();
                }
                else
                {
                    _additiveSceneHandles[location] = handle;
                }
                return true;
            }

            Debug.LogError($"[ResSystem] 加载场景失败: {location}, Error: {handle.Error}");
            handle.Release();
            return false;
        }

        public static async UniTask<bool> UnloadAdditiveSceneAsync(string location)
        {
            if(!_additiveSceneHandles.TryGetValue(location, out var handle))
            {
                Debug.LogWarning($"[ResSystem] 尝试卸载未记录的叠加场景: {location}");
                return false;
            }

            _additiveSceneHandles.Remove(location);
            var unloadOp = handle.UnloadSceneAsync();
            await unloadOp;

            if(unloadOp.Status != EOperationStatus.Succeeded)
            {
                Debug.LogError($"[ResSystem] 卸载叠加场景失败: {location}, Error: {unloadOp.Error}");
                return false;
            }
            return true;
        }
        #endregion

        #region 内存回收与生命周期

        public static async UniTask UnloadUnuseAssetAsync()
        {
            if (Package == null) return;
            var operation = Package.UnloadUnusedAssetsAsync();
            await operation;
        }

        public static void Shutdown()
        {
            _globalGroup.ReleaseAll();
            _additiveSceneHandles.Clear();
            _currentMainSceneHandle = null;
        }
        #endregion
    }
}