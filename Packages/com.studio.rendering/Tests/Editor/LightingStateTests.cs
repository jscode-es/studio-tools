using NUnit.Framework;
using Studio.Runtime.LightingRendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace Studio.Editor.Modules.LightingRendering.Tests
{
    public sealed class LightingStateTests
    {
        private static LightingState Day()
        {
            return new LightingState
            {
                AmbientMode = AmbientMode.Skybox,
                AmbientIntensity = 1f,
                FogEnabled = false,
                FogDensity = 0.01f,
                SunColor = Color.white,
                SunIntensity = 2f,
                SunEuler = new Vector3(50f, 0f, 0f),
                SunShadows = LightShadows.Soft,
            };
        }

        private static LightingState Night()
        {
            return new LightingState
            {
                AmbientMode = AmbientMode.Flat,
                AmbientIntensity = 0.2f,
                FogEnabled = true,
                FogMode = FogMode.Exponential,
                FogDensity = 0.05f,
                SunColor = Color.black,
                SunIntensity = 0f,
                SunEuler = new Vector3(-30f, 0f, 0f),
                SunShadows = LightShadows.None,
            };
        }

        [Test]
        public void Lerp_AtZero_GivesTheFirstState()
        {
            var result = LightingState.Lerp(Day(), Night(), 0f);

            Assert.AreEqual(AmbientMode.Skybox, result.AmbientMode);
            Assert.AreEqual(1f, result.AmbientIntensity, 0.0001f);
            Assert.IsFalse(result.FogEnabled);
            Assert.AreEqual(2f, result.SunIntensity, 0.0001f);
            Assert.AreEqual(LightShadows.Soft, result.SunShadows);
        }

        [Test]
        public void Lerp_AtOne_GivesTheSecondState()
        {
            var result = LightingState.Lerp(Day(), Night(), 1f);

            Assert.AreEqual(AmbientMode.Flat, result.AmbientMode);
            Assert.AreEqual(0.2f, result.AmbientIntensity, 0.0001f);
            Assert.IsTrue(result.FogEnabled);
            Assert.AreEqual(FogMode.Exponential, result.FogMode);
            Assert.AreEqual(0f, result.SunIntensity, 0.0001f);
            Assert.AreEqual(LightShadows.None, result.SunShadows);
        }

        [Test]
        public void Lerp_Halfway_BlendsNumbersAndSwitchesDiscreteValues()
        {
            var result = LightingState.Lerp(Day(), Night(), 0.5f);

            Assert.AreEqual(1f, result.SunIntensity, 0.0001f);
            Assert.AreEqual(0.03f, result.FogDensity, 0.0001f);
            Assert.AreEqual(0.5f, result.SunColor.r, 0.0001f);
            Assert.AreEqual(AmbientMode.Flat, result.AmbientMode);
            Assert.AreEqual(LightShadows.None, result.SunShadows);
        }

        [Test]
        public void Lerp_BeforeTheMiddle_KeepsTheDiscreteValuesOfTheFirstState()
        {
            var result = LightingState.Lerp(Day(), Night(), 0.4f);

            Assert.AreEqual(AmbientMode.Skybox, result.AmbientMode);
            Assert.IsFalse(result.FogEnabled);
            Assert.AreEqual(LightShadows.Soft, result.SunShadows);
        }

        [Test]
        public void Lerp_ClampsTheBlendFactor()
        {
            var below = LightingState.Lerp(Day(), Night(), -3f);
            var above = LightingState.Lerp(Day(), Night(), 7f);

            Assert.AreEqual(2f, below.SunIntensity, 0.0001f);
            Assert.AreEqual(0f, above.SunIntensity, 0.0001f);
        }

        [Test]
        public void Lerp_SunDirectionTakesTheShortestRotation()
        {
            var from = Day();
            var to = Night();
            from.SunEuler = new Vector3(0f, 350f, 0f);
            to.SunEuler = new Vector3(0f, 10f, 0f);

            var result = LightingState.Lerp(from, to, 0.5f);

            var yaw = Mathf.DeltaAngle(0f, result.SunEuler.y);
            Assert.AreEqual(0f, yaw, 0.01f);
        }

        [Test]
        public void Clone_IsIndependentOfTheOriginal()
        {
            var original = Day();
            var copy = original.Clone();
            copy.SunIntensity = 9f;

            Assert.AreEqual(2f, original.SunIntensity, 0.0001f);
        }
    }
}
