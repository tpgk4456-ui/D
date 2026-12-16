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
        private float previousCaptureDelta;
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
            previousCaptureDelta = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60f;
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
                Time.captureDeltaTime = previousCaptureDelta;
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

        private IEnumerator TapNextBeat(SwingRowing rowing)
        {
            double beat = rowing.Rhythm.NextBeatTime;
            while (!rowing.Paused && rowing.Rhythm.Elapsed + Time.deltaTime < beat) yield return null;
            if (rowing.Paused) yield break; // The goal can stop the clock while waiting for the next tap.
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.R));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator OnBeatRTapsReachThe160MetreGoalInAbout37Seconds()
        {
            yield return LoadBoat();
            var progress = Object.FindAnyObjectByType<BoatProgress>();
            var rowing = progress.rowing;
            for (int i = 0; i < 42 && !progress.Model.HasReachedGoal; i++)
                yield return TapNextBeat(rowing);
            Assert.That(progress.Model.HasReachedGoal, Is.True,
                $"distance={progress.Distance}, paused={progress.Model.Paused}, stopped={progress.Model.RowingStopped}, hits={rowing.Rhythm.PerfectCount}, off-beat={rowing.Rhythm.OffBeatCount}");
            Assert.That(rowing.Rhythm.Elapsed, Is.InRange(35d, 42d));
            Assert.That(rowing.Rhythm.PerfectCount, Is.GreaterThan(30));
            Assert.That(rowing.Rhythm.GoodCount, Is.Zero);
            Assert.That(rowing.Rhythm.OffBeatCount, Is.Zero);
            TestContext.WriteLine($"S1 R taps: goal at {rowing.Rhythm.Elapsed:F3} active seconds");
        }

        [UnityTest, Timeout(20000)]
        public IEnumerator OnBeatRTapsGivePerfectsPauseWithStoryAndCoastAtAnyLookYaw()
        {
            yield return LoadBoat();
            var progress = Object.FindAnyObjectByType<BoatProgress>();
            var rowing = progress.rowing;
            var rig = Object.FindAnyObjectByType<DesktopRig>();
            Assert.That(rig.isActiveAndEnabled, Is.True);
            rig.SetLookAngles(90f, 0f);
            for (int i = 0; i < 3; i++) yield return TapNextBeat(rowing);
            Assert.That(rowing.Rhythm.PerfectCount, Is.EqualTo(3));
            Assert.That(progress.Distance, Is.GreaterThan(1f));
            var story = Object.FindAnyObjectByType<BoatStoryController>().Story;
            story.PlaySequence(new[] { "S1_06" });
            yield return null;
            double beatTime = rowing.Rhythm.Elapsed;
            float speed = progress.Speed, distance = progress.Distance, phase = rowing.StrokePhase;
            yield return new WaitForSeconds(0.3f);
            Assert.That(progress.Model.Paused, Is.True);
            Assert.That(rowing.StrokePower, Is.Zero);
            Assert.That(rowing.Rhythm.Elapsed, Is.EqualTo(beatTime));
            Assert.That(rowing.StrokePhase, Is.EqualTo(phase));
            Assert.That(progress.Speed, Is.EqualTo(speed));
            Assert.That(progress.Distance, Is.EqualTo(distance));
            story.Dialogue.Skip();
            yield return new WaitForSeconds(14f);
            Assert.That(progress.Speed, Is.Zero);
            Assert.That(progress.Distance, Is.GreaterThan(distance));
            Assert.That(story.Barks.State.HasSeen("S1_13"), Is.True);
        }

        [UnityTest, Timeout(20000)]
        public IEnumerator TimedRTapsAdvanceBoatAndFollowersInRealFrames()
        {
            yield return LoadBoat();
            yield return null;
            var progress = Object.FindAnyObjectByType<BoatProgress>();
            var travel = progress.GetComponent<BoatTravel>();
            var weather = Object.FindAnyObjectByType<WeatherController>();
            var head = Camera.main.transform;
            var subtitle = Object.FindAnyObjectByType<Subtitle>().GetComponentInChildren<Canvas>();
            var hint = Object.FindAnyObjectByType<HintCard>().GetComponentInChildren<Canvas>();
            var hud = Object.FindAnyObjectByType<RhythmRingHud>();
            Vector3 subtitleOffset = subtitle.transform.position - head.position;
            Vector3 hintOffset = hint.transform.position - head.position;
            Vector3 hudOffset = hud.HudCanvas.transform.position - head.position;
            Vector3 start = progress.transform.position;
            Vector3 headLocal = progress.transform.InverseTransformPoint(head.position);
            Vector3 rainLocal = weather.rain.transform.localPosition;
            for (int i = 0; i < 3; i++) yield return TapNextBeat(progress.rowing);
            Assert.That(progress.rowing.Rhythm.PerfectCount, Is.EqualTo(3));
            Assert.That(progress.Distance, Is.GreaterThan(1f));
            float frameTravel = progress.Speed * Time.deltaTime;
            Assert.That(Vector3.Distance(progress.transform.position, start + travel.StartForward * progress.Distance),
                Is.LessThan(frameTravel + 1e-4f));
            Assert.That(Vector3.Distance(progress.transform.InverseTransformPoint(head.position), headLocal), Is.LessThan(1e-4f));
            Assert.That(Vector3.Distance(weather.rain.transform.position, progress.transform.TransformPoint(rainLocal)), Is.LessThan(1e-4f));
            Assert.That(Vector3.Distance(subtitle.transform.position - head.position, subtitleOffset), Is.LessThan(0.001f));
            Assert.That(Vector3.Distance(hint.transform.position - head.position, hintOffset), Is.LessThan(0.001f));
            Assert.That(Vector3.Distance(hud.HudCanvas.transform.position - head.position, hudOffset), Is.LessThan(0.001f));
            Assert.That(progress.GetComponent<BoatSpeedEffects>().bow.emission.rateOverTime.constant, Is.GreaterThan(0f));
            var story = Object.FindAnyObjectByType<BoatStoryController>().Story;
            story.PlaySequence(new[] { "S1_06" });
            yield return null;
            Vector3 held = progress.transform.position;
            yield return new WaitForSeconds(0.2f);
            Assert.That(Vector3.Distance(progress.transform.position, held), Is.LessThan(1e-4f));
            Assert.That(progress.GetComponent<BoatSpeedEffects>().rush.volume, Is.Zero);
            Assert.That(hud.IsVisible, Is.False);
            story.Dialogue.Skip();
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator OnBeatRTapsTravelFasterThanRapidRSpamOverTheSameDuration()
        {
            float timedDistance = 0f;
            foreach (bool timed in new[] { true, false })
            {
                yield return LoadBoat();
                var progress = Object.FindAnyObjectByType<BoatProgress>();
                var rowing = progress.rowing;
                double nextStroke = timed ? rowing.Rhythm.NextBeatTime : rowing.Rhythm.Elapsed;
                for (int frame = 0; frame < 12 * 60; frame++)
                {
                    bool tap = rowing.Rhythm.Elapsed + Time.deltaTime + 1e-6 >= nextStroke;
                    InputSystem.QueueStateEvent(keyboard, tap ? new KeyboardState(Key.R) : new KeyboardState());
                    if (tap) nextStroke += timed ? rowing.Rhythm.Interval : 0.15d;
                    yield return null;
                }
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                if (timed)
                {
                    timedDistance = progress.Distance;
                    Assert.That(rowing.Rhythm.PerfectCount, Is.GreaterThan(8));
                    Assert.That(rowing.Rhythm.OffBeatCount, Is.Zero);
                }
                else
                {
                    Assert.That(rowing.Rhythm.OffBeatCount, Is.GreaterThan(50));
                    Assert.That(progress.Distance, Is.GreaterThan(0f));
                    Assert.That(timedDistance, Is.GreaterThan(progress.Distance * 1.5f));
                    TestContext.WriteLine($"12 s: on-beat {timedDistance:F2} m; rapid R spam {progress.Distance:F2} m");
                }
            }
        }

        [UnityTest, Timeout(40000)]
        public IEnumerator HoldingROnlyGivesOneGentleSynchronizedStrokeThenDisciplesRest()
        {
            yield return LoadBoat();
            var progress = Object.FindAnyObjectByType<BoatProgress>();
            var rowing = progress.rowing;
            var rower = Object.FindAnyObjectByType<DiscipleRower>();
            Assert.That(rower.leftArm, Is.Not.Null);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.R)); // Outside the first window.
            yield return null;
            Assert.That(rowing.Rhythm.LastJudgment.Grade, Is.EqualTo(RowingGrade.OffBeat));
            Assert.That(rowing.HitKick, Is.GreaterThan(0f).And.LessThan(1f));
            Assert.That(Object.FindAnyObjectByType<RhythmRingHud>().JudgmentText.text, Is.Empty);
            yield return null;
            Quaternion arm = rower.leftArm.localRotation;
            var oar = Object.FindAnyObjectByType<Oar>();
            Quaternion oarPose = oar.transform.localRotation;
            yield return new WaitForSeconds(0.25f);
            Assert.That(Quaternion.Angle(rower.leftArm.localRotation, arm), Is.GreaterThan(1f));
            Assert.That(Quaternion.Angle(oar.transform.localRotation, oarPose), Is.GreaterThan(1f));
            yield return new WaitForSeconds(3f);
            Assert.That(rowing.Rhythm.PerfectCount + rowing.Rhythm.GoodCount, Is.Zero);
            Assert.That(rowing.Rhythm.OffBeatCount, Is.EqualTo(1), "Holding R cannot create more rising edges");
            Assert.That(rower.IsStroking, Is.False);
            Assert.That(rower.BodyLeanDegrees, Is.Zero);
            Assert.That(rower.ArmPullDegrees, Is.Zero);
            Assert.That(progress.Distance, Is.GreaterThan(0f));
            yield return new WaitForSeconds(30f);
            Assert.That(progress.Speed, Is.Zero);
        }

        [UnityTest, Timeout(20000)]
        public IEnumerator RhythmHudExistsWhileRowingAndHidesAtReveal()
        {
            yield return LoadBoat();
            yield return null;
            var progress = Object.FindAnyObjectByType<BoatProgress>();
            var hud = Object.FindAnyObjectByType<RhythmRingHud>();
            Assert.That(hud, Is.Not.Null);
            Assert.That(hud.IsVisible, Is.True);
            Assert.That(hud.transform.IsChildOf(progress.transform), Is.True);
            Assert.That(hud.HudCanvas.renderMode, Is.EqualTo(RenderMode.WorldSpace));
            Assert.That(hud.HudCanvas.worldCamera, Is.EqualTo(Camera.main));
            Vector3 offset = hud.HudCanvas.transform.position - Camera.main.transform.position;
            Assert.That(offset.z, Is.EqualTo(1.6f).Within(0.01f));
            Assert.That(offset.y, Is.EqualTo(-0.25f).Within(0.01f));
            Assert.That(hud.OuterRing.anchoredPosition, Is.EqualTo(hud.TargetRing.anchoredPosition));
            Assert.That(hud.OuterRing.sizeDelta, Is.EqualTo(hud.TargetRing.sizeDelta));
            Assert.That(hud.TargetRing.GetComponent<UnityEngine.UI.Image>().sprite, Is.Not.Null);
            progress.Model.CompleteRoute();
            yield return null; yield return null;
            Assert.That(Object.FindAnyObjectByType<StormEvents>().LightRevealed, Is.True);
            Assert.That(hud.IsVisible, Is.False);
        }

        [UnityTest, Timeout(20000)]
        public IEnumerator IdleWarningWaitsSixUnpausedSecondsAfterOpening()
        {
            float deadline = Time.realtimeSinceStartup + 12f;
            while (SceneFlow.Instance != null && SceneFlow.Instance.IsTransitioning && Time.realtimeSinceStartup < deadline)
                yield return null;
            yield return SceneManager.LoadSceneAsync(SceneNames.S1_Boat);
            yield return null; yield return null;
            var boat = Object.FindAnyObjectByType<BoatStoryController>();
            boat.progress.enabled = false;
            boat.storm.enabled = false;
            boat.progress.rowing.enabled = false;
            Assert.That(boat.Story.Dialogue.IsOpen, Is.True);
            boat.progress.Step(100f);
            Assert.That(boat.Story.Barks.State.HasSeen("S1_13"), Is.False);
            boat.Story.Dialogue.Skip();
            boat.progress.Step(3f);
            boat.Story.PlaySequence(new[] { "S1_06" });
            boat.progress.Step(100f);
            Assert.That(boat.Story.Barks.State.HasSeen("S1_13"), Is.False);
            boat.Story.Dialogue.Skip();
            boat.progress.Step(2.99f);
            Assert.That(boat.Story.Barks.State.HasSeen("S1_13"), Is.False);
            boat.progress.Step(0.02f);
            Assert.That(boat.Story.Barks.State.HasSeen("S1_13"), Is.True);
            Assert.That(boat.Story.Barks.BarkOnce("S1_13"), Is.False, "The idle reminder is once-only");
        }

        [UnityTest, Timeout(20000)]
        public IEnumerator DistantLightFadesAndStopsBeforeStoryAndRaySelectionUnlock()
        {
            yield return LoadBoat();
            var storm = Object.FindAnyObjectByType<StormEvents>();
            var story = Object.FindAnyObjectByType<BoatStoryController>();
            var visual = storm.LightTarget.GetComponent<BoatLightReveal>();
            storm.enabled = false;
            var progress = Object.FindAnyObjectByType<BoatProgress>();
            for (int i = 0; i < 2500 && !progress.Model.HasReachedGoal; i++) progress.Step(0.02f, 1f);
            Assert.That(progress.Model.HasReachedGoal, Is.True);
            storm.Step(0.01f);
            Assert.That(storm.LightRevealed, Is.True);
            Assert.That(story.Story.Dialogue.IsOpen, Is.False, "Dialogue waits for the approach");
            Assert.That(progress.Model.Paused, Is.False, "Only dialogue pauses the glide clock");
            Assert.That(progress.Model.RowingStopped, Is.True);
            Assert.That(progress.rowing.Paused, Is.True);
            float revealDistance = progress.Distance, revealSpeed = progress.Speed;
            Assert.That(revealSpeed, Is.GreaterThan(0f));
            progress.Step(0.5f, 1f);
            Assert.That(progress.Speed, Is.GreaterThan(0f).And.LessThan(revealSpeed));
            progress.Step(1.52f, 1f);
            progress.GetComponent<BoatTravel>().Apply();
            Assert.That(progress.Speed, Is.Zero);
            Assert.That(progress.Distance, Is.GreaterThan(revealDistance));
            Assert.That(visual.Brightness, Is.Zero);
            Assert.That(visual.FigureOpacity, Is.Zero);
            Assert.That(storm.Reveal.Distance, Is.GreaterThanOrEqualTo(60f));
            storm.Step(6.9f);
            Assert.That(visual.Brightness, Is.LessThan(1f));
            Assert.That(storm.Reveal.Distance, Is.EqualTo(120f));
            Assert.That(story.Story.Dialogue.IsOpen, Is.False);
            storm.Step(0.1f);
            Assert.That(visual.Brightness, Is.EqualTo(1f).Within(0.00001f));
            storm.Step(14.1f);
            Assert.That(storm.Reveal.Distance, Is.EqualTo(60f));
            Vector3 bearing = Quaternion.AngleAxis(LightRevealModel.BearingDegrees, Vector3.up)
                * Vector3.ProjectOnPlane(storm.boat.forward, Vector3.up).normalized;
            Vector3 expectedTarget = storm.boat.position + Vector3.up * 1.7f + bearing * LightRevealModel.StopDistance;
            Assert.That(Vector3.Distance(storm.LightTarget.position, expectedTarget), Is.LessThan(0.001f));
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
