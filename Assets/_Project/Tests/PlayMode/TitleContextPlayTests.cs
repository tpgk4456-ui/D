using System.Collections;
using System.Collections.Generic;
using EyesOnTheLight.Boat;
using EyesOnTheLight.Flow;
using EyesOnTheLight.Shore;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace EyesOnTheLight.Tests
{
    public sealed class TitleContextPlayTests
    {
        private Language previousLanguage;
        private bool previousDesktop, hadPreference;
        private int savedPreference;

        [SetUp]
        public void SetUp()
        {
            previousLanguage = Localization.Current;
            previousDesktop = DesktopMode.ForceDesktopForTests;
            hadPreference = PlayerPrefs.HasKey(Localization.PreferenceKey);
            savedPreference = PlayerPrefs.GetInt(Localization.PreferenceKey);
            DesktopMode.ForceDesktopForTests = true;
        }
        [TearDown]
        public void TearDown()
        {
            DesktopMode.ForceDesktopForTests = previousDesktop;
            if (hadPreference) PlayerPrefs.SetInt(Localization.PreferenceKey, savedPreference);
            else PlayerPrefs.DeleteKey(Localization.PreferenceKey);
            PlayerPrefs.Save();
            Localization.SetLanguage(previousLanguage, false);
        }

        private static IEnumerator Load(string scene)
        {
            float deadline = Time.realtimeSinceStartup + 12f;
            while (SceneFlow.Instance != null && SceneFlow.Instance.IsTransitioning && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(SceneFlow.Instance == null || !SceneFlow.Instance.IsTransitioning, Is.True);
            yield return SceneManager.LoadSceneAsync(scene);
            yield return null;
        }

        [UnityTest, Timeout(20000)]
        public IEnumerator MouseCanReachBothLanguagePillsAndStartBeginsS0()
        {
            yield return Load(SceneNames.S0_Lakeshore);
            var title = Object.FindAnyObjectByType<TitleMenu>();
            var shore = Object.FindAnyObjectByType<ShoreSceneController>();
            Assert.That(title.IsShowing, Is.True);
            Assert.That(shore.HasBegun, Is.False);
            Assert.That(Cursor.lockState, Is.EqualTo(CursorLockMode.None));
            Assert.That(Cursor.visible, Is.True);
            float deadline = Time.realtimeSinceStartup + 3f;
            while (title.MenuCanvas.GetComponent<CanvasGroup>().alpha < 0.99f && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(title.MenuCanvas.GetComponent<CanvasGroup>().alpha, Is.GreaterThanOrEqualTo(0.99f));
            PointerClick(title.KoreanButton);
            Assert.That(Localization.Current, Is.EqualTo(Language.Korean));
            Assert.That(title.KoreanButton.GetComponent<Outline>().enabled, Is.True);
            Assert.That(title.EnglishButton.GetComponent<Outline>().enabled, Is.False);
            Assert.That(title.StartButton.GetComponentInChildren<Text>().text, Is.EqualTo("시작"));
            PointerClick(title.EnglishButton);
            Assert.That(Localization.Current, Is.EqualTo(Language.English));
            Assert.That(title.EnglishButton.GetComponent<Outline>().enabled, Is.True);
            Assert.That(title.KoreanButton.GetComponent<Outline>().enabled, Is.False);
            Assert.That(title.StartButton.GetComponentInChildren<Text>().text, Is.EqualTo("Start"));
            PointerClick(title.StartButton);
            deadline = Time.realtimeSinceStartup + 2f;
            while (!shore.HasBegun && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(shore.HasBegun, Is.True);
            Assert.That(title.IsShowing, Is.False);
            Assert.That(shore.Story.Dialogue.IsOpen, Is.True);
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(SceneNames.S0_Lakeshore));
        }

        private static void PointerClick(Button button)
        {
            Canvas.ForceUpdateCanvases();
            var camera = Camera.main;
            var data = new PointerEventData(EventSystem.current)
            { position = camera.WorldToScreenPoint(button.transform.position), button = PointerEventData.InputButton.Left };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(data, hits);
            Assert.That(hits.Exists(h => h.gameObject.GetComponentInParent<Button>() == button), Is.True,
                "The free mouse cursor must reach " + button.name);
            var target = hits.Find(h => h.gameObject.GetComponentInParent<Button>() == button).gameObject;
            ExecuteEvents.ExecuteHierarchy(target, data, ExecuteEvents.pointerEnterHandler);
            ExecuteEvents.ExecuteHierarchy(target, data, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.ExecuteHierarchy(target, data, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.ExecuteHierarchy(target, data, ExecuteEvents.pointerClickHandler);
        }

        [UnityTest, Timeout(35000)]
        public IEnumerator IdleDesktopLaunchKeepsTitleAndFreshOarProgressUntilExplicitStart()
        {
            // A remembered language must never bypass the title or restore a previous quest count.
            Localization.SetLanguage(Language.Korean);
            yield return Load(SceneNames.S0_Lakeshore);
            var title = Object.FindAnyObjectByType<TitleMenu>();
            var shore = Object.FindAnyObjectByType<ShoreSceneController>();
            yield return new WaitForSecondsRealtime(18f); // Match player-run1's no-input observation.
            Assert.That(Object.FindObjectsByType<PlayerSmokeRun>(), Is.Empty,
                "An editor test session must not install the player smoke runner");
            Assert.That(title.IsShowing, Is.True);
            Assert.That(title.MenuCanvas.GetComponent<CanvasGroup>().alpha, Is.GreaterThanOrEqualTo(0.99f));
            Assert.That(shore.HasBegun, Is.False);
            Assert.That(PlayerSmokeRun.CheckTitlePresentation(Camera.main, title, SceneFlow.Instance, out string reason),
                Is.True, reason);
            Assert.That(SceneFlow.Instance.FadeAlpha, Is.Zero);
            Assert.That(SceneFlow.Instance.FadeVisible, Is.False);
            Assert.That(shore.State.OarsLoaded, Is.Zero);
            Assert.That(shore.firstOar.HasBeenPickedUp, Is.False);
            var origin = Object.FindAnyObjectByType<Unity.XR.CoreUtils.XROrigin>();
            Assert.That(origin.transform.InverseTransformPoint(shore.head.position).y, Is.EqualTo(1.7f).Within(0.05f));
            Assert.That(origin.CameraFloorOffsetObject.transform.localPosition, Is.EqualTo(Vector3.zero));
            Assert.That(shore.walkArea.TryGround(shore.head.position, out var sand), Is.True);
            Assert.That(shore.head.position.y - sand.y, Is.EqualTo(1.7f).Within(0.05f),
                "Standing eye height is measured above the sand, which need not be world y = 0");
            title.Begin();
            shore.Story.Dialogue.Skip();
            yield return new WaitForSecondsRealtime(1f);
            Assert.That(shore.Story.Quests.Model.Get("Q1").Progress, Is.Zero);
            Assert.That(shore.sockets[0].TryPlace(shore.firstOar), Is.False, "Untouched shore oars cannot auto-load from overlapping colliders");
            Assert.That(shore.State.OarsLoaded, Is.Zero);
        }

        [UnityTest, Timeout(20000)]
        public IEnumerator HelpStartsHiddenAndOarPromptDisappearsWhenLookingAway()
        {
            yield return Load(SceneNames.S0_Lakeshore);
            var rig = Object.FindAnyObjectByType<DesktopRig>();
            Assert.That(rig.HelpVisible, Is.False);
            Assert.That(rig.ControlsTagVisible, Is.True);
            rig.enabled = false;
            var shore = Object.FindAnyObjectByType<ShoreSceneController>();
            var prompt = Object.FindAnyObjectByType<InteractionPrompt>();
            Assert.That(prompt, Is.Not.Null, "Rebuild scenes before running the tests");
            prompt.RefreshPresentation();
            Assert.That(prompt.IsShowing, Is.False, "No prompts over the title");
            Object.FindAnyObjectByType<TitleMenu>().Begin();
            prompt.RefreshPresentation();
            Assert.That(prompt.IsShowing, Is.False, "No prompts over opening dialogue");
            shore.Story.Dialogue.Skip();
            Vector3 ground = shore.walkArea.Clamp(shore.firstOar.transform.position + Vector3.back * 2f);
            shore.origin.position += ground - new Vector3(shore.head.position.x, shore.origin.position.y, shore.head.position.z);
            shore.head.rotation = Quaternion.LookRotation(shore.firstOar.transform.position - shore.head.position);
            Physics.SyncTransforms();
            prompt.RefreshPresentation();
            Assert.That(prompt.CurrentActionKey, Is.EqualTo("prompt_pick_up"));
            Assert.That(prompt.CurrentControlKey, Is.EqualTo("control_e"));
            Assert.That(prompt.IsShowing, Is.True);
            shore.head.rotation = Quaternion.LookRotation(
                -Vector3.ProjectOnPlane(shore.firstOar.transform.position - shore.head.position, Vector3.up));
            prompt.RefreshPresentation();
            Assert.That(prompt.CurrentActionKey, Is.Null);
            Assert.That(prompt.IsShowing, Is.False);
        }

        [UnityTest, Timeout(20000)]
        public IEnumerator BalancePromptFollowsMissionPauseAndCompletion()
        {
            yield return Load(SceneNames.S1_Boat);
            var balance = Object.FindAnyObjectByType<BalanceController>();
            var prompt = Object.FindAnyObjectByType<InteractionPrompt>();
            var boat = Object.FindAnyObjectByType<BoatStoryController>();
            Assert.That(prompt, Is.Not.Null);
            EyesOnTheLight.Story.StoryDirector.Instance.Dialogue.Skip();
            boat.progress.Model.Paused = false;
            prompt.RefreshPresentation();
            Assert.That(prompt.CurrentActionKey, Is.EqualTo("prompt_row"));
            balance.Step(38.1f);
            // Let the first tutorial card clear so the contextual cue has room.
            boat.Story.CompleteHint("T1b");
            prompt.RefreshPresentation();
            Assert.That(prompt.CurrentActionKey, Is.EqualTo("prompt_balance"));
            Assert.That(prompt.CurrentControlKey, Is.EqualTo("control_qe"));
            Assert.That(prompt.IsShowing, Is.True);
            boat.progress.Model.Paused = true;
            prompt.RefreshPresentation();
            Assert.That(prompt.IsShowing, Is.False);
            boat.progress.Model.Paused = false;
            for (int i = 0; i < 1000 && !balance.Model.Completed; i++)
                balance.Model.Tick(0.02f, balance.Model.DisturbanceDegrees / 12f);
            prompt.RefreshPresentation();
            Assert.That(prompt.CurrentActionKey, Is.Not.EqualTo("prompt_balance"));
        }
    }
}
