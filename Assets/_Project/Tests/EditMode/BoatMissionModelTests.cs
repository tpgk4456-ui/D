using EyesOnTheLight.Boat;
using NUnit.Framework;

namespace EyesOnTheLight.Tests
{
    public sealed class BoatMissionModelTests
    {




        [Test]
        public void LightIsInvisibleAt120MetresFadesBeforeApproachingAndNeverComesInside28Metres()
        {
            var light = new LightRevealModel();
            Assert.That(light.Distance, Is.EqualTo(120f));
            Assert.That(light.Brightness, Is.Zero);
            Assert.That(light.FigureOpacity, Is.Zero);
            light.Tick(0.05f);
            Assert.That(light.Brightness, Is.LessThan(0.001f));
            Assert.That(light.Distance, Is.EqualTo(120f));
            light.Tick(3.45f);
            Assert.That(light.Brightness, Is.EqualTo(0.5f).Within(0.001f));
            light.Tick(3.5f);
            Assert.That(light.Brightness, Is.EqualTo(1f));
            Assert.That(light.Distance, Is.EqualTo(120f));
            light.Tick(7f);
            Assert.That(light.Distance, Is.EqualTo(74f).Within(0.001f));
            Assert.That(light.FigureOpacity, Is.Zero);
            light.Tick(7f);
            Assert.That(light.Arrived, Is.True);
            Assert.That(light.Distance, Is.EqualTo(28f));
            Assert.That(light.FigureOpacity, Is.EqualTo(1f));
            light.Tick(1000f);
            Assert.That(light.Distance, Is.EqualTo(28f));
        }

        [Test]
        public void RevealClockPausesAndRejectsInvalidTime()
        {
            var light = new LightRevealModel();
            light.Tick(1f);
            float brightness = light.Brightness;
            light.Tick(100f, true); light.Tick(float.NaN); light.Tick(float.PositiveInfinity); light.Tick(-1f);
            Assert.That(light.Brightness, Is.EqualTo(brightness));
            Assert.That(light.Distance, Is.GreaterThanOrEqualTo(50f));
        }


    }
}
