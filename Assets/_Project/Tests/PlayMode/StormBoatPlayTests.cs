using System.Collections;
using EyesOnTheLight.Boat;
using EyesOnTheLight.Flow;
using EyesOnTheLight.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EyesOnTheLight.Tests
{
    public sealed class StormBoatPlayTests
    {
        [UnityTest, Timeout(20000)]
        public IEnumerator HeldKeyboardBUsesRepeatAndReleaseStopsNewAnimations()
        {
            bool previous = DesktopMode.ForceDesktopForTests;
            Keyboard keyboard = null;
            DesktopMode.ForceDesktopForTests = true;
            try
            {
                float deadline = Time.realtimeSinceStartup + 12f;
                while (SceneFlow.Instance != null && SceneFlow.Instance.IsTransitioning && Time.realtimeSinceStartup < deadline)
                    yield return null;
                yield return SceneManager.LoadSceneAsync(SceneNames.S1_Boat);
                yield return null;
                yield return null;
                var bail = Object.FindAnyObjectByType<BailingController>();
                Assert.That(Object.FindAnyObjectByType<DesktopRig>(), Is.Not.Null);
                StoryDirector.Instance.Dialogue.Skip();
                bail.progress.Model.Paused = false;
                // Drive the mission clock explicitly, leaving DesktopRig's real input polling enabled.
                bail.enabled = false;
                bail.Step(40f); bail.Model.SetLevel(0.75f);
                keyboard = InputSystem.AddDevice<Keyboard>();
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.B));
                yield return null;
                yield return null;
                for (int i = 0; i < 132; i++) bail.Step(0.01f);
                Assert.That(bail.Model.Level, Is.EqualTo(0.75f + 1.32f * 0.012f - 0.3f).Within(0.00001f));
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                yield return null;
                float level = bail.Model.Level;
                for (int i = 0; i < 100; i++) bail.Step(0.01f);
                Assert.That(bail.DesktopBusy, Is.False);
                Assert.That(bail.Model.Level, Is.EqualTo(level + 0.012f).Within(0.00001f));
                bail.enabled = true;
            }
            finally
            {
                if (keyboard != null) InputSystem.RemoveDevice(keyboard);
                DesktopMode.ForceDesktopForTests = previous;
            }
        }
    }
}
