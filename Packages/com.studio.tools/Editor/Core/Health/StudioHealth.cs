using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace Studio.Editor.Core
{
    public enum StudioHealthStatus
    {
        NotRun,
        Running,
        Passed,
        Warnings,
        Failed,
        Crashed
    }

    /// <summary>What happened to one check the last time it ran.</summary>
    public sealed class StudioHealthEntry
    {
        internal StudioHealthEntry(IStudioPreflightCheck check)
        {
            Check = check;
            Status = StudioHealthStatus.NotRun;
            Message = string.Empty;
        }

        public IStudioPreflightCheck Check { get; }

        public StudioHealthStatus Status { get; internal set; }

        public StudioPreflightResult Result { get; internal set; }

        /// <summary>The check's summary, or the exception message when it crashed.</summary>
        public string Message { get; internal set; }

        public double Milliseconds { get; internal set; }

        public bool HasProblems => Status == StudioHealthStatus.Warnings || Status == StudioHealthStatus.Failed || Status == StudioHealthStatus.Crashed;

        /// <summary>True when the check can repair itself and the last run found something to repair.</summary>
        public bool CanFix => HasProblems && Status != StudioHealthStatus.Crashed && Check is IStudioPreflightFix;
    }

    /// <summary>Totals over all the entries of a run.</summary>
    public readonly struct StudioHealthSummary
    {
        public StudioHealthSummary(int total, int notRun, int passed, int warnings, int failed, int crashed)
        {
            Total = total;
            NotRun = notRun;
            Passed = passed;
            Warnings = warnings;
            Failed = failed;
            Crashed = crashed;
        }

        public int Total { get; }

        public int NotRun { get; }

        public int Passed { get; }

        public int Warnings { get; }

        public int Failed { get; }

        public int Crashed { get; }

        /// <summary>Nothing failed or crashed. Warnings do not block a build.</summary>
        public bool IsHealthy => Failed == 0 && Crashed == 0;

        public override string ToString()
        {
            return Total + " check(s): " + Passed + " passed, " + Warnings + " with warnings, " + Failed + " failed"
                   + (Crashed > 0 ? ", " + Crashed + " crashed" : string.Empty)
                   + (NotRun > 0 ? ", " + NotRun + " not run" : string.Empty) + ".";
        }
    }

    /// <summary>
    /// Runs the pre-build checks of every module and keeps the last result of each. It is plain C#: the Health window
    /// calls <see cref="Step"/> from the editor's update loop, one check at a time, so a slow check never freezes the
    /// editor for longer than that one check, and the run can be cancelled between checks.
    /// </summary>
    public sealed class StudioHealthRunner
    {
        private readonly List<StudioHealthEntry> _entries = new List<StudioHealthEntry>();
        private readonly Queue<StudioHealthEntry> _queue = new Queue<StudioHealthEntry>();

        public StudioHealthRunner(IEnumerable<IStudioPreflightCheck> checks)
        {
            foreach (var check in checks)
            {
                if (check != null)
                {
                    _entries.Add(new StudioHealthEntry(check));
                }
            }
        }

        public IReadOnlyList<StudioHealthEntry> Entries => _entries;

        public bool IsRunning => _queue.Count > 0;

        /// <summary>0 to 1 over the checks queued by the last <see cref="StartAll"/>.</summary>
        public float Progress { get; private set; } = 1f;

        /// <summary>Raised after every check that finishes, and when a run starts or is cancelled.</summary>
        public event Action Changed;

        private int _queued;

        /// <summary>Queues every check. Checks that were already queued are not queued twice.</summary>
        public void StartAll()
        {
            _queue.Clear();
            for (var i = 0; i < _entries.Count; i++)
            {
                _entries[i].Status = StudioHealthStatus.Running;
                _queue.Enqueue(_entries[i]);
            }

            _queued = _queue.Count;
            Progress = _queued == 0 ? 1f : 0f;
            Changed?.Invoke();
        }

        /// <summary>Queues a single check by id. Returns false when there is no such check.</summary>
        public bool Start(string id)
        {
            var entry = Find(id);
            if (entry == null)
            {
                return false;
            }

            entry.Status = StudioHealthStatus.Running;
            _queue.Enqueue(entry);
            _queued = Math.Max(_queued, _queue.Count);
            Changed?.Invoke();
            return true;
        }

        /// <summary>Runs the next queued check. Returns false when nothing was queued.</summary>
        public bool Step()
        {
            if (_queue.Count == 0)
            {
                return false;
            }

            var entry = _queue.Dequeue();
            Execute(entry);
            Progress = _queued == 0 ? 1f : 1f - (float)_queue.Count / _queued;
            if (_queue.Count == 0)
            {
                _queued = 0;
                Progress = 1f;
            }

            Changed?.Invoke();
            return true;
        }

        /// <summary>Stops the run. Checks that had not started go back to "not run".</summary>
        public void Cancel()
        {
            while (_queue.Count > 0)
            {
                var entry = _queue.Dequeue();
                if (entry.Result == null)
                {
                    entry.Status = StudioHealthStatus.NotRun;
                }
                else
                {
                    entry.Status = Classify(entry.Result);
                }
            }

            _queued = 0;
            Progress = 1f;
            Changed?.Invoke();
        }

        /// <summary>Applies the repair of a check that offers one, then queues the check again. Returns what the fix said.</summary>
        public string Fix(string id)
        {
            var entry = Find(id);
            if (entry == null || !(entry.Check is IStudioPreflightFix fix))
            {
                return "That check has no automatic fix.";
            }

            string message;
            try
            {
                message = fix.Fix();
            }
            catch (Exception exception)
            {
                message = "The fix failed: " + exception.Message;
                StudioLog.Exception("Fix of '" + entry.Check.Id + "' failed.", exception);
            }

            Start(id);
            return string.IsNullOrEmpty(message) ? "Fixed." : message;
        }

        public StudioHealthEntry Find(string id)
        {
            for (var i = 0; i < _entries.Count; i++)
            {
                if (string.Equals(_entries[i].Check.Id, id, StringComparison.Ordinal))
                {
                    return _entries[i];
                }
            }

            return null;
        }

        public StudioHealthSummary Summarize()
        {
            int notRun = 0, passed = 0, warnings = 0, failed = 0, crashed = 0;
            for (var i = 0; i < _entries.Count; i++)
            {
                switch (_entries[i].Status)
                {
                    case StudioHealthStatus.Passed:
                        passed++;
                        break;
                    case StudioHealthStatus.Warnings:
                        warnings++;
                        break;
                    case StudioHealthStatus.Failed:
                        failed++;
                        break;
                    case StudioHealthStatus.Crashed:
                        crashed++;
                        break;
                    default:
                        notRun++;
                        break;
                }
            }

            return new StudioHealthSummary(_entries.Count, notRun, passed, warnings, failed, crashed);
        }

        public static StudioHealthStatus Classify(StudioPreflightResult result)
        {
            if (result.ErrorCount > 0)
            {
                return StudioHealthStatus.Failed;
            }

            return result.WarningCount > 0 ? StudioHealthStatus.Warnings : StudioHealthStatus.Passed;
        }

        private static void Execute(StudioHealthEntry entry)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                var result = entry.Check.Run(_ => { });
                if (result == null)
                {
                    entry.Result = null;
                    entry.Status = StudioHealthStatus.Crashed;
                    entry.Message = "The check returned no result.";
                }
                else
                {
                    entry.Result = result;
                    entry.Status = Classify(result);
                    entry.Message = result.Summary;
                }
            }
            catch (Exception exception)
            {
                entry.Result = null;
                entry.Status = StudioHealthStatus.Crashed;
                entry.Message = exception.Message;
                StudioLog.Exception("Check '" + entry.Check.Id + "' crashed.", exception);
            }

            watch.Stop();
            entry.Milliseconds = watch.Elapsed.TotalMilliseconds;
        }
    }
}
