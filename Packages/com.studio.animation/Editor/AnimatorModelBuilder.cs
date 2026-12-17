using System.Collections.Generic;
using UnityEditor.Animations;
using UnityEngine;

namespace Studio.Editor.Modules.AnimationTools
{
    /// <summary>Reads an <see cref="AnimatorController"/> into the plain model the validator works on.</summary>
    public static class AnimatorModelBuilder
    {
        public static ControllerModel Build(AnimatorController controller)
        {
            var model = new ControllerModel(controller.name);
            foreach (var parameter in controller.parameters)
            {
                model.Parameters.Add(new ParameterModel(parameter.name, MapKind(parameter.type)));
            }

            foreach (var layer in controller.layers)
            {
                var layerModel = new LayerModel(layer.name) { IsSynced = layer.syncedLayerIndex >= 0 };
                model.Layers.Add(layerModel);
                if (layerModel.IsSynced || layer.stateMachine == null)
                {
                    continue;
                }

                var paths = new Dictionary<AnimatorState, string>();
                CollectStates(layer.stateMachine, string.Empty, layerModel, paths);
                AddEntryStates(layer.stateMachine, layerModel, paths);
                AddTransitions(layer.stateMachine, layerModel, paths);
            }

            return model;
        }

        private static void CollectStates(AnimatorStateMachine machine, string prefix, LayerModel layer, Dictionary<AnimatorState, string> paths)
        {
            foreach (var child in machine.states)
            {
                var state = child.state;
                if (state == null)
                {
                    continue;
                }

                var path = prefix + state.name;
                paths[state] = path;
                layer.States.Add(BuildState(state, path));
            }

            foreach (var child in machine.stateMachines)
            {
                if (child.stateMachine != null)
                {
                    CollectStates(child.stateMachine, prefix + child.stateMachine.name + "/", layer, paths);
                }
            }
        }

        private static StateModel BuildState(AnimatorState state, string path)
        {
            var model = new StateModel(path, state.name);
            if (state.speedParameterActive)
            {
                AddReference(model, state.speedParameter);
            }

            if (state.mirrorParameterActive)
            {
                AddReference(model, state.mirrorParameter);
            }

            if (state.cycleOffsetParameterActive)
            {
                AddReference(model, state.cycleOffsetParameter);
            }

            if (state.timeParameterActive)
            {
                AddReference(model, state.timeParameter);
            }

            var motion = state.motion;
            if (motion != null)
            {
                model.HasMotion = true;
                CollectMotion(motion, model);
            }

            return model;
        }

        private static void CollectMotion(Motion motion, StateModel state)
        {
            var clip = motion as AnimationClip;
            if (clip != null)
            {
                state.Clips.Add(new ClipModel(clip.name, clip.isLooping));
                return;
            }

            var tree = motion as BlendTree;
            if (tree == null)
            {
                return;
            }

            AddReference(state, tree.blendParameter);
            if (tree.blendType != BlendTreeType.Simple1D && tree.blendType != BlendTreeType.Direct)
            {
                AddReference(state, tree.blendParameterY);
            }

            foreach (var child in tree.children)
            {
                if (tree.blendType == BlendTreeType.Direct)
                {
                    AddReference(state, child.directBlendParameter);
                }

                if (child.motion != null)
                {
                    CollectMotion(child.motion, state);
                }
            }
        }

        private static void AddReference(StateModel state, string parameter)
        {
            if (!string.IsNullOrEmpty(parameter))
            {
                state.ParameterReferences.Add(parameter);
            }
        }

        private static void AddEntryStates(AnimatorStateMachine root, LayerModel layer, Dictionary<AnimatorState, string> paths)
        {
            var targets = new List<string>();
            MachineEntries(root, paths, targets, 0);
            for (var i = 0; i < targets.Count; i++)
            {
                if (!layer.EntryStates.Contains(targets[i]))
                {
                    layer.EntryStates.Add(targets[i]);
                }
            }
        }

        /// <summary>The states a machine starts in: its default state and the targets of its entry transitions.</summary>
        private static void MachineEntries(AnimatorStateMachine machine, Dictionary<AnimatorState, string> paths, List<string> result, int depth)
        {
            if (depth > 16)
            {
                return;
            }

            AddPath(machine.defaultState, paths, result);
            foreach (var entry in machine.entryTransitions)
            {
                AddPath(entry.destinationState, paths, result);
                if (entry.destinationStateMachine != null)
                {
                    MachineEntries(entry.destinationStateMachine, paths, result, depth + 1);
                }
            }
        }

        private static void AddPath(AnimatorState state, Dictionary<AnimatorState, string> paths, List<string> result)
        {
            if (state != null && paths.TryGetValue(state, out var path) && !result.Contains(path))
            {
                result.Add(path);
            }
        }

        private static void AddTransitions(AnimatorStateMachine machine, LayerModel layer, Dictionary<AnimatorState, string> paths)
        {
            foreach (var child in machine.states)
            {
                var state = child.state;
                if (state == null || !paths.TryGetValue(state, out var from))
                {
                    continue;
                }

                foreach (var transition in state.transitions)
                {
                    if (transition != null)
                    {
                        layer.Transitions.Add(BuildTransition(from, state.name, transition, paths));
                    }
                }
            }

            foreach (var transition in machine.anyStateTransitions)
            {
                if (transition != null)
                {
                    layer.AnyStateTransitions.Add(BuildTransition(null, "Any State", transition, paths));
                }
            }

            foreach (var child in machine.stateMachines)
            {
                if (child.stateMachine == null)
                {
                    continue;
                }

                AddSubMachineExits(machine, child.stateMachine, layer, paths);
                AddTransitions(child.stateMachine, layer, paths);
            }
        }

        /// <summary>Transitions out of a sub state machine start at the machine, not at a state: treat every state inside as a possible source.</summary>
        private static void AddSubMachineExits(AnimatorStateMachine parent, AnimatorStateMachine child, LayerModel layer, Dictionary<AnimatorState, string> paths)
        {
            var sources = new List<string>();
            CollectPaths(child, paths, sources, 0);
            foreach (var exit in parent.GetStateMachineTransitions(child))
            {
                var targets = new List<string>();
                if (exit.destinationState != null)
                {
                    AddPath(exit.destinationState, paths, targets);
                }
                else if (exit.destinationStateMachine != null)
                {
                    MachineEntries(exit.destinationStateMachine, paths, targets, 0);
                }

                for (var s = 0; s < sources.Count; s++)
                {
                    for (var t = 0; t < targets.Count; t++)
                    {
                        layer.ExtraEdges.Add(new KeyValuePair<string, string>(sources[s], targets[t]));
                    }
                }
            }
        }

        private static void CollectPaths(AnimatorStateMachine machine, Dictionary<AnimatorState, string> paths, List<string> result, int depth)
        {
            if (depth > 16)
            {
                return;
            }

            foreach (var child in machine.states)
            {
                AddPath(child.state, paths, result);
            }

            foreach (var child in machine.stateMachines)
            {
                if (child.stateMachine != null)
                {
                    CollectPaths(child.stateMachine, paths, result, depth + 1);
                }
            }
        }

        private static TransitionModel BuildTransition(string from, string fromName, AnimatorStateTransition source, Dictionary<AnimatorState, string> paths)
        {
            var targets = new List<string>();
            string destinationName;
            if (source.destinationState != null)
            {
                AddPath(source.destinationState, paths, targets);
                destinationName = source.destinationState.name;
            }
            else if (source.destinationStateMachine != null)
            {
                MachineEntries(source.destinationStateMachine, paths, targets, 0);
                destinationName = source.destinationStateMachine.name;
            }
            else
            {
                destinationName = "Exit";
            }

            var transition = new TransitionModel(from, targets.Count > 0 ? targets[0] : null)
            {
                IsExit = source.isExit,
                Muted = source.mute,
                HasExitTime = source.hasExitTime,
                Label = fromName + " -> " + destinationName
            };

            for (var i = 1; i < targets.Count; i++)
            {
                transition.ExtraTargets.Add(targets[i]);
            }

            foreach (var condition in source.conditions)
            {
                transition.Conditions.Add(new ConditionModel(condition.parameter, MapMode(condition.mode), condition.threshold));
            }

            return transition;
        }

        private static ParameterKind MapKind(AnimatorControllerParameterType type)
        {
            switch (type)
            {
                case AnimatorControllerParameterType.Int:
                    return ParameterKind.Int;
                case AnimatorControllerParameterType.Bool:
                    return ParameterKind.Bool;
                case AnimatorControllerParameterType.Trigger:
                    return ParameterKind.Trigger;
                default:
                    return ParameterKind.Float;
            }
        }

        private static ConditionMode MapMode(AnimatorConditionMode mode)
        {
            switch (mode)
            {
                case AnimatorConditionMode.If:
                    return ConditionMode.If;
                case AnimatorConditionMode.IfNot:
                    return ConditionMode.IfNot;
                case AnimatorConditionMode.Greater:
                    return ConditionMode.Greater;
                case AnimatorConditionMode.Less:
                    return ConditionMode.Less;
                case AnimatorConditionMode.Equals:
                    return ConditionMode.Equals;
                default:
                    return ConditionMode.NotEqual;
            }
        }
    }
}
