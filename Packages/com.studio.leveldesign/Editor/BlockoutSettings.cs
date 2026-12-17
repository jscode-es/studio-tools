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

        /// <summary>Raised when the default palette changes, so a palette saved earlier is replaced.</summary>
        public const int CurrentPaletteVersion = 2;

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

        [Tooltip("The grey every piece starts with. Change it and every piece that has no colour of its own follows.")]
        [SerializeField]
        private Color _baseColor = new Color(0.62f, 0.62f, 0.62f, 1f);

        [Tooltip("How opaque zones and triggers are. They are see-through volumes, so they never reach 1.")]
        [Range(0.05f, 0.9f)]
        [SerializeField]
        private float _volumeOpacity = 0.35f;

        [Tooltip("Colours the team can pick from. Click one in the Blockout Kit to colour new and selected pieces.")]
        [SerializeField]
        private List<PaletteColor> _palette = DefaultPalette();

        // Zero on purpose: a settings file written before palettes were versioned has no value and gets the new palette.
        [SerializeField]
        private int _paletteVersion;

        [Tooltip("The player's measures. They drive the warnings and the reference gizmo.")]
        [SerializeField]
        private BlockoutMetricsData _metrics = new BlockoutMetricsData();

        public float GridSize => Mathf.Max(_gridSize, MinGridSize);

        public string MaterialFolder => string.IsNullOrWhiteSpace(_materialFolder) ? "Assets/_Project/Art/Materials/Blockout" : _materialFolder.Trim().TrimEnd('/');

        public string RootName => string.IsNullOrWhiteSpace(_rootName) ? "Blockout" : _rootName.Trim();

        /// <summary>The grey every piece starts with.</summary>
        public Color BaseColor => new Color(_baseColor.r, _baseColor.g, _baseColor.b, 1f);

        /// <summary>Opacity of zones and triggers.</summary>
        public float VolumeOpacity => Mathf.Clamp(_volumeOpacity, 0.05f, 0.9f);

        /// <summary>The colours to pick from. A palette saved by an older version is replaced by the current default once.</summary>
        public IReadOnlyList<PaletteColor> Palette
        {
            get
            {
                if (_paletteVersion < CurrentPaletteVersion)
                {
                    _palette = DefaultPalette();
                    _paletteVersion = CurrentPaletteVersion;
                    Save(true);
                }

                return _palette;
            }
        }

        public BlockoutMetricsData Metrics => _metrics;

        /// <summary>
        /// Colour a piece has when it has none of its own. Every role shares the base grey; zones and triggers are the
        /// same grey, see-through.
        /// </summary>
        public Color GetRoleColor(BlockoutRole role)
        {
            var colour = BaseColor;
            if (role == BlockoutRole.Zone || role == BlockoutRole.Trigger)
            {
                colour.a = VolumeOpacity;
            }

            return colour;
        }

        public void SaveSettings()
        {
            Save(true);
        }

        /// <summary>The palette a new project starts with: greys, warm, green, cool and violet colours.</summary>
        public static List<PaletteColor> DefaultPalette()
        {
            return new List<PaletteColor>
            {
                Entry("White", 0.95f, 0.95f, 0.95f),
                Entry("Light grey", 0.78f, 0.78f, 0.78f),
                Entry("Mid grey", 0.5f, 0.5f, 0.5f),
                Entry("Dark grey", 0.3f, 0.3f, 0.3f),
                Entry("Black", 0.12f, 0.12f, 0.12f),
                Entry("Red", 0.86f, 0.2f, 0.2f),
                Entry("Orange", 0.95f, 0.5f, 0.1f),
                Entry("Amber", 0.98f, 0.7f, 0.1f),
                Entry("Yellow", 0.95f, 0.85f, 0.2f),
                Entry("Sand", 0.82f, 0.72f, 0.52f),
                Entry("Brown", 0.5f, 0.33f, 0.2f),
                Entry("Lime", 0.6f, 0.85f, 0.2f),
                Entry("Green", 0.2f, 0.7f, 0.3f),
                Entry("Forest", 0.12f, 0.45f, 0.25f),
                Entry("Olive", 0.5f, 0.55f, 0.2f),
                Entry("Teal", 0.15f, 0.65f, 0.62f),
                Entry("Cyan", 0.2f, 0.8f, 0.9f),
                Entry("Sky", 0.45f, 0.7f, 0.95f),
                Entry("Blue", 0.2f, 0.45f, 0.9f),
                Entry("Navy", 0.12f, 0.2f, 0.5f),
                Entry("Indigo", 0.35f, 0.3f, 0.8f),
                Entry("Purple", 0.6f, 0.35f, 0.85f),
                Entry("Magenta", 0.85f, 0.25f, 0.7f),
                Entry("Pink", 0.95f, 0.55f, 0.7f),
            };
        }

        private static PaletteColor Entry(string name, float r, float g, float b)
        {
            return new PaletteColor { Name = name, Color = new Color(r, g, b, 1f) };
        }
    }
}
