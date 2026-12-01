using Codice.CM.WorkspaceServer.DataStore.WkTree;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Hot.Framework
{
    public static class EventSystem
    {
        private static readonly Dictionary<int, Delegate> _eventDic = new Dictionary<int, Delegate>();

        public static void Init() => _eventDic.Clear();
        public static void Shutdown() => _eventDic.Clear();

        #region 注册事件 支持0-2个泛型参数
        public static void Register<TEnum>(TEnum eventId, Action handler) where TEnum : Enum
            => RegisterInternal(Convert.ToInt32(eventId), handler);

        public static void Register<TEnum, T1>(TEnum eventId, Action<T1> handler) where TEnum : Enum
            => RegisterInternal(Convert.ToInt32(eventId), handler);

        public static void Register<TEnum, T1, T2>(TEnum eventId, Action<T1, T2> handler) where TEnum : Enum
            => RegisterInternal(Convert.ToInt32(eventId), handler);

        private static void RegisterInternal(int id, Delegate handler)
        {
            if (_eventDic.TryGetValue(id, out var existing))
                _eventDic[id] = Delegate.Combine(existing, handler);
            else
                _eventDic[id] = handler;
        }

        #endregion

        #region 注销事件
        public static void Unregister<TEnum>(TEnum eventId, Action handler) where TEnum : Enum
            => UnregisterInternal(Convert.ToInt32(eventId), handler);

        public static void Unregister<TEnum, T1>(TEnum eventId, Action<T1> handler) where TEnum : Enum
            => UnregisterInternal(Convert.ToInt32(eventId), handler);

        public static void Unregister<TEnum, T1, T2>(TEnum eventId, Action<T1, T2> handler) where TEnum : Enum
            => UnregisterInternal(Convert.ToInt32(eventId), handler);

        private static void UnregisterInternal(int id, Delegate handler)
        {
            if (!_eventDic.TryGetValue(id, out var existing)) return;
            var current = Delegate.Remove(existing, handler);
            if (current == null)
                _eventDic.Remove(id);
            else
                _eventDic[id] = current;
        }
        #endregion

        #region 派发事件
        public static void Dispatch<TEnum>(TEnum eventId) where TEnum : Enum
        {
            if (_eventDic.TryGetValue(Convert.ToInt32(eventId), out var d))
                (d as Action)?.Invoke();
        }

        public static void Dispatch<TEnum, T1>(TEnum eventId, T1 arg1) where TEnum : Enum
        {
            if (_eventDic.TryGetValue(Convert.ToInt32(eventId), out var d))
                (d as Action<T1>)?.Invoke(arg1);
        }

        public static void Dispatch<TEnum, T1, T2>(TEnum eventId, T1 arg1, T2 arg2) where TEnum : Enum
        {
            if (_eventDic.TryGetValue(Convert.ToInt32(eventId), out var d))
                (d as Action<T1, T2>)?.Invoke(arg1, arg2);
        }
        #endregion
    }
}