using Studio.Editor.UI;
using Studio.Runtime.LevelDesign.Dungeons;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.LevelDesign
{
    /// <summary>The Inspector of a Dungeon Builder: what is wrong with it, its settings, and buttons to generate, re-roll and clear.</summary>
    [CustomEditor(typeof(DungeonBuilder))]
    public sealed class DungeonBuilderEditor : UnityEditor.Editor
    {
        private Label _summary;

        public override VisualElement CreateInspectorGUI()
        {
            var builder = (DungeonBuilder)target;
            var root = new VisualElement();
            root.Add(StudioInspector.Build(this, report => DungeonChecks.Evaluate(report, DungeonBuildService.GatherFacts(builder))));

            var tools = new Foldout { text = "Dungeon", value = true };
            _summary = new Label();
            _summary.style.opacity = 0.75f;
            _summary.style.whiteSpace = WhiteSpace.Normal;
            tools.Add(_summary);

            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.flexWrap = Wrap.Wrap;
            row.Add(new Button(() => Generate(builder)) { text = "Generate" });
            row.Add(new Button(() =>
            {
                DungeonBuildService.NewSeed(builder);
                Generate(builder);
            }) { text = "New seed and generate" });
            row.Add(new Button(() => DungeonBuildService.Clear(builder)) { text = "Clear" });
            tools.Add(row);

            var kitRow = new VisualElement();
            kitRow.style.flexDirection = FlexDirection.Row;
            kitRow.Add(new Button(() => CreateKit(builder)) { text = "Create blockout kit" });
            tools.Add(kitRow);

            root.Add(tools);
            root.TrackSerializedObjectValue(serializedObject, _ => Refresh(builder));
            Refresh(builder);
            return root;
        }

        private void Refresh(DungeonBuilder builder)
        {
            if (builder != null && _summary != null)
            {
                _summary.text = DungeonBuildService.Describe(builder);
            }
        }

        private static void Generate(DungeonBuilder builder)
        {
            if (builder.Kit == null || !builder.Kit.IsUsable)
            {
                EditorUtility.DisplayDialog("Dungeon Builder", "Assign a Dungeon Kit with a floor and a wall first, or press Create blockout kit.", "OK");
                return;
            }

            DungeonBuildService.Generate(builder);
        }

        private void CreateKit(DungeonBuilder builder)
        {
            var kit = DungeonBlockoutKit.Create();
            Undo.RecordObject(builder, "Studio Dungeon: Assign kit");
            builder.Kit = kit;
            EditorUtility.SetDirty(builder);
            EditorGUIUtility.PingObject(kit);
            serializedObject.Update();
        }
    }
}
