using System.Collections.Generic;
using UnityEngine;

namespace Studio.Runtime.Dialogue
{
    /// <summary>
    /// A conversation: a set of nodes that point to each other, starting at <see cref="StartNodeId"/>. Create one with
    /// <c>Assets &gt; Create &gt; Studio &gt; Dialogue</c> or from the Dialogue and Quests window.
    /// </summary>
    [CreateAssetMenu(fileName = "Dialogue", menuName = "Studio/Dialogue", order = 0)]
    public sealed class DialogueGraph : ScriptableObject
    {
        [Tooltip("The id used to start this dialogue from code and from the console, such as 'innkeeper-greeting'.")]
        [SerializeField] private string _id = string.Empty;
        [SerializeField] private string _title = string.Empty;
        [Tooltip("The id of the first node.")]
        [SerializeField] private string _startNodeId = string.Empty;
        [Tooltip("The Unity Localization string table that holds the keys of the lines. Empty means the texts are used as written.")]
        [SerializeField] private string _localizationTable = string.Empty;
        [SerializeField] private List<DialogueNode> _nodes = new List<DialogueNode>();

        public string Id => _id;

        public string Title => string.IsNullOrEmpty(_title) ? name : _title;

        public string StartNodeId => _startNodeId;

        public string LocalizationTable => _localizationTable;

        public IReadOnlyList<DialogueNode> Nodes => _nodes;

        public bool TryGetNode(string id, out DialogueNode node)
        {
            node = null;
            if (string.IsNullOrEmpty(id))
            {
                return false;
            }

            for (var i = 0; i < _nodes.Count; i++)
            {
                if (_nodes[i] != null && _nodes[i].Id == id)
                {
                    node = _nodes[i];
                    return true;
                }
            }

            return false;
        }

        /// <summary>Sets everything at once. Used by the editor tools and by tests.</summary>
        public void Configure(string id, string title, string startNodeId, IEnumerable<DialogueNode> nodes, string localizationTable = null)
        {
            _id = id ?? string.Empty;
            _title = title ?? string.Empty;
            _startNodeId = startNodeId ?? string.Empty;
            _localizationTable = localizationTable ?? string.Empty;
            _nodes = nodes != null ? new List<DialogueNode>(nodes) : new List<DialogueNode>();
        }

        /// <summary>Adds a node with a free id and returns it. The first node added becomes the start.</summary>
        public DialogueNode AddNode(DialogueNodeType type)
        {
            var node = new DialogueNode(FreeId(type), type);
            _nodes.Add(node);
            if (string.IsNullOrEmpty(_startNodeId))
            {
                _startNodeId = node.Id;
            }

            return node;
        }

        public void SetIdentity(string id, string title)
        {
            _id = id ?? string.Empty;
            _title = title ?? string.Empty;
        }

        private string FreeId(DialogueNodeType type)
        {
            var prefix = type.ToString().ToLowerInvariant();
            for (var i = 1; i < 10000; i++)
            {
                var candidate = prefix + "-" + i;
                if (!TryGetNode(candidate, out _))
                {
                    return candidate;
                }
            }

            return prefix + "-" + _nodes.Count;
        }
    }
}
