using System.Collections;
using System.Collections.Generic;
using EyesOnTheLight.Flow;
using EyesOnTheLight.Obstacles;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EyesOnTheLight.Tests
{
    // Keep DesktopRig, gauge, locomotion, obstacles and rescue running. Only mouse-look is set
    // through the same public angles API used by the other batchmode desktop input tests.
    public sealed class WalkingProgressPlayTests
    {
        private Keyboard keyboard, previousKeyboard;
        private Mouse mouse, previousMouse;
        private bool previousDesktop, previousFastTransitions, previousCursorVisible;
        private float previousTimeScale;
        private CursorLockMode previousCursorLock;
        private InputSettings.UpdateMode previousUpdateMode;
        private InputSettings.BackgroundBehavior previousBackground;
        private InputSettings.EditorInputBehaviorInPlayMode previousEditorInput;
        private WalkOnWaterDirector director;
        private DesktopRig rig;
        private readonly HashSet<ObstacleType> warned = new HashSet<ObstacleType>();
        private readonly HashSet<ObstacleType> passed = new HashSet<ObstacleType>();
        private bool arrivedAfterWall;

        [SetUp]
        public void SetUp()
        {
            previousKeyboard = Keyboard.current;
            previousMouse = Mouse.current;
            previousDesktop = DesktopMode.ForceDesktopForTests;
            previousFastTransitions = DebugSceneControls.FastTransitions;
            previousTimeScale = Time.timeScale;
            previousCursorLock = Cursor.lockState;
            previousCursorVisible = Cursor.visible;
            var settings = InputSystem.settings;
            previousUpdateMode = settings.updateMode;
            previousBackground = settings.backgroundBehavior;
            previousEditorInput = settings.editorInputBehaviorInPlayMode;
            settings.updateMode = InputSettings.UpdateMode.ProcessEventsInDynamicUpdate;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            DesktopMode.ForceDesktopForTests = true;
            DebugSceneControls.FastTransitions = true;
            Time.timeScale = 4f;
            keyboard = InputSystem.AddDevice<Keyboard>();
            mouse = InputSystem.AddDevice<Mouse>();
            warned.Clear();
            passed.Clear();
            arrivedAfterWall = false;
            ObstacleEvents.OnWarning += Warning;
            ObstacleEvents.OnPassed += Passed;
        }

        [TearDown]
        public void TearDown()
        {
            ObstacleEvents.OnWarning -= Warning;
            ObstacleEvents.OnPassed -= Passed;
            if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
            if (mouse != null && mouse.added) InputSystem.RemoveDevice(mouse);
            if (previousKeyboard != null && previousKeyboard.added) previousKeyboard.MakeCurrent();
            if (previousMouse != null && previousMouse.added) previousMouse.MakeCurrent();
            var settings = InputSystem.settings;
            settings.updateMode = previousUpdateMode;
            settings.backgroundBehavior = previousBackground;
            settings.editorInputBehaviorInPlayMode = previousEditorInput;
            DesktopMode.ForceDesktopForTests = previousDesktop;
            DebugSceneControls.FastTransitions = previousFastTransitions;
            Time.timeScale = previousTimeScale;
            Cursor.lockState = previousCursorLock;
            Cursor.visible = previousCursorVisible;
        }

        private void Warning(ObstacleBase obstacle, ObstacleSide side)
        {
            if (director != null && obstacle.Context == director.player) warned.Add(obstacle.Type);
        }
        private void Passed(ObstacleBase obstacle)
        {
            if (director != null && obstacle.Context == director.player) passed.Add(obstacle.Type);
        }
        private void Keys(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));

        private IEnumerator LoadAndSkipImmediately()
        {
            float deadline = Time.realtimeSinceStartup + 12f;
            while (SceneFlow.Instance != null && SceneFlow.Instance.IsTransitioning && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(SceneFlow.Instance == null || !SceneFlow.Instance.IsTransitioning, Is.True);
            yield return SceneManager.LoadSceneAsync(SceneNames.S2_WalkOnWater);
            deadline = Time.realtimeSinceStartup + 12f;
            do
            {
                director = Object.FindAnyObjectByType<WalkOnWaterDirector>();
                if (director != null && director.story.Story != null && director.story.Story.Dialogue.IsOpen) break;
                yield return null;
            } while (Time.realtimeSinceStartup < deadline);
            Assert.That(director != null && director.story.Story != null, Is.True);
            Assert.That(director.spawner.IsPlaying, Is.False);
            rig = director.player.originRoot.GetComponent<DesktopRig>();
            Assert.That(rig != null && rig.isActiveAndEnabled, Is.True);
            director.story.Story.Dialogue.Skip();
            Assert.That(director.spawner.IsPlaying && !director.spawner.Paused && !director.Paused, Is.True);
            Assert.That(director.spawner.UsesWalkProgress, Is.True);
            director.OnArrived += () => arrivedAfterWall = passed.Contains(ObstacleType.WaveWall);
        }

        [UnityTest, Timeout(25000)]
        public IEnumerator RIsTheOnlyDesktopWalkingKeyAndWorksWhileLookingAtTheLight()
        {
            yield return LoadAndSkipImmediately();
            var arm = director.player.originRoot.GetComponent<ArmSwingLocomotion>();
            var hud = Object.FindAnyObjectByType<FaithGaugeHud>();
            Assert.That(arm.debugKey, Is.EqualTo(Key.R));
            Assert.That(DesktopMode.IsActive, Is.True);
            rig.SetLookAngles(0f, 25f);
            yield return null;
            Vector3 before = director.player.originRoot.position;
            Keys(Key.Space); // Space is deliberately retained only in this negative regression.
            yield return new WaitForSeconds(0.3f);
            Assert.That(Vector3.Distance(before, director.player.originRoot.position), Is.LessThan(0.001f));
            Assert.That(hud.IsVisible, Is.True);
            Assert.That(hud.HudCanvas.renderMode, Is.EqualTo(RenderMode.ScreenSpaceOverlay));
            Keys(Key.R);
            yield return new WaitForSeconds(0.3f);
            Assert.That(director.player.originRoot.position.z, Is.GreaterThan(before.z + 0.03f));
            // Looking at the light winds the spring and never stops the walk.
            Keys(); rig.SetLookAngles(0f, 0f);
            yield return null; yield return null;
            before = director.player.originRoot.position;
            Keys(Key.R); yield return new WaitForSeconds(0.3f);
            Assert.That(director.player.gauge.IsFocused, Is.True);
            Assert.That(director.player.originRoot.position.z, Is.GreaterThan(before.z + 0.03f));
            director.story.Story.PlaySequence(new[] { "S2_01" });
            yield return null;
            Assert.That(hud.IsVisible, Is.False);
            director.story.Story.Dialogue.Skip(); yield return null;
            Assert.That(hud.IsVisible, Is.True);
            Keys(); LogAssert.NoUnexpectedReceived();
        }

        [UnityTest, Timeout(25000)]
        public IEnumerator DesktopDeflectSweepsHandToNearestReachableDebrisAndShowsLocalizedNearMiss()
        {
            yield return LoadAndSkipImmediately();
            director.spawner.Stop();
            Time.timeScale = 1f;
            rig.SetLookAngles(0f, 0f);
            yield return null;
            var player = director.player;
            var near = (FlyingDebris)ObstacleFactory.Create(ObstacleType.FlyingDebris, player,
                ObstacleSide.Right, new ObstacleParameters { speed = 0.01f });
            var far = (FlyingDebris)ObstacleFactory.Create(ObstacleType.FlyingDebris, player,
                ObstacleSide.Right, new ObstacleParameters { speed = 0.01f });
            near.transform.position = player.head.position + Vector3.forward * 0.85f;
            far.transform.position = player.head.position + Vector3.forward * 1.5f;
            try
            {
                yield return new WaitForSeconds(1.55f);
                Vector3 rest = player.rightHand.localPosition;
                Assert.That(near.IsDeflected, Is.False);
                // The batchmode editor cannot retain native cursor lock. Invoke the same
                // gesture entry used by Click(), just as look tests use SetLookAngles().
                rig.BeginDeflect();
                yield return new WaitForSeconds(0.15f);
                Assert.That(Vector3.Distance(rest, player.rightHand.localPosition), Is.GreaterThan(0.1f));
                Assert.That(near.IsDeflected, Is.True, "Desktop gesture must produce a swept hand contact");
                Assert.That(near.IsBlocked, Is.False, "Synthetic motion must qualify as a swing");
                Assert.That(far.IsDeflected, Is.False, "Desktop gesture selects the nearest reachable debris");
                var prompt = Object.FindAnyObjectByType<InteractionPrompt>();
                ObstacleEvents.NearMiss(near);
                yield return null;
                Assert.That(prompt.CurrentActionKey, Is.EqualTo("prompt_close"));
                Assert.That(Localization.Table(Language.English)["prompt_close"], Is.EqualTo("Close!"));
                Assert.That(Localization.Table(Language.Korean)["prompt_close"], Is.EqualTo("아슬아슬!"));
                yield return new WaitForSecondsRealtime(InteractionPrompt.NearMissDuration + 0.05f);
                Assert.That(prompt.CurrentActionKey, Is.Not.EqualTo("prompt_close"));
            }
            finally
            {
                if (near != null) Object.Destroy(near.gameObject);
                if (far != null) Object.Destroy(far.gameObject);
            }
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest, Timeout(25000)]
        public IEnumerator FaithFeedbackUsesUnscaledTimeAndStaysHiddenDuringDialogue()
        {
            yield return LoadAndSkipImmediately();
            var hud = Object.FindAnyObjectByType<FaithGaugeHud>();
            Time.timeScale = 0f;
            director.player.gauge.SetSpring(0.8f);
            yield return null;
            director.player.gauge.Hit(0.35f);
            yield return null;
            Assert.That(hud.GhostImage.color.a, Is.GreaterThan(0f));
            yield return new WaitForSecondsRealtime(0.9f);
            Assert.That(hud.GhostImage.color.a, Is.Zero);
            Assert.That(hud.FillImage.fillAmount, Is.EqualTo(0.45f).Within(0.002f));
            director.story.Story.PlaySequence(new[] { "S2_01" });
            yield return null;
            Assert.That(hud.IsVisible, Is.False);
            Vector3 hiddenScale = hud.Panel.localScale;
            yield return new WaitForSecondsRealtime(0.1f);
            Assert.That(hud.Panel.localScale, Is.EqualTo(hiddenScale));
            director.story.Story.Dialogue.Skip();
            Time.timeScale = 4f;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest, Timeout(25000)]
        public IEnumerator FastOpeningSkipStartsHazardsAndMidRunDialogueResumesTheSameSchedule()
        {
            yield return LoadAndSkipImmediately();
            Keys(Key.R);
            rig.SetLookAngles(0f, 25f);
            float deadline = Time.time + 4f;
            while (warned.Count == 0 && Time.time < deadline) yield return null;
            Assert.That(warned, Does.Contain(ObstacleType.FloatingDebris));
            var first = director.spawner.ActiveObstacles[0];
            director.story.Story.PlaySequence(new[] { "S2_01" });
            float elapsed = director.spawner.SectionElapsed;
            Vector3 position = director.player.originRoot.position;
            float spring = director.player.gauge.Spring;
            yield return new WaitForSeconds(0.3f);
            Assert.That(director.spawner.SectionElapsed, Is.EqualTo(elapsed));
            Assert.That(director.player.originRoot.position, Is.EqualTo(position));
            Assert.That(director.player.gauge.Spring, Is.EqualTo(spring));
            Assert.That(director.spawner.ActiveObstacles[0], Is.SameAs(first));
            director.story.Story.Dialogue.Skip();
            Assert.That(director.spawner.IsPlaying && !director.spawner.Paused, Is.True);
            yield return null;
            Assert.That(director.spawner.SectionElapsed, Is.GreaterThan(elapsed));
            Assert.That(director.spawner.ActiveObstacles[0], Is.SameAs(first));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator ContinuousMaximumRWalkingEncountersAllFiveBeforeArrival()
        {
            yield return LoadAndSkipImmediately();
            var hud = Object.FindAnyObjectByType<FaithGaugeHud>();
            bool hiddenAtArrival = false;
            director.OnArrived += () => hiddenAtArrival = !hud.IsVisible;
            float started = Time.time;
            float deadline = started + 240f;
            bool winding = false;
            while (director != null && !director.HasArrived && Time.time < deadline)
            {
                var player = director.player;
                if (player.gauge.Spring < 0.35f || player.sinkController.IsSinking) winding = true;
                if (player.gauge.Spring >= 0.99f && !player.sinkController.IsSinking) winding = false;
                Vector3 forward = player.Forward;
                Vector3 walkDirection = forward;
                Key lean = Key.Q;
                bool duck = false;
                foreach (ObstacleBase obstacle in director.spawner.ActiveObstacles)
                {
                    if (obstacle == null || obstacle.IsComplete) continue;
                    if (obstacle is WaveWall) duck = true;
                    if (obstacle is SideWave wave) lean = wave.side == ObstacleSide.Left ? Key.E : Key.Q;
                    if (obstacle is FloatingDebris debris)
                    {
                        Vector3 delta = debris.transform.position - player.head.position;
                        float ahead = Vector3.Dot(delta, debris.pathForward);
                        Vector3 right = Vector3.Cross(Vector3.up, debris.pathForward).normalized;
                        // Walk around the solid object with the same R locomotion as a player.
                        if (ahead > -1.2f && ahead < 4.5f && Mathf.Abs(Vector3.Dot(delta, right)) < 1.8f)
                            walkDirection = debris.transform.position + right * 2.4f
                                + debris.pathForward * 0.5f - player.head.position;
                    }
                }
                walkDirection.y = 0f;
                float yaw = Mathf.Atan2((winding ? forward : walkDirection).x,
                    (winding ? forward : walkDirection).z) * Mathf.Rad2Deg;
                if (winding)
                {
                    Vector3 toLight = player.lightTarget.position - player.head.position;
                    float pitch = -Mathf.Atan2(toLight.y, Vector3.ProjectOnPlane(toLight, Vector3.up).magnitude) * Mathf.Rad2Deg;
                    rig.SetLookAngles(yaw, pitch);
                }
                else rig.SetLookAngles(yaw, 25f);
                Keys(duck ? new[] { Key.R, lean, Key.LeftCtrl } : new[] { Key.R, lean });
                if (!passed.Contains(ObstacleType.WaveWall))
                {
                    Assert.That(director.HasArrived, Is.False);
                    Assert.That(director.spawner.CurrentSectionIndex, Is.LessThan(4));
                }
                yield return null;
            }
            Keys();
            string state = director != null
                ? $"elapsed={Time.time - started:F1}s, arrived={director.HasArrived}, "
                    + $"position={director.player.originRoot.position}, section={director.spawner.CurrentSectionIndex}, "
                    + $"spring={director.player.gauge.Spring:F3}, sinking={director.player.sinkController.State}, "
                    + $"warned=[{string.Join(",", warned)}], passed=[{string.Join(",", passed)}]"
                : $"elapsed={Time.time - started:F1}s, director unloaded, passed=[{string.Join(",", passed)}]";
            Assert.That(arrivedAfterWall, Is.True, "Arrival waits for the WaveWall's completed passage; " + state);
            Assert.That(hiddenAtArrival, Is.True, "The HUD must hide as soon as arrival is announced.");
            Assert.That(warned, Is.EquivalentTo(new[] { ObstacleType.FloatingDebris, ObstacleType.SideWave, ObstacleType.Lightning, ObstacleType.WaveWall }));
            Assert.That(warned, Has.No.Member(ObstacleType.FlyingDebris));
            Assert.That(passed, Is.EquivalentTo(warned));
            LogAssert.NoUnexpectedReceived();
        }
    }
}
