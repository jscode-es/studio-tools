using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;

namespace Studio.Editor.Modules.AnimationTools
{
    /// <summary>The result of checking one Animator Controller.</summary>
    public sealed class ControllerReport
    {
        public ControllerReport(string assetPath, string name, List<ControllerFinding> findings)
        {
            AssetPath = assetPath;
            Name = name;
            Findings = findings;
        }

        public string AssetPath { get; }

        public string Name { get; }

        public List<ControllerFinding> Findings { get; }

        public int Count(FindingSeverity severity)
        {
            var total = 0;
            for (var i = 0; i < Findings.Count; i++)
            {
                if (Findings[i].Severity == severity)
                {
                    total++;
                }
            }

            return total;
        }
    }

    /// <summary>Finds and checks the Animator Controllers of the project.</summary>
    public static class ControllerScan
    {
        public static List<string> FindControllerPaths()
        {
            var paths = new List<string>();
            foreach (var guid in AssetDatabase.FindAssets("t:AnimatorController", new[] { "Assets" }))
            {
                paths.Add(AssetDatabase.GUIDToAssetPath(guid));
            }

            return paths;
        }

        /// <summary>Checks one controller. Returns null when the asset is not an Animator Controller.</summary>
        public static ControllerReport Check(string assetPath)
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(assetPath);
            if (controller == null)
            {
                return null;
            }

            return new ControllerReport(assetPath, controller.name, ControllerValidator.Validate(AnimatorModelBuilder.Build(controller)));
        }

        /// <summary>Checks every controller a few at a time. The reports arrive through <paramref name="onDone"/>.</summary>
        public static BudgetedLoop<string> Start(Action<float> onProgress, Action<List<ControllerReport>> onDone)
        {
            var paths = FindControllerPaths();
            var reports = new List<ControllerReport>(paths.Count);
            var loop = new BudgetedLoop<string>(
                paths,
                path =>
                {
                    var report = Check(path);
                    if (report != null)
                    {
                        reports.Add(report);
                    }
                },
                onProgress,
                () => onDone(reports));
            loop.Start();
            return loop;
        }
    }
}
