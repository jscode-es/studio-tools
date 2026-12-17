using System;

namespace Studio.Editor.Modules.PhysicsTools
{
    /// <summary>
    /// Runs the physics validator over the loaded scenes. <see cref="Start"/> works a few objects per editor tick, for the
    /// window; <see cref="RunNow"/> does everything at once, for the pre-build check.
    /// </summary>
    public static class PhysicsScan
    {
        public static BudgetedLoop<Action> Start(PhysicsRules rules, Action<float> onProgress, Action<PhysicsReport> onDone)
        {
            var collector = PhysicsSnapshotCollector.Prepare();
            var loop = new BudgetedLoop<Action>(
                collector.Steps,
                step => step(),
                onProgress,
                () => onDone(PhysicsValidator.Analyze(collector.Snapshot, rules)));
            loop.Start();
            return loop;
        }

        public static PhysicsReport RunNow(PhysicsRules rules, Action<float> onProgress)
        {
            var collector = PhysicsSnapshotCollector.Prepare();
            var steps = collector.Steps;
            for (var i = 0; i < steps.Count; i++)
            {
                steps[i]();
                if (onProgress != null)
                {
                    onProgress(steps.Count == 0 ? 1f : (float)(i + 1) / steps.Count);
                }
            }

            return PhysicsValidator.Analyze(collector.Snapshot, rules);
        }
    }
}
