using EyesOnTheLight.Core;
using NUnit.Framework;
namespace EyesOnTheLight.Tests
{
    public sealed class HeadsetPanelModelTests
    {
        [Test] public void AnchorHoldsInsideDeadZone()
        {
            var m=new PanelFollowModel(); m.Step(0,0,0,0,0); m.Step(0.1f,0,0,19,1);
            Assert.That(m.X,Is.EqualTo(0)); Assert.That(m.Yaw,Is.EqualTo(0));
        }
        [Test] public void AnchorFollowsUntilInnerThresholdThenHolds()
        {
            var m=new PanelFollowModel(); m.Step(0,0,0,0,0); m.Step(0.3f,0,0,40,0.1f);
            Assert.That(m.Following,Is.True); Assert.That(m.X,Is.InRange(0.01f,0.29f));
            for(int i=0;i<150;i++) m.Step(0.3f,0,0,40,0.02f);
            Assert.That(m.Following,Is.False); Assert.That(m.X,Is.EqualTo(0.3f).Within(0.03f));
        }
        [Test] public void SnapAndWrappedYawAreStable()
        {
            var m=new PanelFollowModel(); m.Step(1,2,3,179,0); m.Step(1,2,3,-179,1);
            Assert.That(m.Yaw,Is.EqualTo(179)); m.Step(4,5,6,70,0,true);
            Assert.That(m.X,Is.EqualTo(4)); Assert.That(m.Yaw,Is.EqualTo(70));
        }
        [Test] public void WristNeedsDwellAndUsesHysteresis()
        {
            var m=new WristReadModel(); Assert.That(m.Step(true,0.5f,0.3f,20,false,0.1f),Is.False);
            Assert.That(m.Step(true,0.5f,0.3f,20,false,0.06f),Is.True);
            Assert.That(m.Step(true,0.65f,0.5f,35,false,0.1f),Is.True);
            Assert.That(m.Step(true,0.71f,0.3f,20,false,0.1f),Is.False);
        }
        [Test] public void WristRejectsLowDistantOffGazeAndDialogue()
        {
            foreach(var v in new[]{new[]{0.61f,0.3f,20f},new[]{0.5f,0.46f,20f},new[]{0.5f,0.3f,31f}})
            { var m=new WristReadModel(); Assert.That(m.Step(true,v[0],v[1],v[2],false,1),Is.False); }
            var d=new WristReadModel(); d.Step(true,0.5f,0.3f,20,false,1);
            Assert.That(d.Step(true,0.5f,0.3f,20,true,1),Is.False);
            Assert.That(d.Step(true,0.5f,0.3f,20,false,0.1f),Is.False);
            Assert.That(d.Step(false,0.5f,0.3f,20,false,1),Is.False);
        }
    }
}
