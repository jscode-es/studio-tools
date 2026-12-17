using System.Linq;
using NUnit.Framework;

namespace Studio.Editor.Modules.AnimationTools.Tests
{
    public sealed class ControllerValidatorTests
    {
        private static StateModel State(string name, bool loops = true, bool hasMotion = true)
        {
            var state = new StateModel(name, name) { HasMotion = hasMotion };
            if (hasMotion)
            {
                state.Clips.Add(new ClipModel(name + "Clip", loops));
            }

            return state;
        }

        private static TransitionModel Transition(string from, string to, bool exitTime = true, params ConditionModel[] conditions)
        {
            var transition = new TransitionModel(from, to) { HasExitTime = exitTime, Label = from + " -> " + to };
            transition.Conditions.AddRange(conditions);
            return transition;
        }

        private static ControllerModel Controller(params LayerModel[] layers)
        {
            var model = new ControllerModel("Test");
            model.Layers.AddRange(layers);
            return model;
        }

        private static LayerModel Layer(params StateModel[] states)
        {
            var layer = new LayerModel("Base");
            layer.States.AddRange(states);
            if (states.Length > 0)
            {
                layer.EntryStates.Add(states[0].Path);
            }

            return layer;
        }

        [Test]
        public void ACleanController_HasNoFindings()
        {
            var layer = Layer(State("Idle"), State("Run"));
            layer.Transitions.Add(Transition("Idle", "Run", false, new ConditionModel("Speed", ConditionMode.Greater, 0.1f)));
            layer.Transitions.Add(Transition("Run", "Idle", false, new ConditionModel("Speed", ConditionMode.Less, 0.1f)));
            var controller = Controller(layer);
            controller.Parameters.Add(new ParameterModel("Speed", ParameterKind.Float));

            Assert.AreEqual(0, ControllerValidator.Validate(controller).Count);
        }

        [Test]
        public void AStateWithoutAClip_IsReported_ButAPlaceholderIsNot()
        {
            var layer = Layer(State("Idle"), State("Empty", true, false), State("Attack", false, false));
            layer.Transitions.Add(Transition("Idle", "Empty"));
            layer.Transitions.Add(Transition("Idle", "Attack"));

            var findings = ControllerValidator.Validate(Controller(layer)).Where(f => f.Rule == FindingRule.NoMotion).ToList();

            Assert.AreEqual(1, findings.Count);
            StringAssert.Contains("Attack", findings[0].Message);
        }

        [Test]
        public void AParameterNothingUses_IsAWarning_AndAMissingOneIsAnError()
        {
            var layer = Layer(State("Idle"), State("Run"));
            layer.Transitions.Add(Transition("Idle", "Run", false, new ConditionModel("Ghost", ConditionMode.If, 0f)));
            var controller = Controller(layer);
            controller.Parameters.Add(new ParameterModel("Speed", ParameterKind.Float));

            var findings = ControllerValidator.Validate(controller);

            Assert.AreEqual(FindingSeverity.Warning, findings.Single(f => f.Rule == FindingRule.UnusedParameter).Severity);
            Assert.AreEqual(FindingSeverity.Error, findings.Single(f => f.Rule == FindingRule.MissingParameter).Severity);
        }

        [Test]
        public void AParameterUsedByAStateOrABlendTree_CountsAsUsed()
        {
            var run = State("Run");
            run.ParameterReferences.Add("Speed");
            var layer = Layer(State("Idle"), run);
            layer.Transitions.Add(Transition("Idle", "Run"));
            var controller = Controller(layer);
            controller.Parameters.Add(new ParameterModel("Speed", ParameterKind.Float));

            Assert.AreEqual(0, ControllerValidator.Validate(controller).Count(f => f.Rule == FindingRule.UnusedParameter));
        }

        [Test]
        public void ContradictoryConditions_AreAnError_AndMutedTransitionsAreIgnored()
        {
            var layer = Layer(State("Idle"), State("Run"));
            var bad = Transition("Idle", "Run", false, new ConditionModel("Speed", ConditionMode.Greater, 5f), new ConditionModel("Speed", ConditionMode.Less, 3f));
            var muted = Transition("Run", "Idle", false, new ConditionModel("Speed", ConditionMode.Greater, 5f), new ConditionModel("Speed", ConditionMode.Less, 3f));
            muted.Muted = true;
            layer.Transitions.Add(bad);
            layer.Transitions.Add(muted);
            var controller = Controller(layer);
            controller.Parameters.Add(new ParameterModel("Speed", ParameterKind.Float));

            var findings = ControllerValidator.Validate(controller).Where(f => f.Rule == FindingRule.ContradictoryConditions).ToList();

            Assert.AreEqual(1, findings.Count);
            StringAssert.Contains("Idle -> Run", findings[0].Location);
        }

        [Test]
        public void ATransitionWithNoConditionAndNoExitTime_IsAWarning()
        {
            var layer = Layer(State("Idle"), State("Run"));
            layer.Transitions.Add(Transition("Idle", "Run", false));

            var findings = ControllerValidator.Validate(Controller(layer));

            Assert.AreEqual(1, findings.Count(f => f.Rule == FindingRule.NoConditionNoExitTime));
        }

        [Test]
        public void AStateNothingLeadsTo_IsUnreachable_ButAnyStateAndEntryTargetsAreReachable()
        {
            var layer = Layer(State("Idle"), State("Run"), State("Hit"), State("Lost"));
            layer.Transitions.Add(Transition("Idle", "Run"));
            layer.AnyStateTransitions.Add(Transition(null, "Hit", false, new ConditionModel("Hurt", ConditionMode.If, 0f)));
            var controller = Controller(layer);
            controller.Parameters.Add(new ParameterModel("Hurt", ParameterKind.Trigger));

            var unreachable = ControllerValidator.Validate(controller).Where(f => f.Rule == FindingRule.UnreachableState).ToList();

            Assert.AreEqual(1, unreachable.Count);
            StringAssert.Contains("Lost", unreachable[0].Message);
        }

        [Test]
        public void ExtraTargetsAndExtraEdges_MakeStatesReachable()
        {
            var layer = Layer(State("Idle"), State("Sub/Start"), State("Sub/Other"), State("After"));
            var toMachine = Transition("Idle", "Sub/Start");
            toMachine.ExtraTargets.Add("Sub/Other");
            layer.Transitions.Add(toMachine);
            layer.ExtraEdges.Add(new System.Collections.Generic.KeyValuePair<string, string>("Sub/Start", "After"));

            Assert.AreEqual(0, ControllerValidator.Validate(Controller(layer)).Count(f => f.Rule == FindingRule.UnreachableState));
        }

        [Test]
        public void LoopRules_FollowTheStateName()
        {
            var layer = Layer(State("Idle", false), State("Jump", true), State("Dance", false));
            layer.Transitions.Add(Transition("Idle", "Jump"));
            layer.Transitions.Add(Transition("Idle", "Dance"));

            var findings = ControllerValidator.Validate(Controller(layer));

            Assert.AreEqual(1, findings.Count(f => f.Rule == FindingRule.LoopMissing));
            Assert.AreEqual(FindingSeverity.Info, findings.Single(f => f.Rule == FindingRule.LoopUnexpected).Severity);
        }

        [Test]
        public void ASyncedLayer_IsNotCheckedForItsStates()
        {
            var synced = new LayerModel("Upper") { IsSynced = true };
            synced.States.Add(State("Orphan", true, false));

            Assert.AreEqual(0, ControllerValidator.Validate(Controller(synced)).Count);
        }

        [Test]
        public void AControllerWithoutLayers_IsReported()
        {
            Assert.AreEqual(FindingRule.NoLayers, ControllerValidator.Validate(new ControllerModel("Empty")).Single().Rule);
        }
    }
}
