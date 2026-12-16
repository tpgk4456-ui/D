using EyesOnTheLight.Obstacles;
using NUnit.Framework;
using UnityEngine;

namespace EyesOnTheLight.Tests
{
    // No scene/native objects: also executed by the offline .NET harness using production math.
    public sealed class DodgeableHazardGeometryTests
    {
        private static float Walk(ArmSwingModel model, string response, float time) =>
            model.Tick(.01f, 0f, 0f, 1f, false,
                response == "continue" || (response == "stop" ? time <= .7f : time > .7f));
        private static ArmSwingModel Model(string response)
        {
            var model = new ArmSwingModel();
            if (response != "react") model.Tick(2f, 0f, 0f, 1f, false, true);
            return model;
        }
        [TestCase("continue")]
        [TestCase("stop")]
        [TestCase("react")]
        public void LightningHasNaturalForwardEscapeWithSevenTenthsReaction(string response)
        {
            float centre = ObstacleJudge.PredictDistance(response == "react" ? 0f : 4.2f, 1.3f);
            float z = 0f; var model = Model(response); var history = new PoseHistory();
            for (int frame = 0; frame <= 256; frame++)
            {
                float time = frame * .01f;
                if (frame > 0) z += Walk(model, response, time) * .01f;
                history.Add(new PoseSample { time = time, worldHead = new Vector3(0f, 1.7f, z),
                    headTracked = true, leftTracked = true, rightTracked = true });
            }
            var result = ObstacleJudge.Lightning(history, 2.5f, Vector3.forward * centre, 2.2f, true);
            Assert.That(result.trackingLost, Is.False); Assert.That(result.dodged, Is.True);
            Assert.That(result.clearance, Is.GreaterThan(.1f));
        }
        [TestCase("continue")]
        [TestCase("stop")]
        [TestCase("react")]
        public void SideWaveSweptBodyHasNaturalForwardEscapeWithSevenTenthsReaction(string response)
        {
            float centre = ObstacleJudge.PredictDistance(response == "react" ? 0f : 4.2f, 1.3f, 3.2f);
            var model = Model(response); float z = 0f, oldZ = 0f, oldX = -12f; bool touched = false;
            for (int frame = 1; frame <= 430; frame++)
            {
                float time = frame * .01f; z += Walk(model, response, time) * .01f;
                float x = Mathf.Lerp(-12f, 12f, Mathf.Clamp01((time - 2.5f) / 1.8f));
                if (time > 2.5f) touched |= ObstacleJudge.SweptRectangle(new Vector2(-oldX, oldZ - centre),
                    new Vector2(-x, z - centre), new Vector2(.52f, 1.72f), out _, out _);
                oldX = x; oldZ = z;
            }
            Assert.That(touched, Is.False);
        }
        [Test]
        public void StandingInTheMarkedAreaIsNotForgivenByWorldSpaceGeometry()
        {
            var history = new PoseHistory();
            for (int i = 0; i <= 30; i++) history.Add(new PoseSample { time = 2.3f + i * .01f,
                worldHead = new Vector3(0f, 1.7f, 8f), headTracked = true, leftTracked = true, rightTracked = true });
            Assert.That(ObstacleJudge.Lightning(history, 2.5f, Vector3.forward * 8f, 2.2f, true).dodged, Is.False);
            Assert.That(ObstacleJudge.SweptRectangle(new Vector2(12f, 0f), new Vector2(-12f, 0f),
                new Vector2(.52f, 1.72f), out _, out _), Is.True);
        }
    }
}
