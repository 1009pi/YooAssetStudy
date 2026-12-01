using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.GlobalIllumination;

namespace Game.Hot.Framework
{
    public interface IGameModule
    {
        void OnInit();
        void OnUpdate(float deltaTime);
        void OnShutdown();
    }

    public static class ModuleCenter
    {
        private static readonly Dictionary<Type, IGameModule> _moduleDict = new Dictionary<Type, IGameModule>();
        private static readonly List<IGameModule> _moduleList = new List<IGameModule>();
        private static bool _isInitialized = false;

        public static void Init()
        {
            _moduleDict.Clear();
            _moduleList.Clear();
            _isInitialized = false;
        }

        /// <summary>
        /// 注册业务模块
        /// </summary>
        public static T Register<T>() where T : class, IGameModule, new()
        {
            var type = typeof(T);
            if(_moduleDict.TryGetValue(type, out var existing))
            {
                Debug.LogWarning($"[ModuleCenter] 模块已存在：{type.Name}");
                return existing as T;
            }

            var module = new T();
            _moduleDict.Add(type, module);
            _moduleList.Add(module);

            if(_isInitialized)
            {
                module.OnInit();
            }
            return module;
        }

        /// <summary>
        /// 统一初始化所有已注册模块
        /// </summary>
        public static void InitAll()
        {
            if (_isInitialized) return;
            for(int i = 0;  i < _moduleList.Count; i++ )
            {
                _moduleList[i].OnInit();
            }
            _isInitialized = true;
        }

        /// <summary>
        /// 获取指定业务模块
        /// </summary>
        public static T Get<T>() where T : class, IGameModule
        {
            if(_moduleDict.TryGetValue(typeof(T), out var module))
            {
                return module as T;
            }
            Debug.LogError($"[ModuleCenter] 未找到指定模块：{typeof(T).Name}");
            return null;
        }

        public static void Update(float deltaTame)
        {
            if (!_isInitialized) return;
            for(int i = 0; i < _moduleList.Count; i++)
            {
                _moduleList[i].OnUpdate(deltaTame);
            }
        }

        public static void Shutdown()
        {
            for (int i = _moduleList.Count - 1; i >= 0; i--)
            {
                _moduleList[i].OnShutdown();
            }

            _moduleDict.Clear();
            _moduleList.Clear();
            _isInitialized = false;
        }
    }
}