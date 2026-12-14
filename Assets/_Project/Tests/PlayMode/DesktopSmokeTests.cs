using System.Collections;
using EyesOnTheLight.Flow;
using EyesOnTheLight.Shore;
using EyesOnTheLight.Story;
using NUnit.Framework;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace EyesOnTheLight.Tests
{
    // Loads the generated scenes without a headset. Any error/exception logged during play fails the test.
    public sealed class DesktopSmokeTests
    {
        private static void AdvanceUntilClosed(DialogueBox box)
        {
            for (int i = 0; i < 100 && box.IsOpen; i++) box.Advance();
            Assert.That(box.IsOpen, Is.False, "Dialogue did not close within 100 page advances");
        }

        private static IEnumerator Load(string scene, int frames = 30)
        {
            SceneManager.LoadScene(scene);
            for (int i = 0; i < frames; i++) yield return null;
        }

        [UnityTest]
        public IEnumerator WalkOnWaterRunsInDesktopMode()
        {
            yield return Load(SceneNames.S2_WalkOnWater, 90);
            Assert.IsTrue(DesktopMode.IsActive, "desktop mode should be active without a headset");
            var origin = Object.FindAnyObjectByType<XROrigin>();
            Assert.IsNotNull(origin);
            Assert.IsNotNull(origin.GetComponent<DesktopRig>(), "DesktopRig attached to XR Origin");
            var gauge = origin.GetComponent<WindUpGauge>();
            Assert.IsNotNull(gauge);
            Assert.That(origin.Camera.transform.localPosition.y, Is.EqualTo(1.7f).Within(0.05f));
            // Looking straight ahead at the light should keep the spring wound and the player in place.
            Assert.IsTrue(gauge.IsFocused, "player starts facing the light");
        }

        [UnityTest]
        public IEnumerator BoatAndEndingScenesLoad()
        {
            yield return Load(SceneNames.S1_Boat);
            Assert.IsNotNull(Object.FindAnyObjectByType<DesktopRig>());
            yield return Load(SceneNames.S3_ReachJesus);
            Assert.IsNotNull(Object.FindAnyObjectByType<DesktopRig>());
        }

        [UnityTest]
        public IEnumerator TitleStartsDialogueThenAllowsShoreExploration()
        {
            yield return Load(SceneNames.S0_Lakeshore);
            var title = Object.FindAnyObjectByType<TitleMenu>();
            Assert.IsNotNull(title);
            title.Begin();
            yield return null;
            var shore = Object.FindAnyObjectByType<ShoreSceneController>();
            Assert.IsNotNull(shore);
            Assert.IsTrue(shore.Story.Dialogue.IsOpen);
            Assert.IsFalse(shore.CanExplore);
            Assert.IsFalse(title.MenuCanvas.gameObject.activeSelf);
            Assert.IsFalse(shore.BoardBoat(), "Departure is gated by both required quests");
            AdvanceUntilClosed(shore.Story.Dialogue);
            yield return null;
            Assert.IsTrue(shore.CanExplore);
            Assert.AreEqual(QuestState.Locked, shore.Story.Quests.Model.Get("Q2").State);
            var before = shore.origin.position;
            shore.WalkDesktop(Vector2.up, 0.1f);
            Assert.That(Vector3.Distance(before, shore.origin.position), Is.GreaterThan(0.01f));
            Assert.AreEqual(SceneNames.S0_Lakeshore, SceneManager.GetActiveScene().name);
        }

        [UnityTest]
        public IEnumerator ShoreQuestsUnlockDepartureAndKeepOptionalBadgeIntoBoat()
        {
            yield return Load(SceneNames.S0_Lakeshore);
            Object.FindAnyObjectByType<TitleMenu>().Begin();
            var shore = Object.FindAnyObjectByType<ShoreSceneController>();
            AdvanceUntilClosed(shore.Story.Dialogue);
            Assert.IsFalse(shore.BeginKnotPull());
            Assert.IsTrue(shore.firstOar.PickUpDesktop());
            shore.firstOar.DropDesktop();
            Assert.IsTrue(shore.sockets[0].TryPlace(shore.firstOar));
            Assert.IsTrue(shore.firstOar.Locked);
            Assert.IsFalse(shore.sockets[0].glow.activeSelf);
            shore.net.PickUpDesktop();
            yield return new WaitForSeconds(0.8f);
            Assert.IsTrue(shore.hiddenOar.gameObject.activeSelf);
            Assert.IsTrue(shore.hiddenOar.PickUpDesktop());
            shore.hiddenOar.DropDesktop();
            Assert.IsTrue(shore.sockets[1].TryPlace(shore.hiddenOar));
            Assert.IsTrue(shore.State.OarsDone);
            var baskets = Object.FindObjectsByType<ShoreItem>();
            foreach (var item in baskets)
                if (item.kind == ShoreItemKind.Basket)
                {
                    Assert.IsTrue(item.PickUpDesktop());
                    item.DropDesktop();
                    Assert.IsTrue(shore.sockets[2].TryPlace(item));
                    break;
                }
            Assert.IsTrue(ShoreRunProgress.BasketLoaded);
            // Drive the same hand-displacement path as E + backward/forward walking, without SendMessage.
            Assert.IsTrue(shore.knot.BeginDesktopPull());
            Vector3 rest = shore.origin.position;
            for (int stroke = 0; stroke < 3; stroke++)
            {
                shore.origin.position = rest + Vector3.back * 0.35f;
                yield return null;
                yield return null;
                if (stroke == 2) break;
                shore.origin.position = rest;
                yield return null;
                yield return null;
            }
            Assert.IsTrue(shore.State.DepartureEnabled);
            Assert.IsFalse(shore.bowLine.enabled);
            AdvanceUntilClosed(shore.Story.Dialogue);
            yield return new WaitForSeconds(4.2f);
            Assert.IsTrue(shore.CanBoard);
            Assert.IsTrue(shore.BoardBoat());
            Assert.IsFalse(shore.BoardBoat(), "Boarding is idempotent");
            float elapsed = 0;
            while (SceneManager.GetActiveScene().name != SceneNames.S1_Boat && elapsed < 12f)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.AreEqual(SceneNames.S1_Boat, SceneManager.GetActiveScene().name);
            Assert.IsTrue(ShoreRunProgress.BasketLoaded, "RunStats reset in S1 must retain the S0 badge");
        }
    }

    public sealed class ShoreGrabPhysicsTests
    {
        private float previousTimeScale;
        private bool previousForceDesktop;
        private Language previousLanguage;
        private GameObject testHand;

        [SetUp]
        public void SetUp()
        {
            previousTimeScale = Time.timeScale;
            previousForceDesktop = DesktopMode.ForceDesktopForTests;
            previousLanguage = Localization.Current;
            DesktopMode.ForceDesktopForTests = true;
            Time.timeScale = 4f;
        }

        [TearDown]
        public void TearDown()
        {
            if (testHand != null) Object.Destroy(testHand);
            Time.timeScale = previousTimeScale;
            DesktopMode.ForceDesktopForTests = previousForceDesktop;
            Localization.SetLanguage(previousLanguage, false);
        }

        private static IEnumerator LoadShore(bool explore = true)
        {
            float deadline = Time.realtimeSinceStartup + 12f;
            while (SceneFlow.Instance != null && SceneFlow.Instance.IsTransitioning && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(SceneFlow.Instance == null || !SceneFlow.Instance.IsTransitioning, Is.True);
            yield return SceneManager.LoadSceneAsync(SceneNames.S0_Lakeshore);
            yield return null;
            var shore = Object.FindAnyObjectByType<ShoreSceneController>();
            Assert.That(DesktopMode.IsActive, Is.True);
            // Keep deterministic test camera poses instead of sampling keyboard/mouse input.
            shore.origin.GetComponent<DesktopRig>().enabled = false;
            if (explore) BeginExploring(shore);
        }

        private static void BeginExploring(ShoreSceneController shore)
        {
            Object.FindAnyObjectByType<TitleMenu>().Begin();
            shore.Story.Dialogue.Skip();
            Assert.That(shore.CanExplore, Is.True);
        }

        private static void StandAt(ShoreSceneController shore, Vector3 position)
        {
            Vector3 ground = shore.walkArea.Clamp(position);
            shore.origin.position += ground - new Vector3(shore.head.position.x, shore.origin.position.y, shore.head.position.z);
            Physics.SyncTransforms();
        }

        private static void AimAt(ShoreSceneController shore, Vector3 position)
        {
            shore.head.rotation = Quaternion.LookRotation(position - shore.head.position);
            Physics.SyncTransforms();
        }

        private static ShoreItem Basket()
        {
            foreach (var item in Object.FindObjectsByType<ShoreItem>())
                if (item.kind == ShoreItemKind.Basket) return item;
            Assert.Fail("S0 must contain baskets");
            return null;
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator StandingDisciplesKeepBoatFacingPoseWhenPlayerHeadMovesNearby()
        {
            yield return LoadShore(false);
            var shore = Object.FindAnyObjectByType<ShoreSceneController>();
            var disciples = Object.FindObjectsByType<ShoreDisciple>();
            Assert.That(disciples, Has.Length.EqualTo(2));
            Vector3 headStart = shore.head.position;
            try
            {
                foreach (bool explore in new[] { false, true })
                {
                    if (explore) BeginExploring(shore);
                    foreach (var disciple in disciples)
                    {
                        Quaternion pose = disciple.transform.rotation;
                        foreach (var direction in new[] { Vector3.back, Vector3.right, Vector3.forward })
                        {
                            Vector3 nearbyHead = disciple.transform.position + direction * 1.5f + Vector3.up * 1.7f;
                            shore.head.position = nearbyHead;
                            for (int frame = 0; frame < 4; frame++)
                            {
                                yield return null;
                                Assert.That(Quaternion.Angle(disciple.transform.rotation, pose), Is.LessThan(0.01f),
                                    disciple.name + " must not track the nearby player head");
                            }
                        }
                    }
                }
            }
            finally { shore.head.position = headStart; }
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator AllShorePropsStayWithinFiveCentimetresForTwentyPhysicsSeconds()
        {
            yield return LoadShore(false);
            var shore = Object.FindAnyObjectByType<ShoreSceneController>();
            var items = Object.FindObjectsByType<ShoreItem>(FindObjectsInactive.Include);
            Assert.That(items.Length, Is.GreaterThanOrEqualTo(15));
            var starts = new Vector3[items.Length];
            for (int i = 0; i < items.Length; i++) starts[i] = items[i].transform.position;
            Assert.That(shore.DesktopPromptKey, Is.Null, "No interaction prompt on the title");
            float started = Time.fixedTime;
            bool explored = false;
            while (Time.fixedTime - started < 20f)
            {
                yield return new WaitForFixedUpdate();
                if (!explored && Time.fixedTime - started >= 10f)
                {
                    BeginExploring(shore);
                    shore.hiddenOar.gameObject.SetActive(true); // Also exercises Awake in old inactive scene props.
                    explored = true;
                }
                for (int i = 0; i < items.Length; i++)
                {
                    Assert.That(Vector3.Distance(items[i].transform.position, starts[i]), Is.LessThanOrEqualTo(0.05f), items[i].name);
                    if (!items[i].gameObject.activeInHierarchy) continue;
                    Assert.That(items[i].GetComponent<Rigidbody>().isKinematic, Is.True, items[i].name);
                    Assert.That(items[i].GetComponent<Rigidbody>().useGravity, Is.False, items[i].name);
                }
            }
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator GrabOarFromTwoMetresWalkTowardBowAndPlaceForQ1()
        {
            yield return LoadShore();
            var shore = Object.FindAnyObjectByType<ShoreSceneController>();
            StandAt(shore, shore.firstOar.transform.position + Vector3.back * 2f);
            Assert.That(Vector3.ProjectOnPlane(shore.head.position - shore.firstOar.transform.position, Vector3.up).magnitude,
                Is.EqualTo(2f).Within(0.05f));
            AimAt(shore, shore.firstOar.transform.position);
            Assert.That(shore.DesktopPromptKey, Is.EqualTo("desktop_pick_up"));
            shore.ToggleDesktopGrab();
            Assert.That(shore.DesktopHeldItem, Is.SameAs(shore.firstOar));
            Assert.That(shore.firstOar.DesktopHeld, Is.True);
            Assert.That(shore.DesktopPromptKey, Is.EqualTo("desktop_put_down"));
            // Clear of the tree trunks: walk along the dry sand toward the bow.
            Vector3 destination = shore.walkArea.Clamp(new Vector3(0.6f, 0, 3.8f));
            float deadline = Time.time + 12f;
            while (Vector3.ProjectOnPlane(destination - shore.head.position, Vector3.up).magnitude > 0.15f && Time.time < deadline)
            {
                Vector3 forward = Vector3.ProjectOnPlane(destination - shore.head.position, Vector3.up);
                shore.head.rotation = Quaternion.LookRotation(forward);
                shore.WalkDesktop(Vector2.up, Mathf.Min(Time.deltaTime, forward.magnitude / 2.2f));
                yield return null;
            }
            Assert.That(Vector3.ProjectOnPlane(destination - shore.head.position, Vector3.up).magnitude, Is.LessThan(0.35f)); // sand edge may stop the walk a few cm short
            AimAt(shore, shore.sockets[0].transform.position);
            Assert.That(shore.DesktopPromptKey, Is.EqualTo("desktop_place_boat"));
            shore.ToggleDesktopGrab();
            Assert.That(shore.DesktopHeldItem, Is.Null);
            Assert.That(shore.firstOar.Locked, Is.True);
            Assert.That(shore.State.OarsLoaded, Is.EqualTo(1));
            Assert.That(shore.Story.Quests.Model.Get("Q1").Progress, Is.EqualTo(1));
            yield return new WaitForFixedUpdate();
            Assert.That(shore.firstOar.GetComponent<Rigidbody>().isKinematic, Is.True);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator DroppedBasketFallsSettlesOnSandWithinThreeSecondsAndStaysThere()
        {
            yield return LoadShore();
            var shore = Object.FindAnyObjectByType<ShoreSceneController>();
            var basket = Basket();
            StandAt(shore, new Vector3(-7f, 0, 1f));
            // Move one authored basket into clear sand, away from the stacked baskets and sockets.
            Vector3 ground = shore.walkArea.Clamp(new Vector3(-7f, 0, 2f));
            var box = basket.GetComponent<BoxCollider>();
            basket.transform.position += ground + Vector3.up * 1.2f - box.bounds.center;
            Physics.SyncTransforms();
            AimAt(shore, basket.transform.position);
            shore.ToggleDesktopGrab();
            Assert.That(shore.DesktopHeldItem, Is.SameAs(basket));
            yield return null; // Exercise the normal held pose before pressing E to drop.
            shore.ToggleDesktopGrab();
            var body = basket.GetComponent<Rigidbody>();
            Assert.That(body.isKinematic, Is.False);
            Assert.That(body.useGravity, Is.True);
            float startY = body.position.y;
            yield return new WaitForSeconds(0.25f);
            Assert.That(body.position.y, Is.LessThan(startY - 0.1f), "Basket must actually fall under gravity");
            yield return new WaitForSeconds(2.75f);
            Assert.That(shore.walkArea.TryGround(box.bounds.center, out ground), Is.True);
            Assert.That(box.bounds.min.y, Is.EqualTo(ground.y).Within(0.1f), "Basket rests on real sand, not at its home/reset position");
            Assert.That(body.linearVelocity.magnitude, Is.LessThan(0.1f));
            Vector3 settled = body.position;
            float deadline = Time.fixedTime + 3f;
            while (Time.fixedTime < deadline)
            {
                yield return new WaitForFixedUpdate();
                Assert.That(body.position.y, Is.LessThanOrEqualTo(settled.y + 0.02f));
                Assert.That(Vector3.Distance(body.position, settled), Is.LessThan(0.05f));
            }
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator XrReleaseOverridesTheOriginalKinematicRestoreState()
        {
            yield return LoadShore();
            var shore = Object.FindAnyObjectByType<ShoreSceneController>();
            var item = Basket();
            var body = item.GetComponent<Rigidbody>();
            Assert.That(body.isKinematic, Is.True);
            testHand = new GameObject("Test XR Hand");
            testHand.transform.position = item.transform.position + Vector3.up;
            testHand.AddComponent<SphereCollider>().isTrigger = true;
            var interactor = testHand.AddComponent<XRDirectInteractor>();
            var manager = Object.FindAnyObjectByType<XRInteractionManager>();
            interactor.interactionManager = manager;
            manager.SelectEnter((IXRSelectInteractor)interactor, (IXRSelectInteractable)item);
            Assert.That(item.isSelected, Is.True);
            manager.SelectExit((IXRSelectInteractor)interactor, (IXRSelectInteractable)item);
            Assert.That(body.isKinematic, Is.False);
            Assert.That(body.useGravity, Is.True);
            yield return null; // XRI's deferred detach must not undo the state.
            Assert.That(body.isKinematic, Is.False);
            Assert.That(body.useGravity, Is.True);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator FloorFallbackIgnoresPitchPrefersViewCentreAndRejectsBehindOrOutOfReach()
        {
            yield return LoadShore();
            var shore = Object.FindAnyObjectByType<ShoreSceneController>();
            var offCentre = Basket();
            foreach (var item in Object.FindObjectsByType<ShoreItem>())
                if (item != shore.firstOar && item != offCentre) item.gameObject.SetActive(false);
            StandAt(shore, new Vector3(-7f, 0, 0));
            Vector3 feet = new Vector3(shore.head.position.x, shore.origin.position.y, shore.head.position.z);
            shore.firstOar.transform.position = feet + Vector3.forward * 2.4f;
            offCentre.transform.position = feet + new Vector3(0.6f, 0, 1.5f);
            // Looking up guarantees the sphere cast misses the ground: only the floor fallback applies.
            shore.head.rotation = Quaternion.Euler(-60f, 0, 0);
            Physics.SyncTransforms();
            Assert.That(shore.DesktopPromptKey, Is.EqualTo("desktop_pick_up"));
            shore.ToggleDesktopGrab();
            Assert.That(shore.DesktopHeldItem, Is.SameAs(shore.firstOar), "Centre wins over the nearer off-centre basket");
            shore.ToggleDesktopGrab();
            shore.firstOar.gameObject.SetActive(false);
            offCentre.transform.position = feet + Vector3.forward * 2.6f;
            Physics.SyncTransforms();
            Assert.That(shore.DesktopPromptKey, Is.Null);
            shore.ToggleDesktopGrab();
            Assert.That(shore.DesktopHeldItem, Is.Null);
            offCentre.transform.position = feet + Vector3.back;
            Physics.SyncTransforms();
            Assert.That(shore.DesktopPromptKey, Is.Null);
            shore.ToggleDesktopGrab();
            Assert.That(shore.DesktopHeldItem, Is.Null);
            offCentre.transform.position = feet + Quaternion.Euler(0, 45f, 0) * Vector3.forward * 2f;
            Physics.SyncTransforms();
            Assert.That(shore.DesktopPromptKey, Is.Null, "Fallback is limited to 40 degrees");
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator KnotAndLocalizedPromptsFollowTheEActionAndDialogueGate()
        {
            yield return LoadShore();
            var shore = Object.FindAnyObjectByType<ShoreSceneController>();
            Assert.That(shore.LoadItem(shore.firstOar), Is.True);
            Assert.That(shore.LoadItem(shore.hiddenOar), Is.True);
            StandAt(shore, shore.knot.transform.position + Vector3.back * 1.5f);
            AimAt(shore, shore.knot.transform.position);
            Assert.That(shore.DesktopPromptKey, Is.EqualTo("desktop_pull_rope"));
            Localization.SetLanguage(Language.English, false);
            Assert.That(Localization.Text(shore.DesktopPromptKey), Is.EqualTo("[E] Pull rope"));
            Localization.SetLanguage(Language.Korean, false);
            Assert.That(Localization.Text(shore.DesktopPromptKey), Is.EqualTo("[E] 밧줄 당기기"));
            shore.ToggleDesktopGrab();
            Assert.That(shore.knot.DesktopHeld, Is.True);
            Assert.That(shore.DesktopPromptKey, Is.EqualTo("desktop_put_down"));
            shore.ToggleDesktopGrab();
            Assert.That(shore.knot.DesktopHeld, Is.False);
            shore.Story.PlaySequence(new[] { "S0_14" });
            Assert.That(shore.DesktopPromptKey, Is.Null);
            shore.ToggleDesktopGrab();
            Assert.That(shore.knot.DesktopHeld, Is.False);
            LogAssert.NoUnexpectedReceived();
        }
    }
}
