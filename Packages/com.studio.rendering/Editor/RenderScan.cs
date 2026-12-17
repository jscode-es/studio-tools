using System;

namespace Studio.Editor.Modules.LightingRendering
{
    /// <summary>
    /// Runs the render validator over the loaded scenes. <see cref="Start"/> works a few objects per editor tick, for the
    /// window; <see cref="RunNow"/> does everything at once, for the pre-build check.
    /// </summary>
    public static class RenderScan
    {
        public static BudgetedLoop<Action> Start(bool includeProjectMaterials, RenderRules rules, Action<float> onProgress, Action<RenderReport> onDone)
        {
            var collector = RenderSnapshotCollector.Prepare(includeProjectMaterials, rules.FlagEmptyBaseMap);
            var loop = new BudgetedLoop<Action>(
                collector.Steps,
                step => step(),
                onProgress,
                () => onDone(RenderValidator.Analyze(collector.Snapshot, rules)));
            loop.Start();
            return loop;
        }

        public static RenderReport RunNow(bool includeProjectMaterials, RenderRules rules, Action<float> onProgress)
        {
            var collector = RenderSnapshotCollector.Prepare(includeProjectMaterials, rules.FlagEmptyBaseMap);
            var steps = collector.Steps;
            for (var i = 0; i < steps.Count; i++)
            {
                steps[i]();
                if (onProgress != null)
                {
                    onProgress(steps.Count == 0 ? 1f : (float)(i + 1) / steps.Count);
                }
            }

            return RenderValidator.Analyze(collector.Snapshot, rules);
        }
    }
}
