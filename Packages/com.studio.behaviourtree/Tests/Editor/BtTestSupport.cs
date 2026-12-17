using System.Collections.Generic;
using Studio.Runtime.AI.BehaviourTree;

namespace Studio.Editor.Modules.BehaviourTree.Tests
{
    /// <summary>A leaf that returns a scripted list of results and counts how it was driven.</summary>
    internal sealed class ScriptedNode : BtNode
    {
        private readonly Queue<BtStatus> _script;
        private readonly BtStatus _fallback;

        public ScriptedNode(params BtStatus[] script)
        {
            _script = new Queue<BtStatus>(script);
            _fallback = script.Length > 0 ? script[script.Length - 1] : BtStatus.Success;
        }

        public int Starts { get; private set; }

        public int Updates { get; private set; }

        public int Stops { get; private set; }

        protected override void OnStart(BtContext context) => Starts++;

        protected override BtStatus OnUpdate(BtContext context)
        {
            Updates++;
            return _script.Count > 0 ? _script.Dequeue() : _fallback;
        }

        protected override void OnStop(BtContext context) => Stops++;
    }

    internal static class BtTestSupport
    {
        /// <summary>Connects the children to the parent and links the node objects, without going through an asset.</summary>
        public static List<BtNode> Link(BtNode parent, params BtNode[] children)
        {
            var nodes = new List<BtNode> { parent };
            foreach (var child in children)
            {
                nodes.Add(child);
                parent.AddChildId(child.Id);
            }

            var index = BtGraph.Index(nodes);
            foreach (var node in nodes)
            {
                node.ResolveChildren(index);
            }

            return nodes;
        }

        public static BtContext Context(float time = 0f, int frame = 0)
        {
            return new BtContext(new Blackboard()) { Time = time, Frame = frame, DeltaTime = 0.02f };
        }
    }
}
