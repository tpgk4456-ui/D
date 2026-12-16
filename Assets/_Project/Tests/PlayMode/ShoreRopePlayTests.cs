using System.Collections;
using EyesOnTheLight.Flow;
using EyesOnTheLight.Shore;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace EyesOnTheLight.Tests
{
    public sealed class ShoreRopePlayTests
    {
        private bool previousDesktop, previousCursorVisible;
        private float previousTimeScale;
        private CursorLockMode previousCursorLock;
        private Keyboard keyboard, previousKeyboard;
        private InputSettings.UpdateMode previousUpdate;
        private InputSettings.BackgroundBehavior previousBackground;
        private InputSettings.EditorInputBehaviorInPlayMode previousEditorInput;
        private ShoreSceneController shore;
        private GameObject hand;

        [SetUp]
        public void SetupInput()
        {
            previousDesktop = DesktopMode.ForceDesktopForTests;
            previousKeyboard = Keyboard.current;
            previousTimeScale = Time.timeScale;
            previousCursorLock = Cursor.lockState;
            previousCursorVisible = Cursor.visible;
            previousUpdate = InputSystem.settings.updateMode;
            previousBackground = InputSystem.settings.backgroundBehavior;
            previousEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsInDynamicUpdate;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            DesktopMode.ForceDesktopForTests = true;
            Time.timeScale = 1f;
            keyboard = InputSystem.AddDevice<Keyboard>();
        }

        [TearDown]
        public void RestoreInput()
        {
            if (hand != null) Object.Destroy(hand);
            if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
            if (previousKeyboard != null && previousKeyboard.added) previousKeyboard.MakeCurrent();
            InputSystem.settings.updateMode = previousUpdate;
            InputSystem.settings.backgroundBehavior = previousBackground;
            InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInput;
            DesktopMode.ForceDesktopForTests = previousDesktop;
            Time.timeScale = previousTimeScale;
            Cursor.lockState = previousCursorLock;
            Cursor.visible = previousCursorVisible;
        }

        private IEnumerator Prepare()
        {
            float deadline = Time.realtimeSinceStartup + 12f;
            while (SceneFlow.Instance != null && SceneFlow.Instance.IsTransitioning && Time.realtimeSinceStartup < deadline)
                yield return null;
            yield return SceneManager.LoadSceneAsync(SceneNames.S0_Lakeshore);
            yield return null;
            yield return null;
            shore = Object.FindAnyObjectByType<ShoreSceneController>();
            Object.FindAnyObjectByType<TitleMenu>().Begin();
            shore.Story.Dialogue.Skip();
            // Sockets require a real pickup before an oar can unlock the rope quest.
            Assert.That(shore.firstOar.PickUpDesktop(), Is.True);
            Assert.That(shore.sockets[0].TryPlaceDesktop(shore.firstOar), Is.True);
            shore.hiddenOar.gameObject.SetActive(true);
            Assert.That(shore.hiddenOar.PickUpDesktop(), Is.True);
            Assert.That(shore.sockets[1].TryPlaceDesktop(shore.hiddenOar), Is.True);
            Assert.That(shore.CanExplore && shore.State.OarsDone, Is.True);
            yield return null;
        }

        private IEnumerator PressE()
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
            yield return null;
            yield return null;
            Assert.That(Keyboard.current, Is.SameAs(keyboard));
            Assert.That(keyboard.eKey.isPressed, Is.True, "Injected E must reach the live desktop input path");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            yield return null;
            Assert.That(keyboard.eKey.isPressed, Is.False);
        }

        private IEnumerator WalkKeyUntil(Key key, bool pull)
        {
            float deadline = Time.realtimeSinceStartup + 2f;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            do
            {
                yield return null;
            } while ((pull ? shore.knot.PullDistance < 0.33f : shore.knot.PullDistance > 0.085f)
                && Time.realtimeSinceStartup < deadline);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            yield return null;
            Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), "Live S/W movement must pull/re-arm the rope");
        }

        private void AssertAttached()
        {
            Assert.That(shore.bowLine.positionCount, Is.EqualTo(ShoreMooringRope.SegmentCount));
            Assert.That(Vector3.Distance(shore.bowLine.GetPosition(0), shore.knot.AttachPoint), Is.LessThan(0.00001f));
            Assert.That(Vector3.Distance(shore.bowLine.GetPosition(15), shore.bow.position), Is.LessThan(0.00001f));
        }

        private void AssertGripFitted(CapsuleCollider grip)
        {
            Assert.That(Vector3.Distance(grip.transform.position, (shore.knot.AttachPoint + shore.bow.position) * 0.5f),
                Is.LessThan(0.00001f));
            Assert.That(Vector3.Angle(grip.transform.forward, shore.bow.position - shore.knot.AttachPoint), Is.LessThan(0.1f));
            Vector3 scale = grip.transform.lossyScale;
            Assert.That(grip.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y)), Is.EqualTo(0.07f).Within(0.001f));
            Assert.That(grip.height * Mathf.Abs(scale.z),
                Is.EqualTo(Vector3.Distance(shore.knot.AttachPoint, shore.bow.position)).Within(0.001f));
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator DesktopEGrabsSStretchesWRearmsAndThreePullsStillUntie()
        {
            yield return Prepare();
            Vector3 standing = shore.walkArea.Clamp(shore.knot.AttachPoint + Vector3.back * 1.2f);
            shore.origin.position += standing - new Vector3(shore.head.position.x, shore.origin.position.y, shore.head.position.z);
            Vector3 direction = shore.origin.InverseTransformDirection(shore.knot.AttachPoint - shore.head.position);
            var rig = shore.origin.GetComponent<DesktopRig>();
            Assert.That(DesktopMode.IsActive && rig.isActiveAndEnabled, Is.True);
            Cursor.lockState = CursorLockMode.None;
            rig.SetLookAngles(Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg,
                -Mathf.Atan2(direction.y, new Vector2(direction.x, direction.z).magnitude) * Mathf.Rad2Deg);
            Physics.SyncTransforms();
            yield return null;
            Assert.That(shore.DesktopPromptKey, Is.EqualTo("desktop_pull_rope"));
            yield return PressE();
            Assert.That(shore.knot.DesktopHeld, Is.True);
            float relaxedSag = shore.mooring.Sag, relaxedLength = shore.mooring.RopeLength;
            yield return WalkKeyUntil(Key.S, true);
            AssertAttached();
            Assert.That(shore.State.KnotPulls, Is.EqualTo(1));
            Assert.That(shore.mooring.Sag, Is.LessThan(relaxedSag));
            Assert.That(shore.mooring.RopeLength, Is.GreaterThan(relaxedLength));
            yield return new WaitForSeconds(0.15f);
            Assert.That(shore.State.KnotPulls, Is.EqualTo(1), "Holding at tension cannot count twice");
            yield return PressE();
            Assert.That(shore.knot.IsHeld, Is.False);
            yield return new WaitForSeconds(0.8f);
            AssertAttached();
            Assert.That(shore.knot.PullDistance, Is.LessThan(0.01f));
            yield return PressE();
            Assert.That(shore.knot.DesktopHeld, Is.True);
            yield return WalkKeyUntil(Key.S, true);
            Assert.That(shore.State.KnotPulls, Is.EqualTo(2));
            yield return WalkKeyUntil(Key.W, false);
            AssertAttached();
            yield return WalkKeyUntil(Key.S, true);
            Assert.That(shore.State.KnotPulls, Is.EqualTo(3));
            Assert.That(shore.State.DepartureEnabled, Is.True);
            Assert.That(shore.bowLine.enabled, Is.False);
            LogAssert.NoUnexpectedReceived();
        }

        private XRDirectInteractor CreateXrHand()
        {
            hand = new GameObject("S0 rope test hand");
            hand.SetActive(false);
            hand.transform.position = shore.knot.AttachPoint;
            hand.AddComponent<SphereCollider>().isTrigger = true;
            var body = hand.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            var interactor = hand.AddComponent<XRDirectInteractor>();
            interactor.interactionManager = Object.FindAnyObjectByType<XRInteractionManager>();
            interactor.attachTransform = hand.transform;
            hand.SetActive(true);
            return interactor;
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator SidewaysXrPullsWithPartialBackOffUntieInOneGrip()
        {
            yield return Prepare();
            var grip = shore.knot.transform.Find("Rope Grip").GetComponent<CapsuleCollider>();
            Assert.That(grip.gameObject.layer, Is.Zero);
            Assert.That(grip.isTrigger, Is.False, "The near caster ignores triggers");
            Assert.That(grip.direction, Is.EqualTo(2));
            Assert.That(shore.knot.colliders, Does.Contain(grip));
            Assert.That(shore.knot.colliders, Does.Contain(shore.knot.GetComponent<SphereCollider>()));
            Assert.That(grip.enabled, Is.False, "Desktop aiming must not hit the rope span");
            AssertGripFitted(grip);
            grip.transform.hasChanged = false;
            shore.knot.FitRopeGrip(shore.knot.AttachPoint, shore.bow.position);
            Assert.That(grip.transform.hasChanged, Is.False, "Unchanged endpoints need no refit");
            Vector3 knotScale = shore.knot.transform.localScale;
            Quaternion knotRotation = shore.knot.transform.rotation;
            shore.knot.transform.localScale = Vector3.Scale(knotScale, new Vector3(0.7f, 1.4f, 0.8f));
            shore.knot.transform.rotation *= Quaternion.Euler(15f, 30f, 20f);
            shore.knot.FitRopeGrip(shore.knot.AttachPoint, shore.bow.position);
            AssertGripFitted(grip);
            shore.knot.transform.localScale = knotScale;
            shore.knot.transform.rotation = knotRotation;
            shore.knot.FitRopeGrip(shore.knot.AttachPoint, shore.bow.position);
            var interactor = CreateXrHand();
            yield return null;
            Vector3 rest = shore.knot.AttachPoint;
            interactor.StartManualInteraction((IXRSelectInteractable)shore.knot);
            Assert.That(shore.knot.IsHeld, Is.True);
            for (int pull = 1; pull <= 3; pull++)
            {
                hand.transform.position = rest + Vector3.right * 0.5f;
                yield return null;
                yield return null;
                Assert.That(shore.State.KnotPulls, Is.EqualTo(pull));
                if (pull == 3) break;
                AssertAttached();
                AssertGripFitted(grip);
                Assert.That(interactor.hasSelection && shore.knot.IsHeld, Is.True);
                Assert.That(Vector3.Distance(shore.knot.AttachPoint, hand.transform.position), Is.LessThan(0.01f));
                yield return null;
                Assert.That(shore.State.KnotPulls, Is.EqualTo(pull), "Holding cannot count twice");
                hand.transform.position = rest + Vector3.right * 0.35f;
                yield return null;
                yield return null;
                Assert.That(shore.State.KnotPulls, Is.EqualTo(pull), "Partial back-off only re-arms");
                Assert.That(shore.knot.PullDistance, Is.GreaterThan(ShoreQuestState.ResetDistance));
            }
            Assert.That(shore.State.RopeDone && shore.State.DepartureEnabled, Is.True);
            Assert.That(shore.bowLine.enabled, Is.False);
            Assert.That(grip.enabled, Is.False);
            if (interactor.hasSelection) interactor.EndManualInteraction();
            yield return null;
            Assert.That(shore.State.KnotPulls, Is.EqualTo(3));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator XrGrabFollowsTheHandAndReleaseReturnsWithoutAwardingExtraPulls()
        {
            yield return Prepare();
            var interactor = CreateXrHand();
            yield return null;
            var rest = shore.knot.AttachPoint;
            interactor.StartManualInteraction((IXRSelectInteractable)shore.knot);
            Assert.That(shore.knot.IsHeld, Is.True);
            Vector3 boatHome = shore.boat.position;
            hand.transform.position = rest + shore.knot.Outward * 0.4f;
            yield return null;
            yield return null;
            AssertAttached();
            Assert.That(Vector3.Distance(shore.knot.AttachPoint, hand.transform.position), Is.LessThan(0.01f));
            Assert.That(shore.State.KnotPulls, Is.EqualTo(1));
            Assert.That(Vector3.Distance(shore.boat.position, boatHome), Is.GreaterThan(0.0001f));
            interactor.EndManualInteraction();
            Assert.That(shore.knot.IsHeld, Is.False);
            Assert.That(shore.knot.PullDistance, Is.GreaterThan(0.3f));
            yield return new WaitForSeconds(0.8f);
            AssertAttached();
            Assert.That(shore.knot.PullDistance, Is.LessThan(0.01f));
            Assert.That(shore.State.KnotPulls, Is.EqualTo(1));
            LogAssert.NoUnexpectedReceived();
        }
    }
}
