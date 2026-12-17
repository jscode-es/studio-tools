using System;
using System.Collections.Generic;
using UnityEngine;

namespace Studio.Editor.Modules.LevelDesign
{
    /// <summary>
    /// A set of prefabs to paint with, plus the brush rules that suit them (a rock palette is not painted like grass).
    /// It is an asset, so it is versioned and shared by the whole team.
    /// </summary>
    [CreateAssetMenu(menuName = "Studio/Prefab Palette", fileName = "PP_NewPalette")]
    public sealed class PrefabPalette : ScriptableObject
    {
        public const float MinRadius = 0.25f;
        public const float MaxRadius = 50f;

        [Serializable]
        public sealed class Item
        {
            public GameObject Prefab;

            [Tooltip("How often this prefab is picked compared with the others. Zero never picks it.")]
            [Min(0f)]
            public float Weight = 1f;
        }

        [Tooltip("Scene path of the object that holds what is painted, for example Env/Rocks. Created when needed.")]
        [SerializeField]
        private string _containerPath = "Env/Props";

        [SerializeField]
        private List<Item> _items = new List<Item>();

        [Tooltip("Radius of the brush in metres.")]
        [SerializeField]
        private float _radius = 3f;

        [Tooltip("Prefabs per square metre inside the brush.")]
        [Min(0.001f)]
        [SerializeField]
        private float _density = 0.2f;

        [Tooltip("Closest two painted prefabs may be. Painting over the same area again never crowds it.")]
        [Min(0f)]
        [SerializeField]
        private float _minDistance = 0.5f;

        [Min(0.01f)]
        [SerializeField]
        private float _scaleMin = 0.8f;

        [Min(0.01f)]
        [SerializeField]
        private float _scaleMax = 1.2f;

        [Tooltip("Turns each prefab randomly around its vertical axis.")]
        [SerializeField]
        private bool _randomYaw = true;

        [Tooltip("Largest random lean, in degrees.")]
        [Range(0f, 45f)]
        [SerializeField]
        private float _maxTilt = 5f;

        [Tooltip("0 keeps prefabs upright (trees); 1 makes them perpendicular to the surface (moss, grass).")]
        [Range(0f, 1f)]
        [SerializeField]
        private float _alignToNormal;

        [Tooltip("Moves each prefab along the surface normal. Negative values sink it, for example rocks.")]
        [SerializeField]
        private float _verticalOffset;

        [Tooltip("In Place mode, snap the position to the Blockout Kit grid.")]
        [SerializeField]
        private bool _snapToGrid = true;

        [Tooltip("Along a path: the distance in metres between two prefabs.")]
        [Min(0.1f)]
        [SerializeField]
        private float _pathSpacing = 2f;

        [Tooltip("Along a path: moves every prefab to the right of the path (negative: left), in metres.")]
        [SerializeField]
        private float _pathSideOffset;

        [Tooltip("Along a path: a random shift to either side, up to this many metres.")]
        [Min(0f)]
        [SerializeField]
        private float _pathJitter;

        [Tooltip("Along a path: turns each prefab so its forward axis follows the path (fences, walls, kerbs).")]
        [SerializeField]
        private bool _pathAlign = true;

        [Tooltip("Along a path: extra turn in degrees, for prefabs whose length is along another axis. 90 for a prefab that is long along X.")]
        [Range(-180f, 180f)]
        [SerializeField]
        private float _pathYaw;

        [Tooltip("Along a path: drops each prefab onto the surface below it. Without a surface it falls to the ground at height 0.")]
        [SerializeField]
        private bool _pathSnapToSurface = true;

        [Tooltip("Along a path made of child objects: join the last point to the first.")]
        [SerializeField]
        private bool _pathClosed;

        [Tooltip("Gentlest slope that gets prefabs, in degrees. 0 allows flat ground; raise it for cliffs and rock faces.")]
        [Range(0f, 90f)]
        [SerializeField]
        private float _minSlope;

        [Tooltip("Steepest slope that gets prefabs, in degrees. 90 allows any surface; lower it to keep trees off steep hills.")]
        [Range(0f, 90f)]
        [SerializeField]
        private float _maxSlope = 90f;

        [Tooltip("Only place prefabs between the two heights below (world Y).")]
        [SerializeField]
        private bool _useHeightRange;

        [Tooltip("Lowest world height that gets prefabs, in metres.")]
        [SerializeField]
        private float _minHeight;

        [Tooltip("Highest world height that gets prefabs, in metres.")]
        [SerializeField]
        private float _maxHeight = 100f;

        public string ContainerPath => _containerPath;

        public IReadOnlyList<Item> Items => _items;

        public float Radius => Mathf.Clamp(_radius, MinRadius, MaxRadius);

        public float Density => Mathf.Max(_density, 0.001f);

        public float MinDistance => Mathf.Max(_minDistance, 0f);

        public float ScaleMin => Mathf.Max(_scaleMin, 0.01f);

        public float ScaleMax => Mathf.Max(_scaleMax, 0.01f);

        public bool RandomYaw => _randomYaw;

        public float MaxTilt => Mathf.Clamp(_maxTilt, 0f, 45f);

        public float AlignToNormal => Mathf.Clamp01(_alignToNormal);

        public float VerticalOffset => _verticalOffset;

        public bool SnapToGrid => _snapToGrid;

        public float PathSpacing => Mathf.Max(_pathSpacing, PathSampler.MinSpacing);

        public float PathSideOffset => _pathSideOffset;

        public float PathJitter => Mathf.Max(_pathJitter, 0f);

        public bool PathAlign => _pathAlign;

        public float PathYaw => Mathf.Clamp(_pathYaw, -180f, 180f);

        public bool PathSnapToSurface => _pathSnapToSurface;

        public bool PathClosed => _pathClosed;

        public PlacementMask Mask => new PlacementMask(_minSlope, _maxSlope, _useHeightRange, _minHeight, _maxHeight);

        public void SetRadius(float radius)
        {
            _radius = Mathf.Clamp(radius, MinRadius, MaxRadius);
        }

        /// <summary>Adds a prefab. Returns false for null or for one that is already there.</summary>
        public bool Add(GameObject prefab)
        {
            if (prefab == null || Contains(prefab))
            {
                return false;
            }

            _items.Add(new Item { Prefab = prefab });
            return true;
        }

        public bool Contains(GameObject prefab)
        {
            foreach (var item in _items)
            {
                if (item.Prefab == prefab)
                {
                    return true;
                }
            }

            return false;
        }

        public bool RemoveAt(int index)
        {
            if (index < 0 || index >= _items.Count)
            {
                return false;
            }

            _items.RemoveAt(index);
            return true;
        }

        /// <summary>Items that still point at a prefab. A deleted prefab leaves an empty slot that is skipped.</summary>
        public List<Item> ValidItems()
        {
            var result = new List<Item>();
            foreach (var item in _items)
            {
                if (item != null && item.Prefab != null)
                {
                    result.Add(item);
                }
            }

            return result;
        }
    }
}
