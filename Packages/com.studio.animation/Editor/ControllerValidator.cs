using System;
using System.Collections.Generic;

namespace Studio.Editor.Modules.AnimationTools
{
    public enum FindingSeverity
    {
        /// <summary>Worth knowing, often on purpose.</summary>
        Info,

        /// <summary>Probably a mistake.</summary>
        Warning,

        /// <summary>The controller cannot behave as built.</summary>
        Error
    }

    public enum FindingRule
    {
        NoLayers,
        NoMotion,
        MissingParameter,
        UnusedParameter,
        ContradictoryConditions,
        UnreachableState,
        NoConditionNoExitTime,
        LoopMissing,
        LoopUnexpected
    }

    /// <summary>One problem found in an Animator Controller.</summary>
    public sealed class ControllerFinding
    {
        public ControllerFinding(FindingSeverity severity, FindingRule rule, string location, string message)
        {
            Severity = severity;
            Rule = rule;
            Location = location;
            Message = message;
        }

        public FindingSeverity Severity { get; }

        public FindingRule Rule { get; }

        /// <summary>Where it is: a layer, a state or a transition, for example "Base/Run".</summary>
        public string Location { get; }

        public string Message { get; }
    }

    /// <summary>
    /// Checks an Animator Controller, read into plain data, for mistakes that otherwise show up as a frozen character
    /// in the middle of a game.
    /// </summary>
    public static class ControllerValidator
    {
        public static List<ControllerFinding> Validate(ControllerModel controller)
        {
            var findings = new List<ControllerFinding>();
            if (controller.Layers.Count == 0)
            {
                findings.Add(new ControllerFinding(FindingSeverity.Warning, FindingRule.NoLayers, controller.Name, "The controller has no layers."));
                return findings;
            }

            var used = new HashSet<string>(StringComparer.Ordinal);
            var known = new HashSet<string>(StringComparer.Ordinal);
            for (var p = 0; p < controller.Parameters.Count; p++)
            {
                known.Add(controller.Parameters[p].Name);
            }

            for (var l = 0; l < controller.Layers.Count; l++)
            {
                var layer = controller.Layers[l];
                CollectParameterUse(layer, used);
                if (layer.IsSynced)
                {
                    continue;
                }

                CheckStates(layer, findings);
                CheckTransitions(controller, layer, findings);
                CheckReachability(layer, findings);
            }

            CheckParameters(controller, known, used, findings);
            return findings;
        }

        private static void CollectParameterUse(LayerModel layer, HashSet<string> used)
        {
            for (var s = 0; s < layer.States.Count; s++)
            {
                var references = layer.States[s].ParameterReferences;
                for (var r = 0; r < references.Count; r++)
                {
                    used.Add(references[r]);
                }
            }

            AddConditionParameters(layer.Transitions, used);
            AddConditionParameters(layer.AnyStateTransitions, used);
        }

        private static void AddConditionParameters(List<TransitionModel> transitions, HashSet<string> used)
        {
            for (var t = 0; t < transitions.Count; t++)
            {
                for (var c = 0; c < transitions[t].Conditions.Count; c++)
                {
                    used.Add(transitions[t].Conditions[c].Parameter);
                }
            }
        }

        private static void CheckParameters(ControllerModel controller, HashSet<string> known, HashSet<string> used, List<ControllerFinding> findings)
        {
            for (var p = 0; p < controller.Parameters.Count; p++)
            {
                var name = controller.Parameters[p].Name;
                if (!used.Contains(name))
                {
                    findings.Add(new ControllerFinding(
                        FindingSeverity.Warning,
                        FindingRule.UnusedParameter,
                        controller.Name,
                        "The parameter '" + name + "' is not used by any transition or blend tree. If code sets it, ignore this."));
                }
            }

            foreach (var name in used)
            {
                if (!known.Contains(name))
                {
                    findings.Add(new ControllerFinding(
                        FindingSeverity.Error,
                        FindingRule.MissingParameter,
                        controller.Name,
                        "Something uses the parameter '" + name + "', which does not exist in the controller."));
                }
            }
        }

        private static void CheckStates(LayerModel layer, List<ControllerFinding> findings)
        {
            for (var s = 0; s < layer.States.Count; s++)
            {
                var state = layer.States[s];
                var location = layer.Name + "/" + state.Path;
                if (!state.HasMotion)
                {
                    if (!LoopNames.IsPlaceholder(state.Name))
                    {
                        findings.Add(new ControllerFinding(FindingSeverity.Warning, FindingRule.NoMotion, location, "The state '" + state.Name + "' has no clip or blend tree."));
                    }

                    continue;
                }

                var expectation = LoopNames.Expect(state.Name);
                for (var c = 0; c < state.Clips.Count; c++)
                {
                    var clip = state.Clips[c];
                    if (expectation == LoopExpectation.Loop && !clip.IsLooping)
                    {
                        findings.Add(new ControllerFinding(FindingSeverity.Warning, FindingRule.LoopMissing, location, "The clip '" + clip.Name + "' does not loop, but the name '" + state.Name + "' suggests a state that stays on."));
                    }
                    else if (expectation == LoopExpectation.OneShot && clip.IsLooping)
                    {
                        findings.Add(new ControllerFinding(FindingSeverity.Info, FindingRule.LoopUnexpected, location, "The clip '" + clip.Name + "' loops, but the name '" + state.Name + "' suggests an action that plays once."));
                    }
                }
            }
        }

        private static void CheckTransitions(ControllerModel controller, LayerModel layer, List<ControllerFinding> findings)
        {
            CheckTransitionList(controller, layer, layer.Transitions, findings);
            CheckTransitionList(controller, layer, layer.AnyStateTransitions, findings);
        }

        private static void CheckTransitionList(ControllerModel controller, LayerModel layer, List<TransitionModel> transitions, List<ControllerFinding> findings)
        {
            for (var t = 0; t < transitions.Count; t++)
            {
                var transition = transitions[t];
                if (transition.Muted)
                {
                    continue;
                }

                var location = layer.Name + "/" + transition.Label;
                if (transition.Conditions.Count == 0 && !transition.HasExitTime)
                {
                    findings.Add(new ControllerFinding(FindingSeverity.Warning, FindingRule.NoConditionNoExitTime, location, "The transition has no conditions and no Exit Time. Check it does what you want."));
                }

                var contradiction = ConditionSolver.FindContradiction(transition.Conditions, controller.Parameters);
                if (contradiction != null)
                {
                    findings.Add(new ControllerFinding(FindingSeverity.Error, FindingRule.ContradictoryConditions, location, "The conditions on '" + contradiction + "' contradict each other, so the transition can never happen."));
                }
            }
        }

        private static void CheckReachability(LayerModel layer, List<ControllerFinding> findings)
        {
            if (layer.States.Count == 0)
            {
                return;
            }

            var edges = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            for (var t = 0; t < layer.Transitions.Count; t++)
            {
                var transition = layer.Transitions[t];
                if (transition.Muted || transition.From == null || transition.To == null)
                {
                    continue;
                }

                if (!edges.TryGetValue(transition.From, out var targets))
                {
                    targets = new List<string>();
                    edges[transition.From] = targets;
                }

                targets.Add(transition.To);
                targets.AddRange(transition.ExtraTargets);
            }

            for (var x = 0; x < layer.ExtraEdges.Count; x++)
            {
                if (!edges.TryGetValue(layer.ExtraEdges[x].Key, out var extra))
                {
                    extra = new List<string>();
                    edges[layer.ExtraEdges[x].Key] = extra;
                }

                extra.Add(layer.ExtraEdges[x].Value);
            }

            var reached = new HashSet<string>(StringComparer.Ordinal);
            var queue = new Queue<string>();
            for (var e = 0; e < layer.EntryStates.Count; e++)
            {
                Enqueue(layer.EntryStates[e], reached, queue);
            }

            for (var a = 0; a < layer.AnyStateTransitions.Count; a++)
            {
                var any = layer.AnyStateTransitions[a];
                if (!any.Muted && any.To != null)
                {
                    Enqueue(any.To, reached, queue);
                    for (var x = 0; x < any.ExtraTargets.Count; x++)
                    {
                        Enqueue(any.ExtraTargets[x], reached, queue);
                    }
                }
            }

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                if (edges.TryGetValue(current, out var next))
                {
                    for (var n = 0; n < next.Count; n++)
                    {
                        Enqueue(next[n], reached, queue);
                    }
                }
            }

            for (var s = 0; s < layer.States.Count; s++)
            {
                var state = layer.States[s];
                if (!reached.Contains(state.Path))
                {
                    findings.Add(new ControllerFinding(FindingSeverity.Warning, FindingRule.UnreachableState, layer.Name + "/" + state.Path, "No transition leads to the state '" + state.Name + "'."));
                }
            }
        }

        private static void Enqueue(string path, HashSet<string> reached, Queue<string> queue)
        {
            if (reached.Add(path))
            {
                queue.Enqueue(path);
            }
        }
    }
}
