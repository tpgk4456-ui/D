using EyesOnTheLight.Flow;
using NUnit.Framework;

namespace EyesOnTheLight.Tests
{
    public sealed class DesktopModeTests
    {
        [Test] public void UsesDesktopWhenNoHeadset() => Assert.IsTrue(DesktopMode.ShouldUseDesktop(false, new string[0]));
        [Test] public void UsesXrWhenHeadsetActive() => Assert.IsFalse(DesktopMode.ShouldUseDesktop(true, new string[0]));
        [Test] public void DesktopFlagForcesDesktop() => Assert.IsTrue(DesktopMode.ShouldUseDesktop(true, new[] { "game.exe", "-desktop" }));
        [Test] public void XrFlagForcesXr() => Assert.IsFalse(DesktopMode.ShouldUseDesktop(false, new[] { "game.exe", "-xr" }));
    }
}
