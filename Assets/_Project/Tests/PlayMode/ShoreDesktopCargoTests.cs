using System.Collections;
using EyesOnTheLight.Flow;
using EyesOnTheLight.Shore;
using EyesOnTheLight.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EyesOnTheLight.Tests
{
    // Keep DesktopRig enabled: every pickup, load and drop goes through its real E-key polling.
    public sealed class ShoreDesktopCargoTests
    {
        private bool previousDesktop;
        private float previousTimeScale;
        private InputSettings.UpdateMode previousUpdateMode;
        private InputSettings.BackgroundBehavior previousBackground;
        private InputSettings.EditorInputBehaviorInPlayMode previousEditorInput;
        private Keyboard keyboard, previousKeyboard;
        private Mouse mouse, previousMouse;
        private CursorLockMode previousCursorLock;
        private bool previousCursorVisible;
        private ShoreSceneController shore;
        private DesktopRig rig;

        [SetUp]
        public void SetUp()
        {
            previousDesktop = DesktopMode.ForceDesktopForTests;
            previousTimeScale = Time.timeScale;
            previousKeyboard = Keyboard.current;
            previousMouse = Mouse.current;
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
            Time.timeScale = 1f;
            keyboard = InputSystem.AddDevice<Keyboard>();
            mouse = InputSystem.AddDevice<Mouse>();
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
                if (mouse != null && mouse.added) InputSystem.RemoveDevice(mouse);
                if (previousKeyboard != null && previousKeyboard.added) previousKeyboard.MakeCurrent();
                if (previousMouse != null && previousMouse.added) previousMouse.MakeCurrent();
            }
            finally
            {
                var settings = InputSystem.settings;
                settings.updateMode = previousUpdateMode;
                settings.backgroundBehavior = previousBackground;
                settings.editorInputBehaviorInPlayMode = previousEditorInput;
                DesktopMode.ForceDesktopForTests = previousDesktop;
                Time.timeScale = previousTimeScale;
                Cursor.lockState = previousCursorLock;
                Cursor.visible = previousCursorVisible;
            }
        }

        private IEnumerator LoadShore()
        {
            float deadline = Time.realtimeSinceStartup + 12f;
            while (SceneFlow.Instance != null && SceneFlow.Instance.IsTransitioning && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(SceneFlow.Instance == null || !SceneFlow.Instance.IsTransitioning, Is.True);
            yield return SceneManager.LoadSceneAsync(SceneNames.S0_Lakeshore);
            yield return null;
            yield return null;
            shore = Object.FindAnyObjectByType<ShoreSceneController>();
            rig = shore.origin.GetComponent<DesktopRig>();
            Assert.That(DesktopMode.IsActive && rig.isActiveAndEnabled, Is.True);
            Object.FindAnyObjectByType<TitleMenu>().Begin();
            shore.Story.Dialogue.Skip();
            Assert.That(shore.CanExplore, Is.True);
            yield return null;
        }

        private ShoreItem Basket()
        {
            foreach (var item in Object.FindObjectsByType<ShoreItem>())
                if (item.kind == ShoreItemKind.Basket && !item.Locked) return item;
            Assert.Fail("S0 must contain an available basket");
            return null;
        }

        private void StandAt(Vector3 point)
        {
            Vector3 ground = shore.walkArea.Clamp(point);
            shore.origin.position += ground - new Vector3(shore.head.position.x, shore.origin.position.y, shore.head.position.z);
            Physics.SyncTransforms();
        }

        private IEnumerator AimAt(Vector3 point)
        {
            Vector3 direction = shore.origin.InverseTransformDirection(point - shore.head.position);
            Vector3 planar = Vector3.ProjectOnPlane(direction, Vector3.up);
            float yaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            float pitch = -Mathf.Atan2(direction.y, planar.magnitude) * Mathf.Rad2Deg;
            // Cargo targeting needs an actual live camera direction, not OS cursor capture.
            // Batchmode has no focused Game View to keep the cursor locked for mouse deltas.
            Cursor.lockState = CursorLockMode.None;
            rig.SetLookAngles(yaw, pitch);
            yield return null;
            yield return null;
            Assert.That(rig.isActiveAndEnabled, Is.True);
            Assert.That(Vector3.Angle(shore.head.forward, point - shore.head.position), Is.LessThan(1f),
                "The enabled desktop rig must keep the live camera aimed at the cargo target");
            Physics.SyncTransforms();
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

        private IEnumerator HoldOnClearSand(ShoreItem item)
        {
            item.gameObject.SetActive(true);
            StandAt(new Vector3(-7f, 0, 0));
            Physics.SyncTransforms();
            var box = item.GetComponent<BoxCollider>();
            Vector3 ground = shore.walkArea.Clamp(new Vector3(-7f, 0, 1.4f));
            item.transform.position += ground + Vector3.up * 0.9f - box.bounds.center;
            Physics.SyncTransforms();
            yield return AimAt(box.bounds.center);
            Assert.That(shore.DesktopPromptKey, Is.EqualTo("desktop_pick_up"));
            yield return PressE();
            Assert.That(shore.DesktopHeldItem, Is.SameAs(item));
            Assert.That(item.DesktopHeld && item.HasBeenPickedUp, Is.True);
        }

        private Bounds HullBounds()
        {
            var colliders = shore.boat.GetComponent<ShoreBoat>().colliders;
            Assert.That(colliders.Count, Is.GreaterThan(0));
            Bounds bounds = colliders[0].bounds;
            for (int i = 1; i < colliders.Count; i++) bounds.Encapsulate(colliders[i].bounds);
            return bounds;
        }

        private IEnumerator LookAtHullFromTwoAndAHalfMetres()
        {
            Vector3 center = HullBounds().center;
            // The boat floats off the beach, so no dry sand lies 2.5 m from the hull centre.
            // Stand on the dry sand nearest the hull and require the hull itself within reach.
            StandAt(center + Vector3.left * 2.5f);
            float fromCentre = Vector3.ProjectOnPlane(center - shore.head.position, Vector3.up).magnitude;
            Assert.That(fromCentre, Is.GreaterThan(1.5f).And.LessThanOrEqualTo(3.5f),
                "The player stands on the dry sand nearest the boat, not inside it");
            yield return AimAt(center);
        }

        private void AssertLoadPrompt()
        {
            Assert.That(shore.DesktopPromptKey, Is.EqualTo("desktop_place_boat"));
            var prompt = Object.FindAnyObjectByType<InteractionPrompt>();
            prompt.RefreshPresentation();
            Assert.That(prompt.IsShowing, Is.True);
            Assert.That(prompt.CurrentControlKey, Is.EqualTo("control_e"));
            Assert.That(prompt.CurrentActionKey, Is.EqualTo("prompt_place_boat"));
        }

        private void AssertDryFootprint(ShoreItem item)
        {
            Physics.SyncTransforms();
            Bounds bounds = item.GetComponent<BoxCollider>().bounds;
            for (int x = -1; x <= 1; x++)
                for (int z = -1; z <= 1; z++)
                {
                    Vector3 point = bounds.center + new Vector3(x * bounds.extents.x, 0, z * bounds.extents.z);
                    Assert.That(shore.walkArea.TryGround(point, out var ground), Is.True, "Entire prop must remain within dry walk bounds");
                    Assert.That(bounds.min.y, Is.GreaterThanOrEqualTo(ground.y - 0.06f));
                }
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator BasketLoadsFromHullCentreWithVisiblePromptBeforeRequiredQuests()
        {
            yield return LoadShore();
            var basket = Basket();
            yield return HoldOnClearSand(basket);
            yield return LookAtHullFromTwoAndAHalfMetres();
            Assert.That(Vector3.Angle(shore.head.forward, shore.sockets[2].transform.position - shore.head.position),
                Is.GreaterThan(25f), "Regression must target the hull rather than the old socket cone");
            AssertLoadPrompt();
            yield return AimAt(shore.sockets[2].glow.transform.position);
            AssertLoadPrompt();
            Vector3 center = HullBounds().center;
            yield return AimAt(new Vector3(center.x, shore.head.position.y, center.z));
            AssertLoadPrompt();
            yield return AimAt(center);
            AssertLoadPrompt();
            yield return PressE();
            Assert.That(basket.Locked, Is.True);
            Assert.That(shore.DesktopHeldItem, Is.Null);
            Assert.That(shore.sockets[2].Filled, Is.True);
            Assert.That(shore.sockets[2].glow.activeSelf, Is.False);
            Assert.That(basket.GetComponent<Rigidbody>().isKinematic, Is.True);
            Assert.That(shore.State.BasketLoaded && ShoreRunProgress.BasketLoaded, Is.True);
            Assert.That(shore.Story.Quests.Model.Get("Q3").Progress, Is.EqualTo(1));
            Assert.That(shore.State.OarsLoaded, Is.Zero);
            Assert.That(shore.State.RopeDone, Is.False);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator BothOarsLoadAtHullAndLeaveTheBasketSlotAvailable()
        {
            yield return LoadShore();
            foreach (var oar in new[] { shore.firstOar, shore.hiddenOar })
            {
                yield return HoldOnClearSand(oar);
                yield return LookAtHullFromTwoAndAHalfMetres();
                AssertLoadPrompt();
                yield return PressE();
                Assert.That(oar.Locked, Is.True);
                Assert.That(shore.DesktopHeldItem, Is.Null);
            }
            Assert.That(shore.State.OarsLoaded, Is.EqualTo(2));
            Assert.That(shore.sockets[0].Filled && shore.sockets[1].Filled, Is.True);
            Assert.That(shore.sockets[2].Filled, Is.False);
            var basket = Basket();
            yield return HoldOnClearSand(basket);
            yield return LookAtHullFromTwoAndAHalfMetres();
            AssertLoadPrompt();
            yield return PressE();
            Assert.That(basket.Locked && shore.State.BasketLoaded, Is.True);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator BasketAndOarDroppedFacingLakeStayOnDrySandForThreeSeconds()
        {
            yield return LoadShore();
            foreach (var item in new[] { Basket(), shore.firstOar })
            {
                yield return HoldOnClearSand(item);
                StandAt(new Vector3(20f, 0, 0));
                yield return AimAt(shore.head.position + Vector3.right * 10f);
                Vector3 waterTarget = shore.head.position + Vector3.right * 1.1f;
                Assert.That(shore.walkArea.TryGround(waterTarget, out _), Is.False, "Intended release point is beyond the waterline");
                Assert.That(shore.DesktopPromptKey, Is.EqualTo("desktop_put_down"));
                yield return PressE();
                Assert.That(shore.DesktopHeldItem, Is.Null);
                var body = item.GetComponent<Rigidbody>();
                Assert.That(body.isKinematic, Is.False);
                Assert.That(body.useGravity, Is.True);
                float startY = body.position.y;
                Vector3 release = body.position;
                float until = Time.fixedTime + 3f;
                while (Time.fixedTime < until)
                {
                    yield return new WaitForFixedUpdate();
                    AssertDryFootprint(item);
                }
                Assert.That(body.position.y, Is.LessThan(startY - 0.1f));
                Assert.That(Vector3.ProjectOnPlane(body.position - release, Vector3.up).magnitude, Is.LessThan(0.03f));
                Assert.That(body.linearVelocity.magnitude, Is.LessThan(0.1f));
                Assert.That(Vector3.Distance(body.position, new Vector3(-7f, body.position.y, 1.4f)), Is.GreaterThan(1f),
                    "Drop must settle near the waterline, not use its distant spawn as a shortcut");
            }
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator BasketAtLakeSurfaceRespawnsDryAndCanStillCompleteItsQuest()
        {
            yield return LoadShore();
            var basket = Basket();
            Vector3 home = basket.transform.position;
            basket.transform.position = new Vector3(12f, 0, 0);
            Physics.SyncTransforms();
            Assert.That(shore.walkArea.TryGround(basket.transform.position, out _), Is.False);
            yield return null;
            yield return null;
            AssertDryFootprint(basket);
            Assert.That(Vector3.ProjectOnPlane(basket.transform.position - home, Vector3.up).magnitude, Is.LessThan(1f));
            Assert.That(basket.CanPickUp, Is.True);
            Assert.That(shore.State.BasketLoaded, Is.False);
            yield return HoldOnClearSand(basket);
            yield return LookAtHullFromTwoAndAHalfMetres();
            AssertLoadPrompt();
            yield return PressE();
            Assert.That(shore.Story.Quests.Model.Get("Q3").Progress, Is.EqualTo(1));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator LoadPromptRejectsLookingAwayDistanceDisabledSlotAndDialogue()
        {
            yield return LoadShore();
            var basket = Basket();
            yield return HoldOnClearSand(basket);
            yield return AimAt(HullBounds().center);
            Assert.That(shore.DesktopPromptKey, Is.EqualTo("desktop_put_down"), "Boat is out of reach");
            yield return LookAtHullFromTwoAndAHalfMetres();
            AssertLoadPrompt();
            // Look directly away from the boat (a fixed world axis depends on where the sand lets us stand).
            Vector3 awayFromBoat = Vector3.ProjectOnPlane(shore.head.position - HullBounds().center, Vector3.up).normalized;
            yield return AimAt(shore.head.position + awayFromBoat * 10f);
            Assert.That(shore.DesktopPromptKey, Is.EqualTo("desktop_put_down"));
            yield return AimAt(HullBounds().center);
            shore.sockets[2].socketActive = false;
            Assert.That(shore.DesktopPromptKey, Is.EqualTo("desktop_put_down"));
            shore.sockets[2].socketActive = true;
            shore.Story.PlaySequence(new[] { "S0_14" });
            Assert.That(shore.DesktopPromptKey, Is.Null);
            yield return PressE();
            Assert.That(shore.DesktopHeldItem, Is.SameAs(basket));
            shore.Story.Dialogue.Skip();
            yield return null;
            AssertLoadPrompt();
            yield return PressE();
            Assert.That(basket.Locked, Is.True);
            var extraBasket = Basket();
            yield return HoldOnClearSand(extraBasket);
            yield return LookAtHullFromTwoAndAHalfMetres();
            Assert.That(shore.DesktopPromptKey, Is.EqualTo("desktop_put_down"), "Filled basket slot cannot consume another basket");
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator FailedDrySandQueryKeepsHoldingUntilASafeDropIsAvailable()
        {
            yield return LoadShore();
            var basket = Basket();
            yield return HoldOnClearSand(basket);
            var sand = shore.walkArea.sand;
            shore.walkArea.sand = null;
            try
            {
                yield return PressE();
                Assert.That(shore.DesktopHeldItem, Is.SameAs(basket));
                Assert.That(basket.DesktopHeld, Is.True);
                Assert.That(basket.GetComponent<Rigidbody>().isKinematic, Is.True);
            }
            finally { shore.walkArea.sand = sand; }
            yield return PressE();
            Assert.That(shore.DesktopHeldItem, Is.Null);
            AssertDryFootprint(basket);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator NetEInteractionStillMovesItOntoSandAndRevealsTheHiddenOar()
        {
            yield return LoadShore();
            StandAt(new Vector3(-7f, 0, 0));
            var net = shore.net;
            var box = net.GetComponent<BoxCollider>();
            Vector3 ground = shore.walkArea.Clamp(new Vector3(-7f, 0, 1.4f));
            net.transform.position += ground + Vector3.up * box.bounds.extents.y - box.bounds.center;
            Physics.SyncTransforms();
            yield return AimAt(box.bounds.center);
            Assert.That(shore.DesktopPromptKey, Is.EqualTo("desktop_pick_up"));
            yield return PressE();
            float deadline = Time.time + 2f;
            while (!shore.hiddenOar.gameObject.activeSelf && Time.time < deadline) yield return null;
            Assert.That(net.Locked, Is.True);
            Assert.That(shore.DesktopHeldItem, Is.Null, "Net keeps its authored move-aside interaction");
            Assert.That(shore.hiddenOar.gameObject.activeSelf, Is.True);
            AssertDryFootprint(net);
            LogAssert.NoUnexpectedReceived();
        }
    }
}
