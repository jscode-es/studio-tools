using System;
using Studio.Editor.Core;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Studio.Editor.UI
{
    /// <summary>
    /// Builds a component Inspector that shows what is wrong with the component above its normal fields: a missing
    /// reference, a setting that has no effect, a duplicate in the scene. Every component uses the same look and the
    /// same refresh, and only writes its own checks.
    /// </summary>
    public static class StudioInspector
    {
        /// <summary>Seconds between two runs of the checks while the Inspector is open.</summary>
        public const long RefreshMilliseconds = 500;

        /// <summary>
        /// The default fields of <paramref name="editor"/> with the report of <paramref name="check"/> above them. The
        /// checks run when the Inspector opens and again twice a second, so a message goes away as soon as the problem is fixed.
        /// </summary>
        public static VisualElement Build(UnityEditor.Editor editor, Action<StudioInspectorReport> check)
        {
            if (editor == null)
            {
                throw new ArgumentNullException(nameof(editor));
            }

            if (check == null)
            {
                throw new ArgumentNullException(nameof(check));
            }

            var root = new VisualElement();
            root.AddToClassList("studio-inspector");

            var messages = new VisualElement();
            messages.AddToClassList("studio-inspector__messages");
            root.Add(messages);

            var fields = new VisualElement();
            InspectorElement.FillDefaultInspector(fields, editor.serializedObject, editor);
            root.Add(fields);

            var lastSignature = string.Empty;
            void Refresh()
            {
                var report = new StudioInspectorReport();
                try
                {
                    check(report);
                }
                catch (Exception exception)
                {
                    report.Warning("The checks of this component failed: " + exception.Message);
                }

                var signature = report.Signature();
                if (signature == lastSignature)
                {
                    return;
                }

                lastSignature = signature;
                messages.Clear();
                foreach (var message in report.Sorted())
                {
                    messages.Add(new HelpBox(message.Text, ToHelpBoxType(message.Severity)));
                }
            }

            Refresh();
            root.schedule.Execute(Refresh).Every(RefreshMilliseconds);
            return root;
        }

        public static HelpBoxMessageType ToHelpBoxType(StudioMessageSeverity severity)
        {
            switch (severity)
            {
                case StudioMessageSeverity.Error:
                    return HelpBoxMessageType.Error;
                case StudioMessageSeverity.Warning:
                    return HelpBoxMessageType.Warning;
                default:
                    return HelpBoxMessageType.Info;
            }
        }
    }
}
