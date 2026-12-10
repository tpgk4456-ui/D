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
            var inputSettings = InputSystem.settings;
            var previousUpdateMode = inputSettings.updateMode;
            var previousBackgroundBehavior = inputSettings.backgroundBehavior;
            var previousEditorInputBehavior = inputSettings.editorInputBehaviorInPlayMode;
            var previousKeyboard = Keyboard.current;
            Keyboard keyboard = null;
            BailingController bail = null;
            bool previousBailEnabled = false;
            DesktopMode.ForceDesktopForTests = true;
            try
            {
                // Batchmode has no focused Game View. Route the injected keyboard into player
                // updates instead of the editor's separate input state, without relying on focus.
                inputSettings.updateMode = InputSettings.UpdateMode.ProcessEventsInDynamicUpdate;
                inputSettings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                inputSettings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                float deadline = Time.realtimeSinceStartup + 12f;
                while (SceneFlow.Instance != null && SceneFlow.Instance.IsTransitioning && Time.realtimeSinceStartup < deadline)
                    yield return null;
                yield return SceneManager.LoadSceneAsync(SceneNames.S1_Boat);
                yield return null;
                yield return null;
                bail = Object.FindAnyObjectByType<BailingController>();
                Assert.That(bail, Is.Not.Null);
                previousBailEnabled = bail.enabled;
                var rig = Object.FindAnyObjectByType<DesktopRig>();
                Assert.That(rig, Is.Not.Null);
                Assert.That(rig.isActiveAndEnabled, Is.True);
                StoryDirector.Instance.Dialogue.Skip();
                bail.progress.Model.Paused = false;
                // Drive the mission clock explicitly, leaving DesktopRig's real input polling enabled.
                bail.enabled = false;
                bail.Step(40f); bail.Model.SetLevel(0.75f);
                Assert.That(bail.MissionActive, Is.True);
                Assert.That(bail.grab.isSelected, Is.False);
                keyboard = InputSystem.AddDevice<Keyboard>();
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.B));
                yield return null;
                yield return null;
                Assert.That(Keyboard.current, Is.SameAs(keyboard));
                Assert.That(keyboard.bKey.isPressed, Is.True, "Injected B must reach player input before DesktopRig polls it");
                for (int i = 0; i < 132; i++)
                {
                    bail.Step(0.01f);
                    if (i == 0) Assert.That(bail.DesktopBusy, Is.True, "DesktopRig must forward held B to the controller");
                    if (i == 65)
                    {
                        Assert.That(bail.DesktopBusy, Is.False, "The first animation must finish before the 0.7 s repeat");
                        Assert.That(bail.Model.Level, Is.EqualTo(0.75f + 0.66f * 0.012f - 0.15f).Within(0.00001f));
                    }
                    if (i == 72) Assert.That(bail.DesktopBusy, Is.True, "Held B must start the next animation after 0.7 s");
                }
                Assert.That(bail.Model.Level, Is.EqualTo(0.75f + 1.32f * 0.012f - 0.3f).Within(0.00001f));
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                yield return null;
                Assert.That(Keyboard.current, Is.SameAs(keyboard));
                Assert.That(keyboard.bKey.isPressed, Is.False);
                float level = bail.Model.Level;
                for (int i = 0; i < 100; i++) bail.Step(0.01f);
                Assert.That(bail.DesktopBusy, Is.False);
                Assert.That(bail.Model.Level, Is.EqualTo(level + 0.012f).Within(0.00001f));
            }
            finally
            {
                if (bail != null)
                {
                    bail.SetDesktopHeld(false);
                    bail.enabled = previousBailEnabled;
                }
                if (keyboard != null) InputSystem.RemoveDevice(keyboard);
                if (previousKeyboard != null && previousKeyboard.added) previousKeyboard.MakeCurrent();
                inputSettings.updateMode = previousUpdateMode;
                inputSettings.backgroundBehavior = previousBackgroundBehavior;
                inputSettings.editorInputBehaviorInPlayMode = previousEditorInputBehavior;
                DesktopMode.ForceDesktopForTests = previous;
            }
        }
    }
}
