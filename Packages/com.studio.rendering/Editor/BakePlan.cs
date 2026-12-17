using System;
using System.Collections.Generic;
using System.Text;

namespace Studio.Editor.Modules.LightingRendering
{
    /// <summary>Where one scene is in the bake queue.</summary>
    public enum BakeItemState
    {
        Waiting,
        Baking,
        Done,
        Failed,
        Skipped
    }

    /// <summary>One scene of the bake queue.</summary>
    public sealed class BakeItem
    {
        public BakeItem(string scenePath)
        {
            ScenePath = scenePath;
        }

        public string ScenePath { get; }

        public BakeItemState State { get; set; } = BakeItemState.Waiting;

        public string Message { get; set; } = string.Empty;

        public string Name
        {
            get
            {
                var slash = ScenePath.LastIndexOf('/');
                var file = slash >= 0 ? ScenePath.Substring(slash + 1) : ScenePath;
                return file.EndsWith(".unity", StringComparison.OrdinalIgnoreCase) ? file.Substring(0, file.Length - 6) : file;
            }
        }
    }

    /// <summary>
    /// The state of a bake over several scenes, without Unity: the order, which scene is baking, the overall progress and
    /// the final summary. The runner drives it and the window reads it.
    /// </summary>
    public sealed class BakePlan
    {
        private readonly List<BakeItem> _items = new List<BakeItem>();

        public BakePlan(IEnumerable<string> scenePaths)
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var path in scenePaths)
            {
                if (!string.IsNullOrWhiteSpace(path) && seen.Add(path))
                {
                    _items.Add(new BakeItem(path));
                }
            }
        }

        public IReadOnlyList<BakeItem> Items => _items;

        /// <summary>The scene being baked, or the next one waiting. Null when there is none.</summary>
        public BakeItem Current
        {
            get
            {
                for (var i = 0; i < _items.Count; i++)
                {
                    if (_items[i].State == BakeItemState.Baking)
                    {
                        return _items[i];
                    }
                }

                return Next;
            }
        }

        public BakeItem Next
        {
            get
            {
                for (var i = 0; i < _items.Count; i++)
                {
                    if (_items[i].State == BakeItemState.Waiting)
                    {
                        return _items[i];
                    }
                }

                return null;
            }
        }

        public bool IsFinished
        {
            get
            {
                for (var i = 0; i < _items.Count; i++)
                {
                    if (_items[i].State == BakeItemState.Waiting || _items[i].State == BakeItemState.Baking)
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        /// <summary>Overall progress from 0 to 1, given how far the scene being baked is.</summary>
        public float Progress(float currentSceneProgress)
        {
            if (_items.Count == 0)
            {
                return 1f;
            }

            var finished = 0;
            var baking = false;
            for (var i = 0; i < _items.Count; i++)
            {
                var state = _items[i].State;
                if (state == BakeItemState.Done || state == BakeItemState.Failed || state == BakeItemState.Skipped)
                {
                    finished++;
                }
                else if (state == BakeItemState.Baking)
                {
                    baking = true;
                }
            }

            var partial = baking ? Math.Max(0f, Math.Min(1f, currentSceneProgress)) : 0f;
            return (finished + partial) / _items.Count;
        }

        /// <summary>Skips every scene that has not started. Used when the bake is cancelled.</summary>
        public void SkipWaiting(string reason)
        {
            for (var i = 0; i < _items.Count; i++)
            {
                if (_items[i].State == BakeItemState.Waiting)
                {
                    _items[i].State = BakeItemState.Skipped;
                    _items[i].Message = reason;
                }
            }
        }

        public string Summary()
        {
            var done = 0;
            var failed = 0;
            var skipped = 0;
            for (var i = 0; i < _items.Count; i++)
            {
                switch (_items[i].State)
                {
                    case BakeItemState.Done:
                        done++;
                        break;
                    case BakeItemState.Failed:
                        failed++;
                        break;
                    case BakeItemState.Skipped:
                        skipped++;
                        break;
                }
            }

            var builder = new StringBuilder();
            builder.Append(done).Append(" of ").Append(_items.Count).Append(" scene(s) baked");
            if (failed > 0)
            {
                builder.Append(", ").Append(failed).Append(" failed");
            }

            if (skipped > 0)
            {
                builder.Append(", ").Append(skipped).Append(" skipped");
            }

            return builder.Append('.').ToString();
        }
    }
}
