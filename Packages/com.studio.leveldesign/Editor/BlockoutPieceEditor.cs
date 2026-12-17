using System.Collections.Generic;
using System.Linq;
using Studio.Runtime.LevelDesign;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.LevelDesign
{
    /// <summary>Inspector of a blockout piece: size in metres, role, colour, shape options and quick tools.</summary>
    [CustomEditor(typeof(BlockoutPiece))]
    [CanEditMultipleObjects]
    public sealed class BlockoutPieceEditor : UnityEditor.Editor
    {
        private SerializedProperty _shape;
        private SerializedProperty _role;
        private SerializedProperty _useCustomColor;

        private VisualElement _stairsFields;
        private VisualElement _cylinderFields;
        private VisualElement _openingFields;
        private VisualElement _colorFields;
        private VisualElement _findings;

        private GameObject _artPrefab;
        private BlockoutFitMode _fitMode = BlockoutFitMode.FitUniform;
        private bool _alignToBase = true;
        private Label _replaceResult;

        public override VisualElement CreateInspectorGUI()
        {
            _shape = serializedObject.FindProperty("_shape");
            _role = serializedObject.FindProperty("_role");
            _useCustomColor = serializedObject.FindProperty("_useCustomColor");

            var root = new VisualElement();
            root.Add(Field("_shape", "Shape"));
            root.Add(Field("_size", "Size (m)"));
            root.Add(Field("_role", "Role"));

            root.Add(Field("_useCustomColor", "Use custom colour"));
            _colorFields = new VisualElement();
            _colorFields.Add(Field("_color", "Colour"));
            _colorFields.Add(BuildPalette());
            root.Add(_colorFields);

            _stairsFields = new VisualElement();
            _stairsFields.Add(Field("_steps", "Steps"));
            root.Add(_stairsFields);

            _cylinderFields = new VisualElement();
            _cylinderFields.Add(Field("_cylinderSegments", "Segments"));
            root.Add(_cylinderFields);

            _openingFields = new VisualElement();
            _openingFields.Add(Field("_openingWidth", "Opening width (m)"));
            _openingFields.Add(Field("_openingHeight", "Opening height (m)"));
            _openingFields.Add(Field("_openingSill", "Opening sill (m)"));
            root.Add(_openingFields);

            root.Add(Field("_generateCollider", "Generate collider"));

            _findings = new VisualElement { style = { marginTop = 6 } };
            root.Add(_findings);

            root.Add(BuildTools());
            root.Add(BuildReplace());

            root.TrackPropertyValue(_shape, _ => Refresh());
            root.TrackPropertyValue(_useCustomColor, _ => Refresh());
            root.TrackPropertyValue(_role, _ => ApplyRoleStyle());
            root.TrackSerializedObjectValue(serializedObject, _ => UpdateFindings());
            Refresh();
            return root;
        }

        private PropertyField Field(string propertyName, string label)
        {
            return new PropertyField(serializedObject.FindProperty(propertyName), label);
        }

        private IEnumerable<BlockoutPiece> Pieces() => targets.OfType<BlockoutPiece>();

        private void Refresh()
        {
            var shape = (BlockoutShape)_shape.enumValueIndex;
            Show(_stairsFields, shape == BlockoutShape.Stairs);
            Show(_cylinderFields, shape == BlockoutShape.Cylinder);
            Show(_openingFields, shape == BlockoutShape.WallWithOpening);
            Show(_colorFields, _useCustomColor.boolValue);

            // The role colour is applied when the custom colour is switched off.
            if (!_useCustomColor.boolValue)
            {
                ApplyRoleStyle();
            }

            UpdateFindings();
        }

        private void ApplyRoleStyle()
        {
            foreach (var piece in Pieces())
            {
                BlockoutStyler.Apply(piece);
            }
        }

        private void UpdateFindings()
        {
            _findings.Clear();
            if (targets.Length != 1 || !(target is BlockoutPiece piece))
            {
                return;
            }

            var findings = BlockoutMetricsCheck.Evaluate(piece.BuildParameters(), piece.Role, BlockoutSettings.instance.Metrics);
            foreach (var finding in findings)
            {
                var type = finding.Severity == BlockoutFindingSeverity.Warning ? HelpBoxMessageType.Warning : HelpBoxMessageType.Info;
                _findings.Add(new HelpBox(finding.Message, type));
            }
        }

        private VisualElement BuildPalette()
        {
            var row = new VisualElement { style = { flexDirection = FlexDirection.Row, flexWrap = Wrap.Wrap, marginBottom = 4 } };
            foreach (var entry in BlockoutSettings.instance.Palette)
            {
                var colour = entry.Color;
                var swatch = new Button(() => BlockoutSceneTools.SetCustomColor(Pieces(), colour)) { tooltip = entry.Name };
                BlockoutSwatch.Style(swatch, colour);
                row.Add(swatch);
            }

            return row;
        }

        private VisualElement BuildTools()
        {
            var row = new VisualElement { style = { flexDirection = FlexDirection.Row, marginTop = 6 } };
            row.Add(new Button(() =>
            {
                foreach (var piece in Pieces())
                {
                    BlockoutSceneTools.SnapSizeToGrid(piece);
                }
            }) { text = "Snap size to grid", tooltip = "Rounds the size to whole grid cells. Thin sizes, such as a wall's thickness, are kept." });
            row.Add(new Button(() =>
            {
                foreach (var piece in Pieces())
                {
                    BlockoutSceneTools.BakeScale(piece);
                }
            }) { text = "Bake scale into size", tooltip = "Moves the transform scale into the size so the transform goes back to 1." });
            return row;
        }

        private VisualElement BuildReplace()
        {
            var foldout = new Foldout { text = "Replace with final art", value = false };
            var field = new ObjectField("Art prefab") { objectType = typeof(GameObject), allowSceneObjects = false };
            field.RegisterValueChangedCallback(evt => _artPrefab = evt.newValue as GameObject);
            foldout.Add(field);

            var fit = new EnumField("Fit", _fitMode);
            fit.RegisterValueChangedCallback(evt => _fitMode = (BlockoutFitMode)evt.newValue);
            foldout.Add(fit);

            var align = new Toggle("Align to base") { value = _alignToBase, tooltip = "Puts the base of the art on the base of the piece." };
            align.RegisterValueChangedCallback(evt => _alignToBase = evt.newValue);
            foldout.Add(align);

            _replaceResult = new Label { style = { whiteSpace = WhiteSpace.Normal, marginTop = 2 } };
            foldout.Add(new Button(ReplaceTargets) { text = "Replace" });
            foldout.Add(_replaceResult);
            return foldout;
        }

        private void ReplaceTargets()
        {
            var pieces = Pieces().ToList();
            var results = new List<GameObject>();
            var message = string.Empty;
            foreach (var piece in pieces)
            {
                var result = BlockoutReplacer.Replace(piece, _artPrefab, _fitMode, _alignToBase);
                message = result.Message;
                if (!result.Success)
                {
                    break;
                }

                results.Add(result.Result);
            }

            _replaceResult.text = results.Count > 1 ? $"Replaced {results.Count} pieces." : message;
            if (results.Count > 0)
            {
                Selection.objects = results.Cast<Object>().ToArray();
            }
        }

        private static void Show(VisualElement element, bool visible)
        {
            element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }

    /// <summary>Inspector of the link left on art that replaced a piece. It offers the way back.</summary>
    [CustomEditor(typeof(BlockoutArtLink))]
    public sealed class BlockoutArtLinkEditor : UnityEditor.Editor
    {
        public override VisualElement CreateInspectorGUI()
        {
            var root = new VisualElement();
            var source = new PropertyField(serializedObject.FindProperty("_source"), "Replaced piece");
            root.Add(source);
            root.Add(new Button(() =>
            {
                var result = BlockoutReplacer.Revert((BlockoutArtLink)target);
                if (result.Success)
                {
                    Selection.activeGameObject = result.Result;
                }
                else
                {
                    Debug.LogWarning("[Studio] " + result.Message);
                }
            }) { text = "Revert to blockout" });
            return root;
        }
    }
}
