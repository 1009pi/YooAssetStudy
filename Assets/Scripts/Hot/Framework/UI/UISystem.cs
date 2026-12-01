using Cysharp.Threading.Tasks;
using Game.AOT;
using JetBrains.Annotations;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using YooAsset;
using static UnityEngine.Rendering.VirtualTexturing.Debugging;

namespace Game.Hot.Framework
{
    /// <summary>
    /// 全局UI管理器
    /// </summary>
    public static class UISystem
    {
        private static Transform _uiRoot;
        private static readonly Dictionary<UILayer, Transform> _layerRoots = new Dictionary<UILayer, Transform>();
        private static readonly Dictionary<string, UIViewBase> _cacheViews = new Dictionary<string, UIViewBase>();
        private static readonly List<UIViewBase> _actionViews = new List<UIViewBase>();
        private static readonly HashSet<string> _loadingLocations = new HashSet<string>();

        public static void Init(Vector2? referenceResolution = null)
        {
            var rootObj = new GameObject("[HotfixUIRoot]");
            UnityEngine.Object.DontDestroyOnLoad(rootObj);
            _uiRoot = rootObj.transform;

            var rootCanvas = rootObj.AddComponent<Canvas>();
            rootCanvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = rootObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = referenceResolution ?? new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            rootObj.AddComponent<GraphicRaycaster>();

            foreach (UILayer layer in Enum.GetValues(typeof(UILayer)))
            {
                var layerGo = new GameObject(layer.ToString());
                var rect = layerGo.AddComponent<RectTransform>();
                rect.SetParent(_uiRoot.transform);
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;

                var canvas = layerGo.AddComponent<Canvas>();
                canvas.overrideSorting = true;
                canvas.sortingOrder = (int)layer * 100;
                layerGo.AddComponent<GraphicRaycaster>();

                _layerRoots[layer] = rect;
            }
        }

        /// <summary>
        /// 异步打开UI界面
        /// </summary>
        public static async UniTask<T> OpenAsync<T>(string assetLocation, UILayer layer = UILayer.Normal, object userData = null) where T : UIViewBase
        {
            //命中缓存直接显示
            if(_cacheViews.TryGetValue(assetLocation, out var view))
            {
                if(!view.gameObject.activeSelf)
                {
                    view.gameObject.SetActive(true);
                    view.transform.SetAsLastSibling();
                    _actionViews.Add(view);
                    view.OnOpen(userData);
                }
                return view as T;
            }

            //防止异步加载未完成时重复触发打开
            if(_loadingLocations.Contains(assetLocation))
            {
                Debug.LogWarning($"[UISystem] 界面正在加载中，忽略重复请求: {assetLocation}");
                return null;
            }

            var package = YooAssetBoot.Package;
            if(package == null)
            {
                Debug.LogError("[UISystem] YooAssetBoot.Package 尚未初始化！");
                return null;
            }

            _loadingLocations.Add(assetLocation);
            var handle = package.LoadAssetAsync<GameObject>(assetLocation);
            await handle;
            _loadingLocations.Remove(assetLocation);

            if(handle.Status != EOperationStatus.Succeeded)
            {
                Debug.LogError($"[UISystem] 加载 UI 预制体失败: {assetLocation}, Error: {handle.Error}");
                handle.Release();
                return null;
            }

            //防止加载期间框架已被shutdown
            if(_uiRoot == null || !_layerRoots.ContainsKey(layer))
            {
                handle.Release();
                return null;
            }

            var go = UnityEngine.Object.Instantiate(handle.AssetObject as GameObject, _layerRoots[layer], false);
            view = go.GetComponent<T>();
            if(view == null)
            {
                Debug.LogError($"[UISystem] 预制体根节点缺少组件 {typeof(T).Name}: {assetLocation}");
                UnityEngine.Object.Destroy(go);
                handle.Release();
                return null;
            }

            view.AssetLocation = assetLocation;
            view.Layer = layer;
            view.BindPrefabHandle(handle);

            _cacheViews.Add(assetLocation, view);
            _actionViews.Add(view);

            view.OnCreate();
            view.OnOpen(userData);
            return view as T;
        }

        /// <summary>
        /// 获取已打开的UI
        /// </summary>
        public static T GetOpenedView<T>(string assetLcoation) where T : UIViewBase
        {
            if(_cacheViews.TryGetValue(assetLcoation, out var view) && view.gameObject.activeSelf)
            {
                return view as T;
            }
            return null;
        }

        /// <summary>
        /// 关闭指定UI（默认隐藏缓存；destroy = true 时彻底释放YooAsset句柄）
        /// </summary>
        /// <param name="assetLocation"></param>
        /// <param name="destroy"></param>
        public static void Close(string assetLocation, bool destroy = false)
        {
            if (!_cacheViews.TryGetValue(assetLocation, out var view)) return;

            if(_actionViews.Contains(view))
            {
                _actionViews.Remove(view);
                view.OnClose();
                view.InternalCloseCleanup();
                view.gameObject.SetActive(false);
            }

            if (destroy)
            {
                _cacheViews.Remove(assetLocation);
                view.InternalDestroy();
            }
        }

        public static void Update(float deltaTime)
        {
            for(int i = _actionViews.Count-1; i >= 0; i--)
            {
                _actionViews[i].OnUpdate(deltaTime);
            }
        }

        public static void Shutdown()
        {
            foreach(var kv in _cacheViews)
            {
                if(kv.Value.gameObject.activeSelf)
                {
                    kv.Value.OnClose();
                    kv.Value.InternalCloseCleanup();
                }
                kv.Value.InternalDestroy();
            }
            _cacheViews.Clear();
            _actionViews.Clear();
            _loadingLocations.Clear();
            _layerRoots.Clear();

            if(_uiRoot != null)
            {
                UnityEngine.Object.Destroy(_uiRoot.gameObject);
                _uiRoot = null;
            }
        }

    }
}