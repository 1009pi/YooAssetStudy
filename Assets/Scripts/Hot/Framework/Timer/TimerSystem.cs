using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Hot.Framework
{
    /// <summary>
    /// 纯C#高性能计时器系统
    /// </summary>
    public static class TimerSystem
    {
        private class TimerNode
        {
            public int Id;
            public float Interval;
            public float Elapsed;
            public int RepeatCount;//-1表示无限循环
            public bool IgnoreTimeScale;
            public bool IsCancelled;
            public bool IsPaused;
            public Action Callback;

            public void Reset()
            {
                Id = 0;
                Interval = 0f;
                Elapsed = 0f;
                RepeatCount = 0;
                IgnoreTimeScale = false;
                IsCancelled = false;
                IsPaused = false;
                Callback = null;
            }
        }

        private static int _nextTimerId = 1;
        private static readonly Dictionary<int, TimerNode> _activeTimers = new Dictionary<int, TimerNode>();
        private static readonly List<TimerNode> _updateList = new List<TimerNode>();
        private static readonly List<TimerNode> _pendingAddList = new List<TimerNode>();
        private static readonly Stack<TimerNode> _pool = new Stack<TimerNode>();
        private static bool _isUpdating = false;

        public static void Init()
        {
            ClearAll();
            _nextTimerId = 1;
        }

        /// <summary>
        /// 添加单次延迟任务
        /// </summary>
        /// <param name="delay">延迟时间（秒）</param>
        /// <param name="callback">到期回调</param>
        /// <param name="ignoreTimeScale">是否忽略 Time.timeScale（UI 倒计时建议设为 true）</param>
        /// <returns>计时器唯一 ID（用于提前取消）</returns>
        public static int AddOnce(float delay, Action callback, bool ignoreTimeScale = false)
        {
            return AddLoop(delay, 1, callback, ignoreTimeScale);
        }

        /// <summary>
        /// 添加循环定时任务
        /// </summary>
        /// <param name="interval">间隔时间（秒）</param>
        /// <param name="repeatCount">重复次数（-1 为无限循环）</param>
        /// <param name="callback">每次触发回调</param>
        /// <param name="ignoreTimeScale">是否忽略 Time.timeScale</param>
        /// <returns>计时器唯一 ID</returns>
        public static int AddLoop(float interval, int repeatCount, Action callback, bool ignoreTimeScale = false)
        {
            if (callback == null || repeatCount == 0) return 0;

            var node = GetNodeFromPool();
            node.Id = _nextTimerId++;
            node.Interval = Mathf.Max(0f, interval);
            node.Elapsed = 0f;
            node.RepeatCount = repeatCount;
            node.IgnoreTimeScale = ignoreTimeScale;
            node.Callback = callback;

            _activeTimers.Add(node.Id, node);

            if (_isUpdating)
                _pendingAddList.Add(node);
            else
                _updateList.Add(node);

            return node.Id;
        }

        /// <summary>
        /// 暂停指定计时器
        /// </summary>
        public static void Pause(int timerId)
        {
            if (_activeTimers.TryGetValue(timerId, out var node))
            {
                node.IsPaused = true;
            }
        }

        /// <summary>
        /// 恢复指定计时器
        /// </summary>
        public static void Resume(int timerId)
        {
            if (_activeTimers.TryGetValue(timerId, out var node))
            {
                node.IsPaused = false;
            }
        }

        /// <summary>
        /// 取消并回收指定计时器
        /// </summary>
        public static void Cancel(int timerId)
        {
            if (timerId <= 0) return;

            if (_activeTimers.TryGetValue(timerId, out var node))
            {
                node.IsCancelled = true;
                _activeTimers.Remove(timerId);
            }
        }

        /// <summary>
        /// 由 FrameworkDriver 每帧驱动（传入 Time.deltaTime 与 Time.unscaledDeltaTime）
        /// </summary>
        public static void Update(float deltaTime, float unscaledDeltaTime)
        {
            if (_pendingAddList.Count > 0)
            {
                _updateList.AddRange(_pendingAddList);
                _pendingAddList.Clear();
            }

            if (_updateList.Count == 0) return;

            _isUpdating = true;

            for (int i = _updateList.Count - 1; i >= 0; i--)
            {
                var node = _updateList[i];

                if (node.IsCancelled)
                {
                    _updateList.RemoveAt(i);
                    ReturnNodeToPool(node);
                    continue;
                }

                if (node.IsPaused) continue;

                node.Elapsed += node.IgnoreTimeScale ? unscaledDeltaTime : deltaTime;

                if (node.Elapsed >= node.Interval)
                {
                    node.Elapsed -= node.Interval;

                    try
                    {
                        node.Callback?.Invoke();
                    }
                    catch (Exception e)
                    {
                        Debug.LogException(e);
                    }

                    // 回调内部可能取消了当前计时器
                    if (node.IsCancelled)
                    {
                        _updateList.RemoveAt(i);
                        ReturnNodeToPool(node);
                        continue;
                    }

                    if (node.RepeatCount > 0)
                    {
                        node.RepeatCount--;
                        if (node.RepeatCount == 0)
                        {
                            node.IsCancelled = true;
                            _activeTimers.Remove(node.Id);
                            _updateList.RemoveAt(i);
                            ReturnNodeToPool(node);
                        }
                    }
                }
            }

            _isUpdating = false;
        }

        public static void ClearAll()
        {
            _activeTimers.Clear();
            for (int i = 0; i < _updateList.Count; i++) ReturnNodeToPool(_updateList[i]);
            for (int i = 0; i < _pendingAddList.Count; i++) ReturnNodeToPool(_pendingAddList[i]);
            _updateList.Clear();
            _pendingAddList.Clear();
        }

        public static void Shutdown()
        {
            ClearAll();
            _pool.Clear();
        }

        private static TimerNode GetNodeFromPool()
        {
            return _pool.Count > 0 ? _pool.Pop() : new TimerNode();
        }

        private static void ReturnNodeToPool(TimerNode node)
        {
            node.Reset();
            _pool.Push(node);
        }
    }
}