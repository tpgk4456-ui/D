using System;
using System.Collections;
using System.Collections.Generic;
using EyesOnTheLight.Boat;
using EyesOnTheLight.Ending;
using EyesOnTheLight.Flow;
using EyesOnTheLight.Obstacles;
using EyesOnTheLight.Shore;
using EyesOnTheLight.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace EyesOnTheLight.Tests
{
    public sealed class FullFlowSmokeTests
    {
        private readonly List<string> errors = new List<string>();

        [SetUp]
        public void SetUp()
        {
            errors.Clear();
            Application.logMessageReceived += Log;
            DesktopMode.ForceDesktopForTests = true;
            DebugSceneControls.FastTransitions = true;
        }
        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= Log;
            DesktopMode.ForceDesktopForTests = false;
            DebugSceneControls.FastTransitions = false;
            Assert.That(errors, Is.Empty, string.Join("\n", errors));
        }
        private void Log(string message, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                errors.Add(message + "\n" + stack);
        }
        private static IEnumerator Until(Func<bool> condition, string description)
        {
            float deadline = Time.realtimeSinceStartup + 12f;
            while (!condition() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(condition(), Is.True, description);
        }
        private static IEnumerator SceneReady(string name)
        {
            yield return Until(() => SceneManager.GetActiveScene().name == name && Camera.main != null
                && SceneFlow.Instance != null && !SceneFlow.Instance.IsTransitioning, "Loaded " + name);
            yield return null; // Let all scene Start methods run.
        }
        private static void SkipAndAssertClosed()
        {
            var box = Object.FindAnyObjectByType<DialogueBox>();
            Assert.That(box, Is.Not.Null);
            Assert.That(box.IsOpen, Is.True);
            Assert.That(DebugSceneControls.SkipDialogue(), Is.True);
            Assert.That(box.IsOpen, Is.False, "Skipped sequence must run completion and close its box");
        }

        [UnityTest, Timeout(85000)]
        public IEnumerator S0ToS3ClosesEveryDialogueAndShowsResultsWithoutErrors()
        {
            float started = Time.realtimeSinceStartup;
            yield return Until(() => SceneFlow.Instance == null || !SceneFlow.Instance.IsTransitioning, "Previous fade ended");
            yield return SceneManager.LoadSceneAsync(SceneNames.S0_Lakeshore);
            SceneFlow.EnsureInstance();
            yield return SceneReady(SceneNames.S0_Lakeshore);
            Assert.That(DesktopMode.IsActive, Is.True);
            Object.FindAnyObjectByType<TitleMenu>().Begin();
            SkipAndAssertClosed();
            Assert.That(DebugSceneControls.CompleteObjective(), Is.True);
            var shore = Object.FindAnyObjectByType<ShoreSceneController>();
            SkipAndAssertClosed(); // Departure prompt.
            yield return Until(() => shore.CanBoard, "S0 quests and sunset unlocked boarding");
            Assert.That(shore.BoardBoat(), Is.True);
            SkipAndAssertClosed(); // S0_23 narration.

            yield return SceneReady(SceneNames.S1_Boat);
            var boat = Object.FindAnyObjectByType<BoatStoryController>();
            float progress = boat.progress.Progress;
            float stormTime = boat.storm.Elapsed;
            float runTime = RunStats.Current.Time;
            yield return new WaitForSeconds(0.15f);
            boat.progress.Step(1f, 1f);
            Assert.That(boat.progress.Progress, Is.EqualTo(progress), "Opening blocks swing rowing and speed integration");
            Assert.That(boat.storm.Elapsed, Is.EqualTo(stormTime), "Opening pauses the 120 s clock");
            Assert.That(RunStats.Current.Time, Is.EqualTo(runTime));
            SkipAndAssertClosed();
            var rhythm = new RhythmRowingModel();
            int nextBeat = 0;
            for (int i = 0; i < 3000 && !boat.progress.Model.HasReachedGoal; i++)
            {
                rhythm.Tick(0.02f);
                // Tick can publish a beat a float epsilon before its nominal time. Keep an
                // independent input schedule so advancing NextBeatTime cannot skip the tap.
                if (rhythm.Elapsed + 1e-6 >= rhythm.BeatTime(nextBeat))
                {
                    Assert.That(rhythm.Stroke().Grade, Is.EqualTo(RowingGrade.Perfect));
                    nextBeat++;
                }
                boat.progress.Step(0.02f, rhythm.StrokePower);
            }
            Assert.That(boat.progress.Model.HasReachedGoal, Is.True,
                $"distance={boat.progress.Distance}, paused={boat.progress.Model.Paused}, stopped={boat.progress.Model.RowingStopped}, hits={rhythm.PerfectCount}, off-beat={rhythm.OffBeatCount}");
            Assert.That(rhythm.Elapsed, Is.InRange(35d, 42d));
            Assert.That(rhythm.OffBeatCount, Is.Zero);
            var travel = boat.progress.GetComponent<BoatTravel>(); travel.Apply();
            Assert.That(Vector3.Distance(travel.transform.position,
                travel.StartPosition + travel.StartForward * boat.progress.Distance), Is.LessThan(1e-4f));
            Assert.That(boat.progress.Distance, Is.GreaterThanOrEqualTo(160f));
            boat.storm.Step(0.01f);
            Assert.That(boat.progress.Model.RowingStopped, Is.True);
            boat.progress.Step(2.02f); travel.Apply();
            Assert.That(boat.progress.Speed, Is.Zero);
            boat.storm.Step(LightRevealModel.FadeSeconds + LightRevealModel.ApproachSeconds);
            yield return Until(() => boat.Story.Dialogue.IsOpen, "S1 light dialogue opened");
            Assert.That(boat.storm.CanChooseLight, Is.False);
            SkipAndAssertClosed();
            yield return Until(() => boat.storm.CanChooseLight, "T3 light selection unlocked");
            Assert.That(boat.storm.ChooseLight(), Is.True);
            SkipAndAssertClosed(); // S1_37 owns the transition.

            yield return SceneReady(SceneNames.S2_WalkOnWater);
            var walking = Object.FindAnyObjectByType<WalkOnWaterDirector>();
            float spring = walking.player.gauge.Spring;
            runTime = RunStats.Current.Time;
            yield return new WaitForSeconds(0.15f);
            Assert.That(walking.spawner.IsPlaying, Is.False);
            Assert.That(walking.player.gauge.Spring, Is.EqualTo(spring));
            Assert.That(walking.player.sinkController.Depth, Is.Zero);
            Assert.That(RunStats.Current.Time, Is.EqualTo(runTime));
            SkipAndAssertClosed();
            Assert.That(walking.spawner.IsPlaying, Is.True);
            Assert.That(walking.story.Story.Hints.CurrentId, Is.EqualTo("T4"));
            Assert.That(DebugSceneControls.CompleteObjective(), Is.True);
            Assert.That(Vector3.ProjectOnPlane(walking.lightTarget.position - walking.player.head.position,
                Vector3.up).magnitude, Is.EqualTo(3f).Within(0.05f));
            yield return null; // Fire the near-light tutorial before taking the final steps.
            // F9 deliberately leaves the last 3 m playable; exercise the normal arrival trigger.
            walking.player.originRoot.position += walking.player.Forward * 2f;

            yield return SceneReady(SceneNames.S3_ReachJesus);
            var results = Object.FindAnyObjectByType<ResultPanel>();
            Assert.That(results, Is.Not.Null);
            yield return Until(() => results.PanelCanvas.gameObject.activeInHierarchy, "Ending result panel appeared");
            var finalBox = Object.FindAnyObjectByType<DialogueBox>();
            Assert.That(finalBox == null || !finalBox.IsOpen, Is.True);
            Assert.That(results.SummaryText, Does.Contain(Localization.Text("time")));
            Assert.That(Time.realtimeSinceStartup - started, Is.LessThan(85f));
            Assert.That(errors, Is.Empty, string.Join("\n", errors));
            LogAssert.NoUnexpectedReceived();
        }
    }
}
