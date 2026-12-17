using System.Collections.Generic;

namespace Studio.Editor.Modules.AnimationTools
{
    public enum ParameterKind
    {
        Float,
        Int,
        Bool,
        Trigger
    }

    /// <summary>The comparison of a transition condition. Same meaning as Unity's AnimatorConditionMode.</summary>
    public enum ConditionMode
    {
        If,
        IfNot,
        Greater,
        Less,
        Equals,
        NotEqual
    }

    public sealed class ParameterModel
    {
        public ParameterModel(string name, ParameterKind kind)
        {
            Name = name;
            Kind = kind;
        }

        public string Name { get; }

        public ParameterKind Kind { get; }
    }

    public sealed class ConditionModel
    {
        public ConditionModel(string parameter, ConditionMode mode, float threshold)
        {
            Parameter = parameter;
            Mode = mode;
            Threshold = threshold;
        }

        public string Parameter { get; }

        public ConditionMode Mode { get; }

        public float Threshold { get; }
    }

    /// <summary>One transition, between two states of a layer (or from Any State), as plain data.</summary>
    public sealed class TransitionModel
    {
        public TransitionModel(string from, string to)
        {
            From = from;
            To = to;
        }

        /// <summary>The path of the source state, or null for Any State.</summary>
        public string From { get; }

        /// <summary>The path of the destination state, or null when it is Exit or could not be resolved.</summary>
        public string To { get; }

        public bool IsExit { get; set; }

        public bool Muted { get; set; }

        public bool HasExitTime { get; set; }

        public List<ConditionModel> Conditions { get; } = new List<ConditionModel>();

        /// <summary>The names used in messages, for example "Idle -> Run".</summary>
        public string Label { get; set; } = string.Empty;

        /// <summary>
        /// Other states the transition can end in. A transition into a sub state machine goes to its default state and
        /// to the targets of its entry transitions.
        /// </summary>
        public List<string> ExtraTargets { get; } = new List<string>();
    }

    public sealed class ClipModel
    {
        public ClipModel(string name, bool isLooping)
        {
            Name = name;
            IsLooping = isLooping;
        }

        public string Name { get; }

        public bool IsLooping { get; }
    }

    public sealed class StateModel
    {
        public StateModel(string path, string name)
        {
            Path = path;
            Name = name;
        }

        /// <summary>Layer-relative path, for example "Locomotion/Run".</summary>
        public string Path { get; }

        public string Name { get; }

        public bool HasMotion { get; set; }

        /// <summary>The clips of the state: one, or all those of a blend tree.</summary>
        public List<ClipModel> Clips { get; } = new List<ClipModel>();

        /// <summary>Parameters the state itself uses: speed, mirror, time, cycle offset and blend tree parameters.</summary>
        public List<string> ParameterReferences { get; } = new List<string>();
    }

    public sealed class LayerModel
    {
        public LayerModel(string name)
        {
            Name = name;
        }

        public string Name { get; }

        /// <summary>A synced layer reuses the states of another layer, so its states are not checked.</summary>
        public bool IsSynced { get; set; }

        public List<StateModel> States { get; } = new List<StateModel>();

        /// <summary>Transitions that leave a state.</summary>
        public List<TransitionModel> Transitions { get; } = new List<TransitionModel>();

        /// <summary>Transitions from Any State.</summary>
        public List<TransitionModel> AnyStateTransitions { get; } = new List<TransitionModel>();

        /// <summary>The states the layer can start in: default states and the targets of entry transitions.</summary>
        public List<string> EntryStates { get; } = new List<string>();

        /// <summary>Extra ways to get from one state to another, used only to decide what is reachable (for example the exits of a sub state machine).</summary>
        public List<KeyValuePair<string, string>> ExtraEdges { get; } = new List<KeyValuePair<string, string>>();
    }

    public sealed class ControllerModel
    {
        public ControllerModel(string name)
        {
            Name = name;
        }

        public string Name { get; }

        public List<ParameterModel> Parameters { get; } = new List<ParameterModel>();

        public List<LayerModel> Layers { get; } = new List<LayerModel>();
    }
}
