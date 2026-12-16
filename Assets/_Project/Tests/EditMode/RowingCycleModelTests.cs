using System;
using EyesOnTheLight.Boat;
using NUnit.Framework;
namespace EyesOnTheLight.Tests
{
    public sealed class RowingCycleModelTests
    {
        [TestCase(72,0.25f)] [TestCase(72,0.5f)]
        [TestCase(90,0.25f)] [TestCase(90,0.5f)]
        public void ContinuousPathsProduceExactlyOneStrokePerBeat(int hz, float amplitude)
        {
            // Test fore/aft, vertical and equal-component diagonal paths from positions.
            for(int path=0;path<3;path++)
            {
                var m = new RowingCycleModel(); int strokes=0;
                float previous=amplitude;
                for(int frame=1;frame<=hz*10;frame++)
                {
                    float position=amplitude*(float)Math.Cos(2*Math.PI*frame/hz);
                    float v=(position-previous)*hz; previous=position;
                    float y=path==0?0:v, z=path==1?0:v;
                    if(m.Tick(1f/hz,y,z,y,z)) strokes++;
                }
                Assert.That(strokes, Is.EqualTo(10), "Path "+path);
            }
        }
        [TestCase(72)] [TestCase(90)]
        public void ElbowArcsAndAlternatingArmsStillCountOncePerCycle(int hz)
        {
            // 0: down+forward / up+back arc, 1: alternating vertical, 2: alternating arc, 3: mostly vertical arc.
            for (int path = 0; path < 4; path++)
            {
                var m = new RowingCycleModel(); int strokes = 0;
                for (int frame = 1; frame <= hz * 10; frame++)
                {
                    float v = -0.3f * 2f * (float)Math.PI * (float)Math.Sin(2 * Math.PI * (frame - 0.5) / hz);
                    float z = path == 1 ? 0f : path == 3 ? -0.5f * v : -v;
                    float other = path == 1 || path == 2 ? -1f : 1f;
                    if (m.Tick(1f / hz, v, z, v * other, z * other)) strokes++;
                }
                Assert.That(strokes, Is.InRange(10, 11), "Path " + path);
            }
        }
        [Test]
        public void TrackingLossSpikesResetAndSustainedPull()
        {
            var m = new RowingCycleModel();
            for(int i=0;i<90;i++) Assert.That(m.Tick(1f/90f,-2,-2,-2,-2,false,false), Is.False);
            for(int i=0;i<90;i++) Assert.That(m.Tick(1f/90f,-20,-20,-20,-20), Is.False);
            int strokes=0;
            for(int i=0;i<180;i++) if(m.Tick(1f/90f,-2,-2,0,0)) strokes++;
            Assert.That(strokes, Is.EqualTo(1));
            m.Reset();
            Assert.That(m.Tick(float.NaN,-2,-2,-2,-2), Is.False);
        }
    }
}
