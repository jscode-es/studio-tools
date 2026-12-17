using UnityEngine;

namespace Studio.Runtime.LevelDesign
{
    /// <summary>
    /// Draws the player's measures in the scene view: the capsule, the jump height, a door and the narrowest passage.
    /// It is only a gizmo helper; nothing is rendered in the game.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Studio/Level Design/Blockout Metrics Reference")]
    public sealed class BlockoutMetricsReference : MonoBehaviour
    {
        [SerializeField]
        private BlockoutMetricsData _metrics = new BlockoutMetricsData();

        public BlockoutMetricsData Metrics
        {
            get => _metrics;
            set => _metrics = value ?? new BlockoutMetricsData();
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            var m = _metrics;
            var origin = transform.position;
            var previousMatrix = Gizmos.matrix;
            Gizmos.matrix = Matrix4x4.TRS(origin, Quaternion.Euler(0f, transform.eulerAngles.y, 0f), Vector3.one);

            // Player capsule.
            Gizmos.color = new Color(0.2f, 0.8f, 1f, 1f);
            var bottom = new Vector3(0f, m.PlayerRadius, 0f);
            var top = new Vector3(0f, Mathf.Max(m.PlayerHeight - m.PlayerRadius, m.PlayerRadius), 0f);
            Gizmos.DrawWireSphere(bottom, m.PlayerRadius);
            Gizmos.DrawWireSphere(top, m.PlayerRadius);
            foreach (var offset in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
            {
                Gizmos.DrawLine(bottom + offset * m.PlayerRadius, top + offset * m.PlayerRadius);
            }

            // Step height and jump height as flat slabs beside the player.
            var slabCentreX = m.PlayerRadius + 0.9f;
            Gizmos.color = new Color(0.4f, 1f, 0.4f, 1f);
            Gizmos.DrawWireCube(new Vector3(slabCentreX, m.StepHeight / 2f, 0f), new Vector3(1f, m.StepHeight, 1f));
            Gizmos.color = new Color(1f, 0.85f, 0.2f, 1f);
            Gizmos.DrawWireCube(new Vector3(slabCentreX + 1.2f, m.JumpHeight / 2f, 0f), new Vector3(1f, m.JumpHeight, 1f));

            // Smallest door the player fits through.
            Gizmos.color = new Color(1f, 0.55f, 0.1f, 1f);
            var doorCentreX = -(m.PlayerRadius + 0.9f + m.MinPassageWidth / 2f);
            Gizmos.DrawWireCube(new Vector3(doorCentreX, m.MinDoorHeight / 2f, 0f), new Vector3(m.MinPassageWidth, m.MinDoorHeight, 0.1f));

            Gizmos.matrix = previousMatrix;
        }
#endif
    }
}
