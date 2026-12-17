using System;
using System.Collections.Generic;
using Studio.Runtime.LevelDesign;
using UnityEditor;
using UnityEngine;

namespace Studio.Editor.Modules.LevelDesign
{
    /// <summary>
    /// Per-project settings of the Blockout Kit, stored in <c>ProjectSettings/StudioBlockout.asset</c> so the whole team
    /// shares the same grid, colours and player measures.
    /// </summary>
    [FilePath("ProjectSettings/StudioBlockout.asset", FilePathAttribute.Location.ProjectFolder)]
    public sealed class BlockoutSettings : ScriptableSingleton<BlockoutSettings>
    {
        public const float MinGridSize = 0.05f;

        [Serializable]
        public struct PaletteColor
        {
            public string Name;
            public Color Color;
        }

        [Tooltip("Size of one grid cell in metres. Pieces snap to it and the grid texture is drawn with it.")]
        [SerializeField]
        private float _gridSize = 1f;

        [Tooltip("Folder where the blockout materials are created.")]
        [SerializeField]
        private string _materialFolder = "Assets/_Project/Art/Materials/Blockout";

        [Tooltip("Name of the scene object that holds the placed pieces.")]
        [SerializeField]
        private string _rootName = "Blockout";

        [SerializeField]
        private Color _floorColor = new Color(0.72f, 0.72f, 0.72f, 1f);

        [SerializeField]
        private Color _wallColor = new Color(0.58f, 0.58f, 0.58f, 1f);

        [SerializeField]
        private Color _coverColor = new Color(0.85f, 0.85f, 0.85f, 1f);

        [SerializeField]
        private Color _interactiveColor = new Color(0.95f, 0.5f, 0.1f, 1f);

        [SerializeField]
        private Color _zoneColor = new Color(0.2f, 0.8f, 0.3f, 0.35f);

        [SerializeField]
        private Color _triggerColor = new Color(0.9f, 0.15f, 0.15f, 0.35f);

        [SerializeField]
        private Color _genericColor = new Color(0.62f, 0.62f, 0.62f, 1f);

        [Tooltip("Extra colours the team can pick from, for example to mark a path or an area.")]
        [SerializeField]
        private List<PaletteColor> _palette = new List<PaletteColor>
        {
            new PaletteColor { Name = "Blue", Color = new Color(0.25f, 0.5f, 0.95f, 1f) },
            new PaletteColor { Name = "Yellow", Color = new Color(0.95f, 0.8f, 0.2f, 1f) },
            new PaletteColor { Name = "Purple", Color = new Color(0.6f, 0.35f, 0.85f, 1f) },
            new PaletteColor { Name = "Teal", Color = new Color(0.2f, 0.75f, 0.7f, 1f) },
        };

        [Tooltip("The player's measures. They drive the warnings and the reference gizmo.")]
        [SerializeField]
        private BlockoutMetricsData _metrics = new BlockoutMetricsData();

        public float GridSize => Mathf.Max(_gridSize, MinGridSize);

        public string MaterialFolder => string.IsNullOrWhiteSpace(_materialFolder) ? "Assets/_Project/Art/Materials/Blockout" : _materialFolder.Trim().TrimEnd('/');

        public string RootName => string.IsNullOrWhiteSpace(_rootName) ? "Blockout" : _rootName.Trim();

        public IReadOnlyList<PaletteColor> Palette => _palette;

        public BlockoutMetricsData Metrics => _metrics;

        public Color GetRoleColor(BlockoutRole role)
        {
            switch (role)
            {
                case BlockoutRole.Floor: return _floorColor;
                case BlockoutRole.Wall: return _wallColor;
                case BlockoutRole.Cover: return _coverColor;
                case BlockoutRole.Interactive: return _interactiveColor;
                case BlockoutRole.Zone: return _zoneColor;
                case BlockoutRole.Trigger: return _triggerColor;
                default: return _genericColor;
            }
        }

        public void SaveSettings()
        {
            Save(true);
        }
    }
}
