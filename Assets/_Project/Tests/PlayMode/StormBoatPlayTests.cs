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
        private bool previousDesktop;
        private float previousTimeScale;
        private InputSettings.UpdateMode previousUpdateMode;
        private InputSettings.BackgroundBehavior previousBackground;
        private InputSettings.EditorInputBehaviorInPlayMode previousEditorInput;
        private Keyboard keyboard, previousKeyboard;
        private CursorLockMode previousCursor;
        private bool previousCursorVisible;

        [SetUp]
        public void SetUp()
        {
            previousDesktop = DesktopMode.ForceDesktopForTests;
            previousTimeScale = Time.timeScale;
            previousKeyboard = Keyboard.current;
            previousCursor = Cursor.lockState;
            previousCursorVisible = Cursor.visible;
            var settings = InputSystem.settings;
            previousUpdateMode = settings.updateMode;
            previousBackground = settings.backgroundBehavior;
            previousEditorInput = settings.editorInputBehaviorInPlayMode;
            settings.updateMode = InputSettings.UpdateMode.ProcessEventsInDynamicUpdate;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            DesktopMode.ForceDesktopForTests = true;
            Time.timeScale = 1f;
            keyboard = InputSystem.AddDevice<Keyboard>();
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
                if (previousKeyboard != null && previousKeyboard.added) previousKeyboard.MakeCurrent();
            }
            finally
            {
                var settings = InputSystem.settings;
                settings.updateMode = previousUpdateMode;
                settings.backgroundBehavior = previousBackground;
                settings.editorInputBehaviorInPlayMode = previousEditorInput;
                DesktopMode.ForceDesktopForTests = previousDesktop;
                Time.timeScale = previousTimeScale;
                Cursor.lockState = previousCursor;
                Cursor.visible = previousCursorVisible;
            }
        }

        private static IEnumerator LoadBoat()
        {
            float deadline = Time.realtimeSinceStartup + 12f;
            while (SceneFlow.Instance != null && SceneFlow.Instance.IsTransitioning && Time.realtimeSinceStartup < deadline)
                yield return null;
            yield return SceneManager.LoadSceneAsync(SceneNames.S1_Boat);
            yield return null;
            yield return null;
            StoryDirector.Instance.Dialogue.Skip();
        }

        [UnityTest, Timeout(20000)]
        public IEnumerator RealHeldQECounterLeanWorksAtAnyLookYawAndReleaseClearsInput()
        {
            yield return LoadBoat();
            var balance = Object.FindAnyObjectByType<BalanceController>();
            var rig = Object.FindAnyObjectByType<DesktopRig>();
            Assert.That(balance, Is.Not.Null);
            Assert.That(rig.isActiveAndEnabled, Is.True);
            Assert.That(GameObject.Find("Wooden Bailing Bucket"), Is.Null);
            Assert.That(GameObject.Find("Water Inside Hull"), Is.Null);
            balance.enabled = false; // deterministic mission time, with real DesktopRig polling
            balance.rocker.enabled = false;
            // Headwind must not lower the exact unlock threshold during the input-yield frames.
            balance.progress.enabled = false;
            balance.progress.Model.Paused = false;
            balance.progress.Model.SetProgress(BalanceModel.UnlockProgress);
            rig.SetLookAngles(90f, 0f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
            yield return null;
            yield return null;
            Assert.That(Keyboard.current, Is.SameAs(keyboard));
            Assert.That(keyboard.eKey.isPressed, Is.True);
            Assert.That(balance.progress.Progress, Is.EqualTo(BalanceModel.UnlockProgress));
            balance.Step(0.5f);
            Assert.That(balance.Model.Active, Is.True);
            Assert.That(balance.LeanInput, Is.EqualTo(1f));
            Assert.That(balance.Model.RollDegrees, Is.LessThan(0f));
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Q));
            yield return null;
            yield return null;
            Assert.That(keyboard.qKey.isPressed && !keyboard.eKey.isPressed, Is.True);
            balance.Step(2.2f);
            Assert.That(balance.LeanInput, Is.EqualTo(-1f));
            Assert.That(balance.Model.RollDegrees, Is.GreaterThan(0f));
            Assert.That(balance.Model.Splashes, Is.GreaterThan(0));
            Assert.That(balance.progress.Model.Efficiency, Is.EqualTo(0.65f));
            float roll = balance.Model.RollDegrees, safe = balance.Model.SafeSeconds;
            balance.progress.Model.Paused = true;
            balance.Step(10f);
            Assert.That(balance.Model.RollDegrees, Is.EqualTo(roll));
            Assert.That(balance.Model.SafeSeconds, Is.EqualTo(safe));
            balance.progress.Model.Paused = false;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            yield return null;
            balance.Step(0.02f);
            Assert.That(balance.LeanInput, Is.Zero);
            Assert.That(keyboard.qKey.isPressed || keyboard.eKey.isPressed, Is.False);
        }

        [UnityTest, Timeout(20000)]
        public IEnumerator DistantLightFadesAndStopsBeforeStoryAndRaySelectionUnlock()
        {
            yield return LoadBoat();
            var storm = Object.FindAnyObjectByType<StormEvents>();
            var story = Object.FindAnyObjectByType<BoatStoryController>();
            var visual = storm.LightTarget.GetComponent<BoatLightReveal>();
            storm.enabled = false;
            storm.timeout = 0f;
            storm.Step(0.01f);
            Assert.That(storm.LightRevealed, Is.True);
            Assert.That(story.Story.Dialogue.IsOpen, Is.False, "Dialogue waits for the approach");
            Assert.That(visual.Brightness, Is.Zero);
            Assert.That(visual.FigureOpacity, Is.Zero);
            Assert.That(storm.Reveal.Distance, Is.GreaterThanOrEqualTo(50f));
            storm.Step(6.9f);
            Assert.That(visual.Brightness, Is.LessThan(1f));
            Assert.That(storm.Reveal.Distance, Is.EqualTo(120f));
            Assert.That(story.Story.Dialogue.IsOpen, Is.False);
            storm.Step(0.1f);
            Assert.That(visual.Brightness, Is.EqualTo(1f).Within(0.00001f));
            storm.Step(14.1f);
            Assert.That(storm.Reveal.Distance, Is.InRange(25f, 30f));
            Assert.That(visual.FigureOpacity, Is.EqualTo(1f));
            Assert.That(story.Story.Dialogue.IsOpen, Is.True);
            Assert.That(storm.CanChooseLight, Is.False);
            story.Story.Dialogue.Skip();
            Assert.That(storm.CanChooseLight, Is.True);
            Physics.SyncTransforms();
            var collider = storm.LightTarget.GetComponent<SphereCollider>();
            var eye = Camera.main.transform.position;
            Assert.That(collider.Raycast(new Ray(eye, (collider.transform.position - eye).normalized), out _, 100f), Is.True);
            Assert.That(storm.ChooseLight(), Is.True);
        }
    }
}
