using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Studio.Runtime.AI.BehaviourTree;

namespace Studio.Editor.Modules.BehaviourTree.Tests
{
    public sealed class BtValidatorTests
    {
        private static List<BtIssue> Validate(List<BtNode> nodes, params BlackboardEntry[] blackboard)
        {
            return BehaviourTreeValidator.Validate(nodes, blackboard);
        }

        private static bool Has(IEnumerable<BtIssue> issues, BtIssueSeverity severity, string text)
        {
            return issues.Any(issue => issue.Severity == severity && issue.Message.Contains(text));
        }

        private static (BtRoot root, List<BtNode> nodes) ValidTree()
        {
            var root = new BtRoot();
            var wait = new BtWait();
            var nodes = new List<BtNode> { root, wait };
            BtGraph.TryConnect(nodes, root.Id, wait.Id, out _);
            return (root, nodes);
        }

        [Test]
        public void AValidTree_HasNoIssues()
        {
            var (_, nodes) = ValidTree();

            Assert.AreEqual(0, Validate(nodes).Count);
        }

        [Test]
        public void ATreeWithoutRoot_IsAnError()
        {
            var issues = Validate(new List<BtNode> { new BtWait() });

            Assert.IsTrue(Has(issues, BtIssueSeverity.Error, "no Root"));
            Assert.IsTrue(BehaviourTreeValidator.HasErrors(issues));
        }

        [Test]
        public void ARootWithoutChild_IsAnError()
        {
            var issues = Validate(new List<BtNode> { new BtRoot() });

            Assert.IsTrue(Has(issues, BtIssueSeverity.Error, "Root has no child"));
        }

        [Test]
        public void TwoRoots_AreAnError()
        {
            var issues = Validate(new List<BtNode> { new BtRoot(), new BtRoot() });

            Assert.IsTrue(Has(issues, BtIssueSeverity.Error, "more than one Root"));
        }

        [Test]
        public void ANodeNotConnectedToTheRoot_IsAWarning()
        {
            var (_, nodes) = ValidTree();
            nodes.Add(new BtLog());

            var issues = Validate(nodes);

            Assert.IsTrue(Has(issues, BtIssueSeverity.Warning, "not connected to the Root"));
            Assert.IsFalse(BehaviourTreeValidator.HasErrors(issues));
        }

        [Test]
        public void ACompositeWithoutChildren_IsAWarning()
        {
            var root = new BtRoot();
            var sequence = new BtSequence();
            var nodes = new List<BtNode> { root, sequence };
            BtGraph.TryConnect(nodes, root.Id, sequence.Id, out _);

            Assert.IsTrue(Has(Validate(nodes), BtIssueSeverity.Warning, "has no children"));
        }

        [Test]
        public void ADecoratorWithoutChild_IsAWarning()
        {
            var root = new BtRoot();
            var inverter = new BtInverter();
            var nodes = new List<BtNode> { root, inverter };
            BtGraph.TryConnect(nodes, root.Id, inverter.Id, out _);

            Assert.IsTrue(Has(Validate(nodes), BtIssueSeverity.Warning, "no child to act on"));
        }

        [Test]
        public void ALeafWithChildren_IsAnError()
        {
            var (_, nodes) = ValidTree();
            var wait = nodes[1];
            wait.AddChildId(nodes[0].Id);

            Assert.IsTrue(Has(Validate(nodes), BtIssueSeverity.Error, "cannot have children"));
        }

        [Test]
        public void ANodeWithTwoParents_IsAnError()
        {
            var root = new BtRoot();
            var sequence = new BtSequence();
            var other = new BtSequence();
            var shared = new BtWait();
            var nodes = new List<BtNode> { root, sequence, other, shared };
            BtGraph.TryConnect(nodes, root.Id, sequence.Id, out _);
            BtGraph.TryConnect(nodes, sequence.Id, other.Id, out _);
            sequence.AddChildId(shared.Id);
            other.AddChildId(shared.Id);

            Assert.IsTrue(Has(Validate(nodes), BtIssueSeverity.Error, "more than one parent"));
        }

        [Test]
        public void ALoop_IsAnError_AndDoesNotHangTheValidator()
        {
            var root = new BtRoot();
            var a = new BtSequence();
            var b = new BtSequence();
            var nodes = new List<BtNode> { root, a, b };
            BtGraph.TryConnect(nodes, root.Id, a.Id, out _);
            BtGraph.TryConnect(nodes, a.Id, b.Id, out _);
            b.AddChildId(a.Id);

            Assert.IsTrue(Has(Validate(nodes), BtIssueSeverity.Error, "loop"));
        }

        [Test]
        public void AChildThatNoLongerExists_IsAnError()
        {
            var (root, nodes) = ValidTree();
            nodes.RemoveAt(1);

            Assert.IsTrue(Has(Validate(nodes), BtIssueSeverity.Error, "no longer exists"));
            Assert.AreEqual(1, root.ChildIds.Count);
        }

        [Test]
        public void ANullNode_IsAnErrorInsteadOfACrash()
        {
            var (_, nodes) = ValidTree();
            nodes.Add(null);

            Assert.IsTrue(Has(Validate(nodes), BtIssueSeverity.Error, "type no longer exists"));
        }

        [Test]
        public void ABlackboardKeyThatIsNotDeclared_IsAWarning()
        {
            var root = new BtRoot();
            var check = new BtHasValue();
            var nodes = new List<BtNode> { root, check };
            BtGraph.TryConnect(nodes, root.Id, check.Id, out _);

            Assert.IsTrue(Has(Validate(nodes), BtIssueSeverity.Warning, "not declared in the blackboard"));
            Assert.AreEqual(0, Validate(nodes, new BlackboardEntry { Name = "target" }).Count);
        }

        [Test]
        public void DuplicatedAndUnnamedBlackboardEntries_AreErrors()
        {
            var (_, nodes) = ValidTree();

            var issues = Validate(
                nodes,
                new BlackboardEntry { Name = "a" },
                new BlackboardEntry { Name = "a" },
                new BlackboardEntry { Name = " " });

            Assert.IsTrue(Has(issues, BtIssueSeverity.Error, "twice"));
            Assert.IsTrue(Has(issues, BtIssueSeverity.Error, "no name"));
        }

        [Test]
        public void TheNodesOwnProblems_AreReportedAsWarnings()
        {
            var root = new BtRoot();
            var cooldown = new BtCooldown { Seconds = 0f };
            var wait = new BtWait();
            var nodes = new List<BtNode> { root, cooldown, wait };
            BtGraph.TryConnect(nodes, root.Id, cooldown.Id, out _);
            BtGraph.TryConnect(nodes, cooldown.Id, wait.Id, out _);

            Assert.IsTrue(Has(Validate(nodes), BtIssueSeverity.Warning, "does nothing"));
        }

        [Test]
        public void ATriggerWithoutAName_IsAWarning()
        {
            var root = new BtRoot();
            var trigger = new BtTrigger { TriggerName = " " };
            var nodes = new List<BtNode> { root, trigger };
            BtGraph.TryConnect(nodes, root.Id, trigger.Id, out _);

            Assert.IsTrue(Has(Validate(nodes), BtIssueSeverity.Warning, "no name"));
        }
    }
}
