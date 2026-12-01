using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.LightTransport;
using YooAsset;

namespace Game.Hot.Framework
{

    public abstract class UIViewBase : MonoBehaviour
    {
        public string AssetLocation { get; internal set; }
        public UILayer Layer { get; internal set; }

        private AssetHandle _prefabHandle;
        private readonly AssetGroup _assetGroup = new AssetGroup();
        private readonly List<Action> _unbindEventActions = new List<Action>();

        internal void BindPrefabHandle(AssetHandle handle) => _prefabHandle = handle;

        #region 生命周期虚方法
        protected internal virtual void OnCreate() { }
        protected internal virtual void OnOpen(object userData) { }
        protected internal virtual void OnUpdate(float deltaTime) { }
        protected internal virtual void OnClose() { }
        protected internal virtual void OnDispose() { }
        #endregion

        #region 安全托管工具方法

        /// <summary>
        /// 注册托管事件 0参数 关闭UI时自动注销
        /// </summary>
        protected void AddManagedEvent<TEnum>(TEnum eventId, Action handler) where TEnum : Enum
        {
            EventSystem.Register(eventId, handler);
            _unbindEventActions.Add(() => EventSystem.Unregister(eventId, handler));
        }

        // <summary>
        /// 注册托管事件（1个参数，关闭 UI 时自动注销）
        /// </summary>
        protected void AddManagedEvent<TEnum, T1>(TEnum eventId, Action<T1> handler) where TEnum : Enum
        {
            EventSystem.Register(eventId, handler);
            _unbindEventActions.Add(() => EventSystem.Unregister(eventId, handler));
        }

        /// <summary>
        /// 注册托管事件（2个参数，关闭 UI 时自动注销）
        /// </summary>
        protected void AddManagedEvent<TEnum, T1, T2>(TEnum eventId, Action<T1, T2> handler) where TEnum : Enum
        {
            EventSystem.Register(eventId, handler);
            _unbindEventActions.Add(() => EventSystem.Unregister(eventId, handler));
        }

        protected void CloseSelf(bool destroy = false)
        {
            UISystem.Close(AssetLocation, destroy);
        }

        #endregion

        internal void InternalCloseCleanup()
        {
            for(int i= 0;  i< _unbindEventActions.Count; i++)
            {
                _unbindEventActions[i]?.Invoke();
            }

            _unbindEventActions.Clear();
            _assetGroup.ReleaseAll();
        }

        internal void InternalDestroy()
        {
            OnDispose();
            Destroy(gameObject);
            _prefabHandle?.Release();
            _prefabHandle = null;
        }

    }
}