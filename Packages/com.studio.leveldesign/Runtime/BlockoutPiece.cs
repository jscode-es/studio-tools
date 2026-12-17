using UnityEngine;

namespace Studio.Runtime.LevelDesign
{
    /// <summary>
    /// A greybox piece with a real size in metres. The mesh is generated from the shape and size, so resizing never
    /// distorts it and the world-space grid shader keeps its cells square.
    /// </summary>
    /// <remarks>
    /// The mesh is not saved with the scene: it is rebuilt every time the component is enabled. Keep the transform
    /// scale at one and change <see cref="Size"/> instead; the editor offers a button to bake an existing scale.
    /// </remarks>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    [AddComponentMenu("Studio/Level Design/Blockout Piece")]
    public sealed class BlockoutPiece : MonoBehaviour
    {
        private static readonly int s_baseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField]
        private BlockoutShape _shape = BlockoutShape.Box;

        [SerializeField]
        private Vector3 _size = new Vector3(4f, 3f, 0.2f);

        [SerializeField]
        private BlockoutRole _role = BlockoutRole.Wall;

        [Tooltip("The colour shown in the scene. Follows the role unless Use Custom Colour is on.")]
        [SerializeField]
        private Color _color = new Color(0.62f, 0.62f, 0.62f, 1f);

        [Tooltip("Keeps this piece's own colour instead of the colour of its role.")]
        [SerializeField]
        private bool _useCustomColor;

        [Range(1, BlockoutMeshParameters.MaxSteps)]
        [SerializeField]
        private int _steps = 8;

        [Range(BlockoutMeshParameters.MinSegments, BlockoutMeshParameters.MaxSegments)]
        [SerializeField]
        private int _cylinderSegments = 24;

        [SerializeField]
        private float _openingWidth = 1.2f;

        [SerializeField]
        private float _openingHeight = 2.2f;

        [Tooltip("Height of the bottom of the opening. Zero makes a door; anything above makes a window.")]
        [SerializeField]
        private float _openingSill;

        [SerializeField]
        private bool _generateCollider = true;

        [SerializeField, HideInInspector]
        private Collider _collider;

        private Mesh _mesh;
        private MeshFilter _meshFilter;
        private MeshRenderer _meshRenderer;
        private MaterialPropertyBlock _block;

#if UNITY_EDITOR
        private bool _rebuildQueued;
#endif

        public BlockoutShape Shape
        {
            get => _shape;
            set
            {
                _shape = value;
                Rebuild();
            }
        }

        /// <summary>Size in metres: x is the width, y the height and z the depth.</summary>
        public Vector3 Size
        {
            get => _size;
            set
            {
                _size = value;
                Rebuild();
            }
        }

        /// <summary>Size in metres once the transform scale is taken into account.</summary>
        public Vector3 WorldSize
        {
            get
            {
                var scale = transform.lossyScale;
                return new Vector3(_size.x * Mathf.Abs(scale.x), _size.y * Mathf.Abs(scale.y), _size.z * Mathf.Abs(scale.z));
            }
        }

        public BlockoutRole Role
        {
            get => _role;
            set
            {
                _role = value;
                Rebuild();
            }
        }

        public Color Color
        {
            get => _color;
            set
            {
                _color = value;
                ApplyColor();
            }
        }

        /// <summary>True when the colour was chosen by hand and must not follow the role.</summary>
        public bool UseCustomColor
        {
            get => _useCustomColor;
            set => _useCustomColor = value;
        }

        /// <summary>Gives the piece a colour of its own, independent of its role.</summary>
        public void SetCustomColor(Color color)
        {
            _useCustomColor = true;
            Color = color;
        }

        public int Steps => _steps;

        public int CylinderSegments => _cylinderSegments;

        public float OpeningWidth => _openingWidth;

        public float OpeningHeight => _openingHeight;

        public float OpeningSill => _openingSill;

        public bool GenerateCollider
        {
            get => _generateCollider;
            set
            {
                _generateCollider = value;
                Rebuild();
            }
        }

        /// <summary>Whether the piece blocks movement. Zones and triggers are see-through volumes.</summary>
        public bool IsVolume => _role == BlockoutRole.Zone || _role == BlockoutRole.Trigger;

        /// <summary>The generated mesh, or null while the piece is disabled.</summary>
        public Mesh Mesh => _mesh;

        /// <summary>Bounds of the piece in its own space.</summary>
        public Bounds LocalBounds => new Bounds(new Vector3(0f, _size.y / 2f, 0f), _size);

        public BlockoutMeshParameters BuildParameters()
        {
            return new BlockoutMeshParameters(_shape, _size, _steps, _cylinderSegments, _openingWidth, _openingHeight, _openingSill);
        }

        /// <summary>Sets the stairs' step count.</summary>
        public void SetSteps(int steps)
        {
            _steps = Mathf.Clamp(steps, 1, BlockoutMeshParameters.MaxSteps);
            Rebuild();
        }

        public void SetCylinderSegments(int segments)
        {
            _cylinderSegments = Mathf.Clamp(segments, BlockoutMeshParameters.MinSegments, BlockoutMeshParameters.MaxSegments);
            Rebuild();
        }

        /// <summary>Sets the opening of a wall. A sill of zero makes a door.</summary>
        public void SetOpening(float width, float height, float sill)
        {
            _openingWidth = width;
            _openingHeight = height;
            _openingSill = sill;
            Rebuild();
        }

        /// <summary>Sets shape and size together, rebuilding only once.</summary>
        public void Configure(BlockoutShape shape, Vector3 size)
        {
            _shape = shape;
            _size = size;
            Rebuild();
        }

        /// <summary>Regenerates the mesh, the collider and the colour from the current values.</summary>
        public void Rebuild()
        {
            if (!isActiveAndEnabled)
            {
                return;
            }

            CacheComponents();
            if (_mesh == null)
            {
                _mesh = new Mesh { name = "Blockout " + _shape, hideFlags = HideFlags.HideAndDontSave };
            }

            BlockoutMeshBuilder.Build(BuildParameters()).ApplyTo(_mesh);
            _meshFilter.sharedMesh = _mesh;
            UpdateCollider();
            ApplyColor();
        }

        private void OnEnable()
        {
            Rebuild();
        }

        private void OnDisable()
        {
            if (_meshFilter != null && _meshFilter.sharedMesh == _mesh)
            {
                _meshFilter.sharedMesh = null;
            }

            if (_collider is MeshCollider meshCollider && meshCollider.sharedMesh == _mesh)
            {
                meshCollider.sharedMesh = null;
            }

            DestroyUnityObject(_mesh);
            _mesh = null;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            _size = new Vector3(
                Mathf.Max(_size.x, BlockoutMeshParameters.MinSize),
                Mathf.Max(_size.y, BlockoutMeshParameters.MinSize),
                Mathf.Max(_size.z, BlockoutMeshParameters.MinSize));

            // Components cannot be added or destroyed from OnValidate, so the rebuild waits for the editor to be idle.
            if (_rebuildQueued)
            {
                return;
            }

            _rebuildQueued = true;
            UnityEditor.EditorApplication.delayCall += RebuildAfterValidate;
        }

        private void RebuildAfterValidate()
        {
            _rebuildQueued = false;
            if (this != null)
            {
                Rebuild();
            }
        }
#endif

        private void CacheComponents()
        {
            if (_meshFilter == null)
            {
                _meshFilter = GetComponent<MeshFilter>();
            }

            if (_meshRenderer == null)
            {
                _meshRenderer = GetComponent<MeshRenderer>();
            }
        }

        private void ApplyColor()
        {
            CacheComponents();
            if (_meshRenderer == null)
            {
                return;
            }

            if (_block == null)
            {
                _block = new MaterialPropertyBlock();
            }

            _meshRenderer.GetPropertyBlock(_block);
            _block.SetColor(s_baseColorId, _color);
            _meshRenderer.SetPropertyBlock(_block);
        }

        private void UpdateCollider()
        {
            if (!_generateCollider)
            {
                RemoveCollider();
                return;
            }

            if (IsVolume)
            {
                var box = _collider as BoxCollider;
                if (box == null)
                {
                    RemoveCollider();
                    box = gameObject.AddComponent<BoxCollider>();
                    _collider = box;
                }

                var bounds = LocalBounds;
                box.center = bounds.center;
                box.size = bounds.size;
                box.isTrigger = true;
                return;
            }

            var meshCollider = _collider as MeshCollider;
            if (meshCollider == null)
            {
                RemoveCollider();
                meshCollider = gameObject.AddComponent<MeshCollider>();
                _collider = meshCollider;
            }

            meshCollider.sharedMesh = null;
            meshCollider.sharedMesh = _mesh;
        }

        private void RemoveCollider()
        {
            if (_collider != null)
            {
                DestroyUnityObject(_collider);
            }

            _collider = null;
        }

        private static void DestroyUnityObject(Object target)
        {
            if (target == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(target);
            }
            else
            {
                DestroyImmediate(target);
            }
        }
    }
}
