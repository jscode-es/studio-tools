using System;
using System.Collections.Generic;
using UnityEditor;

namespace Studio.Editor.Modules.LightingRendering
{
    /// <summary>
    /// Runs a piece of work for every item of a list, a few items per editor tick, so a project with thousands of assets
    /// never freezes the editor. Each tick works for a few milliseconds and then gives control back.
    /// </summary>
    public sealed class BudgetedLoop<T>
    {
        private readonly IList<T> _items;
        private readonly Action<T> _work;
        private readonly Action<float> _onProgress;
        private readonly Action _onDone;
        private readonly double _budgetSeconds;
        private int _next;
        private bool _running;

        public BudgetedLoop(IList<T> items, Action<T> work, Action<float> onProgress, Action onDone, double budgetMilliseconds = 8d)
        {
            _items = items;
            _work = work;
            _onProgress = onProgress;
            _onDone = onDone;
            _budgetSeconds = budgetMilliseconds / 1000d;
        }

        public bool IsRunning => _running;

        public void Start()
        {
            if (_running)
            {
                return;
            }

            _next = 0;
            _running = true;
            EditorApplication.update += Tick;
        }

        public void Cancel()
        {
            Stop();
        }

        private void Tick()
        {
            var started = EditorApplication.timeSinceStartup;
            while (_next < _items.Count && EditorApplication.timeSinceStartup - started < _budgetSeconds)
            {
                _work(_items[_next]);
                _next++;
            }

            _onProgress?.Invoke(_items.Count == 0 ? 1f : (float)_next / _items.Count);
            if (_next < _items.Count)
            {
                return;
            }

            Stop();
            _onDone?.Invoke();
        }

        private void Stop()
        {
            if (_running)
            {
                EditorApplication.update -= Tick;
                _running = false;
            }
        }
    }
}
