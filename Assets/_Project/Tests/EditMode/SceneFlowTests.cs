using EyesOnTheLight.Flow;
using NUnit.Framework;
using UnityEngine;

namespace EyesOnTheLight.Tests
{
    public sealed class SceneFlowTests
    {
        [Test]
        public void SceneConstantsHaveExactBuildSceneNames()
        {
            Assert.That(SceneNames.S0_Lakeshore, Is.EqualTo("S0_Lakeshore"));
            Assert.That(SceneNames.S1_Boat, Is.EqualTo("S1_Boat"));
            Assert.That(SceneNames.S2_WalkOnWater, Is.EqualTo("S2_WalkOnWater"));
            Assert.That(SceneNames.S3_ReachJesus, Is.EqualTo("S3_ReachJesus"));
            var names = new[] { SceneNames.S0_Lakeshore, SceneNames.S1_Boat,
                SceneNames.S2_WalkOnWater, SceneNames.S3_ReachJesus };
            Assert.That(names, Is.Unique);
            foreach (string name in names) Assert.That(SceneNames.IsValid(name), Is.True);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("s1_boat")]
        [TestCase("SampleScene")]
        public void InvalidNamesDoNotAcquireTransitionGuard(string name)
        {
            var state = new SceneTransitionState();
            Assert.That(SceneNames.IsValid(name), Is.False);
            Assert.That(state.TryBegin(name), Is.False);
            Assert.That(state.IsTransitioning, Is.False);
            Assert.That(state.Destination, Is.Null);
        }

        [Test]
        public void DoubleTransitionIsRejectedUntilFadeInCompletes()
        {
            var state = new SceneTransitionState();
            Assert.That(state.TryBegin(SceneNames.S1_Boat), Is.True);
            Assert.That(state.IsTransitioning, Is.True);
            Assert.That(state.TryBegin(SceneNames.S1_Boat), Is.False);
            Assert.That(state.TryBegin(SceneNames.S2_WalkOnWater), Is.False);
            Assert.That(state.Destination, Is.EqualTo(SceneNames.S1_Boat));
            state.Complete();
            Assert.That(state.IsTransitioning, Is.False);
            Assert.That(state.Destination, Is.Null);
            Assert.That(state.TryBegin(SceneNames.S2_WalkOnWater), Is.True);
        }

        [Test]
        public void ArrivalUsesHorizontalDistanceAndIncludesBoundary()
        {
            Assert.That(WalkOnWaterDirector.IsWithinReach(Vector3.zero, new Vector3(0f, 20f, 1.5f)), Is.True);
            Assert.That(WalkOnWaterDirector.IsWithinReach(Vector3.zero, new Vector3(0f, 0f, 1.501f)), Is.False);
            Assert.That(WalkOnWaterDirector.IsWithinReach(Vector3.zero, Vector3.zero, -1f), Is.False);
        }
    }
}
