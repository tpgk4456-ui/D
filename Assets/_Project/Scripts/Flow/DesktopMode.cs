using System;
using System.Collections.Generic;
using EyesOnTheLight.Boat;
using EyesOnTheLight.Obstacles;
using EyesOnTheLight.Shore;
using EyesOnTheLight.Story;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit.Inputs;

namespace EyesOnTheLight.Flow
{
    /// <summary>
    /// PC test mode for playing without a headset. When no XR device is active, every loaded scene's
    /// XR Origin gets a <see cref="DesktopRig"/> that drives the head and hands from mouse and keyboard,
    /// so all gameplay code keeps reading the same head/hand transforms it uses in VR.
    /// Force with the command-line flag -desktop, or disable with -xr.
    /// </summary>
    public static class DesktopMode
    {
        public static bool IsActive { get; private set; }
        public static bool ForceDesktopForTests { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            IsActive = false;
            ForceDesktopForTests = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Attach(scene);

        // isDeviceActive only turns true once the headset session is running, seconds after the first
        // scene loads (Quest Link). The display subsystem already exists by then when XR start-up
        // found a headset, and does not exist when start-up failed or is switched off.
        public static bool HeadsetAvailable()
        {
            if (XRSettings.isDeviceActive) return true;
            var displays = new List<XRDisplaySubsystem>();
            SubsystemManager.GetSubsystems(displays);
            return displays.Count > 0;
        }

        public static bool ShouldUseDesktop(bool deviceActive, string[] args)
        {
            if (args != null)
            {
                if (Array.IndexOf(args, "-xr") >= 0) return false;
                if (Array.IndexOf(args, "-desktop") >= 0) return true;
            }
            return !deviceActive;
        }

        public static void Attach(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded) return;
            IsActive = (DebugSceneControls.Available && ForceDesktopForTests)
                || ShouldUseDesktop(HeadsetAvailable(), Environment.GetCommandLineArgs());
            if (!IsActive)
            {
                if (HeadsetAvailable())
                    foreach (GameObject root in scene.GetRootGameObjects())
                    {
                        XROrigin origin = root.GetComponentInChildren<XROrigin>(true);
                        if (origin != null && origin.GetComponent<HeadsetEyeHeight>() == null)
                            origin.gameObject.AddComponent<HeadsetEyeHeight>();
                    }
                return;
            }
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                // The XRI simulator would fight the desktop rig for the head pose.
                if (root.name.Contains("Simulator")) root.SetActive(false);
            }
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                XROrigin origin = root.GetComponentInChildren<XROrigin>(true);
                if (origin != null && origin.GetComponent<DesktopRig>() == null) origin.gameObject.AddComponent<DesktopRig>();
            }
        }
    }

    [DefaultExecutionOrder(-200)]
    public sealed class DesktopRig : MonoBehaviour
    {
        public float mouseSensitivity = 0.12f;
        public float standHeight = 1.7f;
        public float duckHeightRatio = 0.65f;
        public float leanDistance = 0.35f;
        public float poseSpeed = 4f;

        private XROrigin origin;
        private Transform head, leftHand, rightHand;
        private float yaw, pitch;
        private Vector2 pose; // x = lean, y = height
        private float punchTime = -1f;
        private Vector3? punchTarget;
        public const float DeflectReach = 1.6f;
        private bool showHelp;
        public bool HelpVisible => showHelp;
        public bool ControlsTagVisible => !showHelp && Time.unscaledTime - sceneStarted < 8f;
        private float sceneStarted;
        private TitleMenu title;
        private GUIStyle style, bigStyle;
        private Texture2D white;
        private ShoreSceneController shore;

        private const float PunchOut = 0.09f, PunchHold = 0.06f, PunchBack = 0.15f;

        private void Awake()
        {
            origin = GetComponent<XROrigin>();
            head = origin.Camera != null ? origin.Camera.transform : null;
            leftHand = FindChild("Left Controller");
            rightHand = FindChild("Right Controller");
            shore = FindAnyObjectByType<ShoreSceneController>();
            title = FindAnyObjectByType<TitleMenu>();
            sceneStarted = Time.unscaledTime;

            foreach (var modality in GetComponentsInChildren<XRInputModalityManager>(true)) modality.enabled = false;
            DisableTracking(head);
            DisableTracking(leftHand);
            DisableTracking(rightHand);
            if (leftHand != null) leftHand.gameObject.SetActive(true);
            if (rightHand != null) rightHand.gameObject.SetActive(true);

            var arm = GetComponent<ArmSwingLocomotion>();
            if (arm != null) arm.useHandMotion = false;

            if (head != null)
            {
                // XROrigin applies CameraYOffset when OpenXR cannot establish floor tracking.
                // Desktop owns the eye height; leaving that offset adds another 1.7 m. Disable
                // late XR initialization and clear the offset before placing either head or UI.
                origin.enabled = false;
                origin.StopAllCoroutines();
                ClearTrackingOffset();
                ConfigureCamera(origin.Camera);
                if (head.GetComponent<AudioListener>() == null) head.gameObject.AddComponent<AudioListener>();
                SetLookAngles(0f, 0f);
                pose = new Vector2(0f, standHeight);
                head.localPosition = new Vector3(0f, standHeight, 0f);
                if (title != null) title.RefreshPresentation();
            }
            PlaceHands(0f);
        }

        private void Start()
        {
            // A simulator already in sceneLoaded's invocation list still gets that callback after
            // Attach disables it. Its offset restoration writes a world position, so reclaim the
            // local offset after all scene-loaded callbacks, before the first desktop frame.
            ClearTrackingOffset();
            ConfigureCamera(origin.Camera);
            if (title != null) title.RefreshPlacement();
        }

        // URP uses allowXRRendering, not Camera.stereoTargetEye. Reclaim the mono projection
        // after failed OpenXR startup, without disabling XR startup for the Quest Link build.
        public static void ConfigureCamera(Camera camera)
        {
            if (camera == null) return;
            camera.GetUniversalAdditionalCameraData().allowXRRendering = false;
            camera.usePhysicalProperties = false;
            camera.orthographic = false;
            camera.fieldOfView = 60f;
            camera.rect = new Rect(0f, 0f, 1f, 1f);
            camera.ResetAspect(); // Automatic aspect follows the current backbuffer, including resize.
            camera.ResetProjectionMatrix();
            camera.ResetWorldToCameraMatrix();
        }

        private void ClearTrackingOffset()
        {
            if (origin.CameraFloorOffsetObject == null) return;
            var offset = origin.CameraFloorOffsetObject.transform;
            offset.localPosition = Vector3.zero;
            offset.localRotation = Quaternion.identity;
        }

        /// <summary>Set camera look in degrees relative to the rig, using the mouse-look pitch limits.</summary>
        public void SetLookAngles(float yawDegrees, float pitchDegrees)
        {
            yaw = yawDegrees;
            pitch = Mathf.Clamp(pitchDegrees, -80f, 80f);
            if (head != null) head.localRotation = Quaternion.Euler(pitch, yaw, 0f);
        }

        private Transform FindChild(string childName)
        {
            foreach (Transform t in GetComponentsInChildren<Transform>(true)) if (t.name == childName) return t;
            return null;
        }

        private static void DisableTracking(Transform t)
        {
            if (t == null) return;
            foreach (var driver in t.GetComponents<TrackedPoseDriver>()) driver.enabled = false;
        }

        private void Update()
        {
            if (head == null) return;
            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;

            if (kb != null && kb.escapeKey.wasPressedThisFrame) Cursor.lockState = CursorLockMode.None;
            if (kb != null && kb.f1Key.wasPressedThisFrame) showHelp = !showHelp;

            // The XR UI input module owns free-cursor title clicks and hover states.
            if (title != null && title.IsShowing)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                PlaceHands(Time.deltaTime);
                return;
            }

            if (mouse != null && Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 delta = mouse.delta.ReadValue() * mouseSensitivity;
                SetLookAngles(yaw + delta.x, pitch - delta.y);
            }
            head.localRotation = Quaternion.Euler(pitch, yaw, 0f);

            bool duck = kb != null && (kb.leftCtrlKey.isPressed || kb.rightCtrlKey.isPressed);
            float lean = 0f;
            if (shore == null && kb != null && kb.qKey.isPressed) lean -= leanDistance;
            if (shore == null && kb != null && kb.eKey.isPressed) lean += leanDistance;
            Vector2 target = new Vector2(lean, duck ? standHeight * duckHeightRatio : standHeight);
            pose = Vector2.MoveTowards(pose, target, poseSpeed * Time.deltaTime);
            // Lean along the head's right axis on the floor plane, expressed in tracking space.
            Vector3 right = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
            head.localPosition = new Vector3(right.x * pose.x, pose.y, right.z * pose.x);

            if (shore != null && kb != null)
            {
                var movement = new Vector2((kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0),
                    (kb.wKey.isPressed ? 1 : 0) - (kb.sKey.isPressed ? 1 : 0));
                shore.WalkDesktop(Vector2.ClampMagnitude(movement, 1), Time.deltaTime);
                if (kb.eKey.wasPressedThisFrame) shore.ToggleDesktopGrab();
            }


            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                if (Cursor.lockState != CursorLockMode.Locked) Cursor.lockState = CursorLockMode.Locked;
                else Click();
            }
            PlaceHands(Time.deltaTime);
        }

        private void Click()
        {
            Camera cam = origin.Camera;
            Vector2 center = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            foreach (Button button in FindObjectsByType<Button>())
            {
                if (!button.isActiveAndEnabled || !button.IsInteractable()) continue;
                var rect = (RectTransform)button.transform;
                if (Vector3.Dot(rect.position - cam.transform.position, cam.transform.forward) <= 0f) continue;
                if (!RectTransformUtility.RectangleContainsScreenPoint(rect, center, cam)) continue;
                button.onClick.Invoke();
                return;
            }
            foreach (StormEvents storm in FindObjectsByType<StormEvents>())
            {
                if (!storm.CanChooseLight || storm.LightTarget == null) continue;
                Vector3 toLight = storm.LightTarget.position - cam.transform.position;
                if (Vector3.Angle(cam.transform.forward, toLight) < 12f && storm.ChooseLight()) return;
            }
            if (shore != null && shore.SelectBoat(new Ray(cam.transform.position, cam.transform.forward))) return;
            BeginDeflect();
        }

        // Select a reachable target, then feed a real synthetic hand path to PoseHistory.
        // No result/event is granted here; the same swept judge decides XR and desktop hits.
        public void BeginDeflect()
        {
            punchTarget = null;
            float nearest = DeflectReach;
            foreach (var debris in FindObjectsByType<FlyingDebris>())
            {
                if (debris.Phase != ObstaclePhase.Active || debris.IsResolved
                    || (debris.Context.gauge != null && debris.Context.gauge.Paused)) continue;
                Vector3 delta = debris.transform.position - head.position;
                if (Vector3.Dot(delta, head.forward) <= 0f || delta.magnitude > nearest) continue;
                nearest = delta.magnitude;
                punchTarget = rightHand != null && rightHand.parent != null
                    ? rightHand.parent.InverseTransformPoint(debris.transform.position) : debris.transform.position;
            }
            punchTime = 0f;
        }

        private void PlaceHands(float dt)
        {
            if (head == null) return;
            Quaternion yawRot = Quaternion.Euler(0f, yaw, 0f);
            Vector3 headLocal = head.localPosition;
            if (leftHand != null)
            {
                leftHand.localPosition = headLocal + yawRot * new Vector3(-0.22f, -0.4f, 0.3f);
                leftHand.localRotation = yawRot;
            }
            if (rightHand == null) return;
            Vector3 rest = headLocal + yawRot * new Vector3(0.22f, -0.4f, 0.3f);
            Vector3 strike = headLocal + head.localRotation * new Vector3(0.05f, 0f, 0.65f);
            if (punchTarget.HasValue) strike = punchTarget.Value;
            float t = 0f;
            if (punchTime >= 0f)
            {
                punchTime += dt;
                if (punchTime < PunchOut) t = punchTime / PunchOut;
                else if (punchTime < PunchOut + PunchHold) t = 1f;
                else if (punchTime < PunchOut + PunchHold + PunchBack) t = 1f - (punchTime - PunchOut - PunchHold) / PunchBack;
                else punchTime = -1f;
            }
            rightHand.localPosition = Vector3.Lerp(rest, strike, t);
            rightHand.localRotation = head.localRotation;
        }

        private void OnDisable()
        {
            Cursor.lockState = CursorLockMode.None;
        }

        private void OnGUI()
        {
            if (title != null && title.IsShowing) return;
            if (style == null)
            {
                Font font = WorldSpaceUI.DefaultFont();
                style = new GUIStyle(GUI.skin.label) { font = font, fontSize = 16, richText = true };
                style.normal.textColor = Color.white;
                bigStyle = new GUIStyle(style) { fontSize = 28, alignment = TextAnchor.MiddleCenter };
                white = Texture2D.whiteTexture;
            }
            // Crosshair
            GUI.Label(new Rect(Screen.width * 0.5f - 20f, Screen.height * 0.5f - 20f, 40f, 40f), "+", bigStyle);

            if (Cursor.lockState != CursorLockMode.Locked)
            {
                GUI.Label(new Rect(0f, Screen.height * 0.5f + 30f, Screen.width, 40f),
                    Localization.Text("desktop_unlock"), bigStyle);
            }

            float y = 10f;
            float helpX = shore != null ? Screen.width - 390f : 10f;
            bool boatHelp = FindAnyObjectByType<BoatProgress>() != null;
            if (ControlsTagVisible)
                GUI.Label(new Rect(helpX + 10f, y + 4f, 180f, 24f), Localization.Text("controls_tag"), style);
            if (showHelp)
            {
                Box(new Rect(helpX, y, 380f, boatHelp ? 390f : 330f));
                GUI.Label(new Rect(helpX + 10f, y + 4f, 360f, 24f), Localization.Format("desktop_heading", Localization.Text("hide")), style);
                GUI.Label(new Rect(helpX + 10f, y + 32f, 360f, boatHelp ? 360f : 300f), Localization.Text(shore != null ? "desktop_shore_help" : boatHelp ? "desktop_boat_tasks" : "desktop_help") +
                    (DebugSceneControls.Available ? Localization.Text("desktop_debug_help") : ""), style);
            }

            var gauge = GetComponent<WindUpGauge>();
            if (gauge == null) return;
            var sink = GetComponent<SinkRescueController>();
            var pose = GetComponent<BodyPoseDetector>();
            var spawner = FindAnyObjectByType<ObstacleSpawner>();

            float w = 360f, x = Screen.width - w - 10f;
            Box(new Rect(x, 10f, w, 110f));
            string focus = Localization.Text(gauge.IsFocused ? "focus_on" : "focus_off");
            string state = sink != null ? Localization.Text("state_" + sink.State) : "-";
            string section = spawner != null && spawner.CurrentSection != null ? Localization.Resolve("section_" + spawner.CurrentSection.sectionName) : "-";
            string body = pose == null ? "-" : Localization.Text(pose.IsDucking ? "pose_duck" : pose.IsLeaningLeft ? "pose_left" : pose.IsLeaningRight ? "pose_right" : "pose_stand");
            GUI.Label(new Rect(x + 10f, 14f, w - 20f, 100f),
                Localization.Format("hud_status", focus, state, body, section,
                    sink != null ? sink.RescueCount : 0, FormatTime(RunStats.Current.Time)), style);
        }

        private void Box(Rect r)
        {
            GUI.color = new Color(0f, 0f, 0f, 0.55f);
            GUI.DrawTexture(r, white != null ? white : Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        private static string FormatTime(float seconds)
        {
            int s = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return (s / 60) + ":" + (s % 60).ToString("00");
        }
    }
}
