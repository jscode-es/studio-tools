using Studio.Runtime.Interaction;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.InteractionSystem
{
    /// <summary>The Inspector of an Interaction Animator: only the settings of its mode, plus what is wrong with it.</summary>
    [CustomEditor(typeof(InteractionAnimator), false)]
    public sealed class InteractionAnimatorEditor : UnityEditor.Editor
    {
        private VisualElement _issues;
        private VisualElement _parameters;
        private VisualElement _states;
        private VisualElement _ik;

        public override VisualElement CreateInspectorGUI()
        {
            var root = new VisualElement();
            _issues = new VisualElement();
            root.Add(_issues);

            root.Add(Group("Pose", "_interactor", "_mode"));
            _parameters = Group("Parameters", "_triggerParameter", "_bandParameter", "_sideParameter");
            root.Add(_parameters);
            _states = Group("States", "_poses", "_layer", "_crossFade");
            root.Add(_states);
            root.Add(Group("Timing", "_grabTimeout", "_maxDuration"));
            _ik = Group("Hand IK", "_useHandIk", "_ikSpeed", "_fullReach", "_maxReach", "_lookAtPoint", "_lookAtWeight");
            root.Add(_ik);

            var tools = new Foldout { text = "Tools", value = true };
            tools.Add(new Button(CreateController) { text = "Create an example Animator Controller" });
            root.Add(tools);

            root.TrackSerializedObjectValue(serializedObject, _ => Refresh());
            Refresh();
            return root;
        }

        private VisualElement Group(string title, params string[] properties)
        {
            var foldout = new Foldout { text = title, value = true };
            for (var i = 0; i < properties.Length; i++)
            {
                var property = serializedObject.FindProperty(properties[i]);
                if (property != null)
                {
                    foldout.Add(new PropertyField(property));
                }
            }

            return foldout;
        }

        private void Refresh()
        {
            var animator = target as InteractionAnimator;
            if (animator == null)
            {
                return;
            }

            var parametersMode = animator.Mode == PoseDriveMode.Parameters;
            SetShown(_parameters, parametersMode);
            SetShown(_states, !parametersMode);

            _issues.Clear();
            var issues = InteractionAnimatorChecks.Evaluate(animator);
            for (var i = 0; i < issues.Count; i++)
            {
                _issues.Add(new HelpBox(issues[i].Message, ToMessageType(issues[i].Severity)));
            }
        }

        private void CreateController()
        {
            var animator = target as InteractionAnimator;
            if (animator == null)
            {
                return;
            }

            var created = InteractionPoseSetup.CreateExampleController(animator.gameObject);
            if (created != null)
            {
                EditorGUIUtility.PingObject(created);
            }

            Refresh();
        }

        private static void SetShown(VisualElement element, bool shown)
        {
            if (element != null)
            {
                element.style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        private static HelpBoxMessageType ToMessageType(IssueSeverity severity)
        {
            switch (severity)
            {
                case IssueSeverity.Error:
                    return HelpBoxMessageType.Error;
                case IssueSeverity.Warning:
                    return HelpBoxMessageType.Warning;
                default:
                    return HelpBoxMessageType.Info;
            }
        }
    }
}
