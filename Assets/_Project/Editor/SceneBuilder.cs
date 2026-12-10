using System;
using System.Collections.Generic;
using System.Linq;
using EyesOnTheLight.Boat;
using EyesOnTheLight.Ending;
using EyesOnTheLight.Flow;
using EyesOnTheLight.Obstacles;
using EyesOnTheLight.Shore;
using Unity.Collections;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Gravity;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;
using Object = UnityEngine.Object;

namespace EyesOnTheLight.EditorTools
{
    /// <summary>Rebuildable placeholder scenes. All generated asset paths and GUIDs remain stable on rerun.</summary>
    public static partial class SceneBuilder
    {
        public const string SceneFolder = "Assets/_Project/Scenes";
        public const string GeneratedFolder = "Assets/_Project/Generated";
        public const string ArtFolder = "Assets/_Project/Art";
        private static readonly string[] SkyImages = { "Sky_Day", "Sky_Storm", "Sky_Storm", "Sky_Dawn" };
        private static readonly string[] WaterModels = { "Water_Day", "Water_Storm_Boat", "Water_Storm", "Water_Dawn" };
        public static readonly string[] ScenePaths =
        {
            SceneFolder + "/S0_Lakeshore.unity", SceneFolder + "/S1_Boat.unity",
            SceneFolder + "/S2_WalkOnWater.unity", SceneFolder + "/S3_ReachJesus.unity"
        };

        private sealed class Rig
        {
            public XROrigin origin;
            public Transform head, left, right;
            public BodyPoseDetector pose;
            public FearLookDetector fear;
            public WindUpGauge gauge;
            public ArmSwingLocomotion arm;
            public SinkRescueController sink;
            public PlayerContext Context(Transform target) => new PlayerContext
            {
                head = head, leftHand = left, rightHand = right, originRoot = origin.Origin.transform,
                pose = pose, gauge = gauge, sinkController = sink, lightTarget = target
            };
        }

        private sealed class Palette
        {
            public Material water, wood, shore, cloth, glow, rain;
            public Material[] skies, skyboxes;
            public Material lowPoly, shoreLowPoly, jesus, halo, haloNear, column, reflection, core, lightning, spray;
            public VolumeProfile environment, sinking;
            public List<StageSection> stages;
        }

        [MenuItem("Eyes on the Light/2. Build All Scenes")]
        public static void BuildAllScenes() => BuildAll.Run();

        /// <summary>Requires already compiled samples; tests call this directly, never importing scripts mid-test.</summary>
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Leave Play mode before building scenes.");
            XRProjectSetup.EnsureRuntimeShaders();
            XriSamples.RequireImported();
            var rigPrefab = XriSamples.FindPrefab("XR Origin (XR Rig)", "Starter Assets");
            var rayPrefab = XriSamples.FindPrefab("Ray Interactor", "Starter Assets");
            var simulatorPrefab = XriSamples.SimulatorPrefab();
            EnsureFolder(SceneFolder);
            EnsureFolder(GeneratedFolder);
            CreateAudioCatalog();
            Palette palette = CreateAssets();
            for (int index = 0; index < ScenePaths.Length; index++)
            {
                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                bool storm = index == 1 || index == 2;
                CreateEnvironment(index, palette, out WeatherController weather);
                new GameObject("XR Interaction Manager").AddComponent<XRInteractionManager>();
                Rig rig = CreateRig(rigPrefab, rayPrefab, index);
                GameObject simulator = (GameObject)PrefabUtility.InstantiatePrefab(simulatorPrefab);
                simulator.name = "XR Simulator (Editor Only)";
                simulator.tag = "EditorOnly";
                simulator.AddComponent<EditorOnlySimulator>();
                var subtitles = new GameObject("Subtitle").AddComponent<Subtitle>();
                subtitles.Configure(rig.head);
                WorldSpaceUI.EnsureEventSystem();

                // Only S0 serializes SceneFlow. Other scenes resolve its persistent instance at runtime.
                if (index == 0)
                {
                    var flow = new GameObject("SceneFlow (Persistent)").AddComponent<SceneFlow>();
                    var shore = CreateShore(rig, palette);
                    var title = new GameObject("TitleMenu").AddComponent<TitleMenu>();
                    title.shore = shore;
                    title.Configure(flow, rig.head, subtitles);
                }
                else if (index == 1) CreateBoat(rig, subtitles, weather, palette);
                else if (index == 2) CreateWalking(rig, palette);
                else CreateEnding(rig, subtitles, weather, palette);

                var prompts = new GameObject("Interaction Prompts").AddComponent<InteractionPrompt>();
                prompts.Configure(rig.head);

                weather.stormOnStart = storm;
                // Preserve prefab overrides on rig children and on its newly configured rays.
                foreach (var root in scene.GetRootGameObjects())
                    foreach (Component component in root.GetComponentsInChildren<Component>(true))
                        if (component != null && PrefabUtility.IsPartOfPrefabInstance(component))
                            PrefabUtility.RecordPrefabInstancePropertyModifications(component);
                if (!EditorSceneManager.SaveScene(scene, ScenePaths[index]))
                    throw new InvalidOperationException("Could not save " + ScenePaths[index]);
            }
            EditorBuildSettings.scenes = ScenePaths.Select(p => new EditorBuildSettingsScene(p, true)).ToArray();
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(ScenePaths[0], OpenSceneMode.Single);
        }

        public static void EnsureFolder(string path)
        {
            string[] parts = path.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }

        private static Rig CreateRig(GameObject prefab, GameObject rayPrefab, int index)
        {
            var root = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            root.name = "XR Origin (XR Rig)";
            var rig = new Rig { origin = root.GetComponent<XROrigin>() };
            if (rig.origin == null || rig.origin.Camera == null || rig.origin.CameraFloorOffsetObject == null)
                throw new InvalidOperationException("Starter rig is missing XROrigin, Camera, or Camera Offset.");
            rig.head = rig.origin.Camera.transform;
            rig.origin.CameraFloorOffsetObject.AddComponent<CameraImpactShake>();
            rig.left = root.GetComponentsInChildren<Transform>(true).Single(t => t.name == "Left Controller");
            rig.right = root.GetComponentsInChildren<Transform>(true).Single(t => t.name == "Right Controller");
            rig.origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;
            rig.origin.CameraYOffset = 1.7f; // Used if the runtime falls back to device tracking.
            rig.origin.CameraFloorOffsetObject.transform.localPosition = Vector3.zero;
            rig.origin.CameraFloorOffsetObject.transform.localRotation = Quaternion.identity;
            rig.head.localPosition = Vector3.up * 1.7f;
            rig.head.localRotation = Quaternion.identity;
            rig.origin.Camera.tag = "MainCamera";
            if (rig.head.GetComponent<AudioListener>() == null) rig.head.gameObject.AddComponent<AudioListener>();
            rig.origin.Camera.nearClipPlane = 0.05f;
            rig.origin.Camera.farClipPlane = 1200f;
            var cameraData = rig.origin.Camera.GetUniversalAdditionalCameraData();
            cameraData.renderPostProcessing = true;
            cameraData.volumeLayerMask = 1; // Generated global volumes are on Default.
            root.transform.position = Vector3.zero;

            rig.pose = root.AddComponent<BodyPoseDetector>();
            rig.pose.head = rig.head;
            rig.pose.calibrationInput = new InputActionProperty(new InputAction("Calibrate standing pose", InputActionType.Button,
                binding: "<Keyboard>/c"));
            rig.fear = root.AddComponent<FearLookDetector>();
            rig.fear.head = rig.head;
            if (index == 2)
            {
                rig.gauge = root.AddComponent<WindUpGauge>();
                rig.gauge.head = rig.head;
                rig.gauge.fearLookDetector = rig.fear;
            }
            rig.sink = root.AddComponent<SinkRescueController>();
            rig.sink.xrOrigin = rig.origin;
            rig.sink.cameraOffset = rig.origin.CameraFloorOffsetObject.transform;
            rig.sink.gauge = rig.gauge;
            rig.sink.enabled = index == 2;
            rig.arm = root.AddComponent<ArmSwingLocomotion>();
            rig.arm.xrOrigin = rig.origin;
            rig.arm.head = rig.head;
            rig.arm.leftHand = rig.left;
            rig.arm.rightHand = rig.right;
            rig.arm.gauge = rig.gauge;
            rig.arm.sinkRescue = rig.sink;
            rig.arm.enabled = index == 2;
            var hitboxObject = Child("Head Hitbox", root.transform, rig.head.position);
            var hitbox = hitboxObject.AddComponent<HeadHitbox>();
            hitbox.head = rig.head;
            hitbox.Configure();

            // Gravity is a separate provider in XRI 3.6; disable it so the water remains the floor.
            foreach (var gravity in root.GetComponentsInChildren<GravityProvider>(true)) gravity.useGravity = false;
            // Keep the serialized legacy flag consistent with GravityProvider to avoid XRI's migration warning.
#pragma warning disable CS0618
            foreach (var move in root.GetComponentsInChildren<ContinuousMoveProvider>(true)) move.useGravity = false;
#pragma warning restore CS0618
            if (index == 0)
            {
                foreach (var provider in root.GetComponentsInChildren<LocomotionProvider>(true))
                    provider.enabled = provider is TeleportationProvider || provider is SnapTurnProvider;
                foreach (var turn in root.GetComponentsInChildren<SnapTurnProvider>(true))
                {
                    turn.turnAmount = 45f;
                    turn.enableTurnAround = false;
                    turn.leftHandTurnInput = new XRInputValueReader<Vector2>("Unused left snap turn");
                }
                foreach (var behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (behaviour == null || behaviour.GetType().FullName !=
                        "UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets.ControllerInputActionManager") continue;
                    var serialized = new SerializedObject(behaviour);
                    serialized.FindProperty("m_SmoothMotionEnabled").boolValue = false;
                    serialized.FindProperty("m_SmoothTurnEnabled").boolValue = false;
                    // S0 uses the left stick for teleport and right stick for snap turn only.
                    if (behaviour.transform.IsChildOf(rig.right))
                    {
                        serialized.FindProperty("m_TeleportMode").objectReferenceValue = null;
                        serialized.FindProperty("m_TeleportModeCancel").objectReferenceValue = null;
                    }
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }
            }
            if (index == 1 || index == 2)
            {
                foreach (var provider in root.GetComponentsInChildren<LocomotionProvider>(true)) provider.enabled = false;
                // Prevent the sample input manager switching the interaction rays into teleport mode.
                // These serialized fields were checked in Starter Assets/Scripts/ControllerInputActionManager.cs.
                foreach (var behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (behaviour == null || behaviour.GetType().FullName !=
                        "UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets.ControllerInputActionManager") continue;
                    var serialized = new SerializedObject(behaviour);
                    foreach (string field in new[] { "m_TeleportMode", "m_TeleportModeCancel", "m_TeleportInteractor" })
                    {
                        var property = serialized.FindProperty(field);
                        if (property == null) throw new InvalidOperationException("Starter Assets field changed: " + field);
                        if (field == "m_TeleportInteractor" && property.objectReferenceValue is XRRayInteractor teleportRay)
                            teleportRay.gameObject.SetActive(false);
                        property.objectReferenceValue = null;
                    }
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }
            }
            AddInteractionRay(rig.left, rayPrefab, "LeftHand");
            AddInteractionRay(rig.right, rayPrefab, "RightHand");
            return rig;
        }

        private static void AddInteractionRay(Transform controller, GameObject prefab, string hand)
        {
            // Keep the sample's near grabbing for oars; use a genuine XRRayInteractor for UI and
            // StormEvents (which intentionally accepts ray selections only).
            foreach (var nearFar in controller.GetComponentsInChildren<NearFarInteractor>(true))
            {
                nearFar.enableFarCasting = false;
                nearFar.enableUIInteraction = false;
            }
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.name = hand + " UI and Light Ray";
            instance.transform.SetParent(controller, false);
            var ray = instance.GetComponent<XRRayInteractor>();
            ray.lineType = XRRayInteractor.LineType.StraightLine;
            ray.handedness = hand == "LeftHand" ? InteractorHandedness.Left : InteractorHandedness.Right;
            ray.maxRaycastDistance = 100f;
            ray.enableUIInteraction = true;
            ray.selectInput = ButtonInput(hand, "triggerPressed", "Ray Select");
            ray.activateInput = ButtonInput(hand, "triggerPressed", "Ray Activate");
            ray.uiPressInput = ButtonInput(hand, "triggerPressed", "UI Press");
        }

        private static XRInputButtonReader ButtonInput(string hand, string control, string name) => new XRInputButtonReader
        {
            inputSourceMode = XRInputButtonReader.InputSourceMode.InputAction,
            inputActionPerformed = new InputAction(name, InputActionType.Button, "<XRController>{" + hand + "}/" + control),
            inputActionValue = new InputAction(name + " Value", InputActionType.Value, "<XRController>{" + hand + "}/trigger")
        };

        private static void CreateEnvironment(int index, Palette palette, out WeatherController weather)
        {
            bool storm = index == 1 || index == 2;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = storm ? new Color(0.14f, 0.19f, 0.28f) : new Color(0.55f, 0.57f, 0.65f);
            RenderSettings.skybox = palette.skyboxes[index];
            RenderSettings.fog = storm || index == 3;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = storm ? 0.0075f : 0.0035f;
            RenderSettings.fogColor = storm ? new Color(0.10f, 0.15f, 0.24f) : new Color(0.86f, 0.62f, 0.55f);
            var sun = new GameObject("Directional Light").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = storm ? 0.25f : 1f;
            sun.color = index == 3 ? new Color(1f, 0.7f, 0.42f) : new Color(0.8f, 0.88f, 1f);
            sun.transform.rotation = Quaternion.Euler(index == 3 ? 10f : 35f, -35f, 0f);
            sun.shadows = LightShadows.Soft;
            RenderSettings.sun = sun;
            Renderer fallbackSky = null;
            if (RenderSettings.skybox == null)
            {
                // No 360 image exported yet: keep the generated gradient sphere.
                var sky = Primitive("360 Sky - Gradient Fallback", PrimitiveType.Sphere, null,
                    Vector3.zero, new Vector3(-1000f, 1000f, 1000f), palette.skies[index], false);
                sky.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                sky.GetComponent<Renderer>().receiveShadows = false;
                fallbackSky = sky.GetComponent<Renderer>();
            }
            var water = Model(WaterModels[index], null, Vector3.zero, Vector3.zero, 1f, palette);
            water.name = "Water (" + WaterModels[index] + ")";
            foreach (var renderer in water.GetComponentsInChildren<Renderer>()) renderer.shadowCastingMode = ShadowCastingMode.Off;
            var volume = new GameObject("Global URP Volume").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = palette.environment;
            volume.weight = 1f;

            ParticleSystem rain = null;
            if (storm)
            {
                var rainObject = new GameObject("Rain Particles");
                rainObject.transform.position = new Vector3(0f, 10f, 25f);
                rainObject.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                rain = rainObject.AddComponent<ParticleSystem>();
                rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = rain.main;
                main.loop = true;
                main.playOnAwake = true;
                main.startLifetime = 1.2f;
                main.startSpeed = 12f;
                main.startSize = 0.035f;
                main.startColor = new Color(0.5f, 0.7f, 0.9f, 0.6f);
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.maxParticles = 900;
                var shape = rain.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(24f, 85f, 1f);
                var emission = rain.emission;
                emission.rateOverTime = 500f;
                var renderer = rain.GetComponent<ParticleSystemRenderer>();
                renderer.sharedMaterial = palette.rain;
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                renderer.lengthScale = 3f;
                renderer.velocityScale = 0.05f;
            }
            weather = new GameObject("WeatherController").AddComponent<WeatherController>();
            var ambience = GameAudio.Source(weather.gameObject,
                GameAudio.Clip(storm ? "storm_ambience_loop" : "calm_shore_loop"), false,
                storm ? GameAudio.StormVolume : GameAudio.CalmVolume, true);
            weather.Configure(rain, ambience, sun);
            weather.stormOnStart = storm;
            weather.calmAmbience = GameAudio.Clip("calm_shore_loop");
            weather.stormAmbience = GameAudio.Clip("storm_ambience_loop");
            if (storm) CreateAmbientLightning(weather, palette, fallbackSky, 2100 + index);
        }

        private static float ShoreHeight(GameObject shore, Vector3 position)
        {
            float height = float.NegativeInfinity;
            foreach (var filter in shore.GetComponentsInChildren<MeshFilter>())
            {
                // A temporary collider samples the imported, non-readable mesh; none is saved in the scene.
                var collider = filter.gameObject.AddComponent<MeshCollider>();
                try
                {
                    collider.sharedMesh = filter.sharedMesh;
                    Physics.SyncTransforms();
                    if (collider.Raycast(new Ray(new Vector3(position.x, 120f, position.z), Vector3.down), out var hit, 240f))
                        height = Mathf.Max(height, hit.point.y);
                }
                finally { Object.DestroyImmediate(collider); }
            }
            if (float.IsNegativeInfinity(height)) throw new InvalidOperationException("No sand beneath " + position);
            return height;
        }

        private static void CreateBoat(Rig rig, Subtitle subtitles, WeatherController weather, Palette palette)
        {
            var boat = new GameObject("Boat Root").transform;
            Model("Boat_Storm", boat, Vector3.zero, Vector3.zero, 1f, palette);
            CreateReefedRig(boat, palette);
            // Stern floorboards: match the concept camera, with both rowers comfortably ahead.
            const float playerZ = -4.15f;
            rig.origin.transform.SetParent(boat, false);
            rig.origin.transform.localPosition = new Vector3(0f, 0.065f, playerZ);
            boat.gameObject.AddComponent<BoatRocker>().boat = boat;
            var progress = boat.gameObject.AddComponent<BoatProgress>();
            CreateStormDecoration(boat, weather, palette);
            // Pivot on the mast at head height; angle 0 is the boom's crossing over the player.
            var boomRoot = Child("SwingingBoom Pivot", boat, new Vector3(0f, 1.72f, 1.77f));
            // Retain the trigger's reach to the stern standing position.
            boomRoot.transform.localScale = new Vector3(1f, 1f, 1.5f);
            var boom = boomRoot.AddComponent<SwingingBoom>();
            boom.boatProgress = progress;
            boom.pose = rig.pose;
            boom.pivot = boomRoot.transform;
            boom.creak = GameAudio.Source(boomRoot, GameAudio.Clip("boom_creak"), true, GameAudio.WarningVolume);
            boom.GetComponent<BoxCollider>().center = new Vector3(0f, 0.1f, -2.1f);
            boom.GetComponent<BoxCollider>().size = new Vector3(0.35f, 0.4f, 4.2f);
            boom.GetComponent<BoxCollider>().isTrigger = true;
            boom.GetComponent<Rigidbody>().isKinematic = true;
            boom.GetComponent<Rigidbody>().useGravity = false;
            // The imported Boom combines the shaft, hanging sail and yard in ONE mesh.
            // Replace its visual with a lit wooden spar; keep the collider and swing timing.
            CreateBoomArt(boomRoot.transform, palette);
            // Save the same off-centre resting pose used at runtime, without baking it into
            // the swing's centre when Start configures the deserialized component again.
            boom.useAuthoredRest = true;
            // Cant the swing plane around the boat's longitudinal axis, never the camera.
            // At yaw zero the shaft still crosses the stern at the original head height;
            // at either waiting endpoint it slopes clearly away from the horizon.
            boom.authoredRestEuler = new Vector3(0f, 0f, 14f);
            boomRoot.transform.localRotation = Quaternion.Euler(boom.authoredRestEuler) * Quaternion.Euler(0f, -boom.swingAngle, 0f);
            for (int i = 0; i < 2; i++)
            {
                // Bodies face +Z (the bow) in the FBX. Arms/oars stay in the boat frame,
                // so turning the bodies requires no stroke sign inversion.
                // Andrew is worried; James (S1_31/32, "It's a ghost!") is already afraid.
                var disciple = Model(i == 0 ? "Disciple_L_Worried" : "Disciple_R_Afraid", boat, Vector3.zero, Vector3.zero, 1f, palette);
                disciple.name = "Disciple Rower " + (i + 1);
                var rower = disciple.AddComponent<DiscipleRower>();
                rower.leftArm = Find(disciple.transform, "Arms");
                rower.amplitude = 14f;
                rower.phaseOffset = i * Mathf.PI;
                CreateOar(i == 0 ? -1f : 1f, boat, progress, rig, palette, playerZ);
            }
            var lightRoot = CreateJesus(new Vector3(0f, 0f, LightRevealModel.StartDistance), palette, false);
            ConfigureBoatReveal(lightRoot, palette);
            var interactable = lightRoot.AddComponent<XRSimpleInteractable>();
            var lightCollider = lightRoot.AddComponent<SphereCollider>();
            lightCollider.radius = 3.5f;
            interactable.colliders.Add(lightCollider);
            var storm = new GameObject("StormEvents").AddComponent<StormEvents>();
            storm.Init(progress, boat, subtitles, null, interactable, weather);
            var ambientLightning = Object.FindAnyObjectByType<StormLightning>();
            if (ambientLightning != null) ambientLightning.storm = storm;
            var story = storm.gameObject.AddComponent<BoatStoryController>();
            story.progress = progress;
            story.boom = boom;
            story.storm = storm;
            story.head = rig.head;
            CreateBoatMissions(boat, rig, progress, storm, palette);
        }

        private static void CreateStormDecoration(Transform boat, WeatherController weather, Palette palette)
        {
            // Water-contact pivot, not a gunwale-height solid wedge. The inboard skirt
            // touches the hull; the -X/-Z authored fan turns outward to +X/+Z.
            var splash = Model("BowSplash", boat, new Vector3(1.9f, 0.04f, 3.9f), new Vector3(0f, 180f, 0f), 1.75f, palette, true);
            if (splash != null)
            {
                foreach (var renderer in splash.GetComponentsInChildren<Renderer>())
                {
                    renderer.sharedMaterial = palette.spray;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                }
                splash.AddComponent<SplashBurst>();
            }
        }

        private static void CreateAmbientLightning(WeatherController weather, Palette palette, Renderer fallbackSky, int seed)
        {
            var bolt = Model("Lightning", null, new Vector3(32f, 18f, 100f), Vector3.zero, 1f, palette, true);
            if (bolt == null) return;
            // The FBX is a single-sided sheet with normals pointing away from the player (+Z).
            // Its old opaque material culled it even during ShowFlash. Use a two-sided, unfogged glow.
            foreach (var renderer in bolt.GetComponentsInChildren<Renderer>())
            {
                renderer.sharedMaterial = palette.lightning;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
            bolt.transform.position += new Vector3(43f, 32f, 100f) - RenderBounds(bolt).center;
            var controller = new GameObject("Decorative Storm Lightning").AddComponent<StormLightning>();
            bolt.transform.SetParent(controller.transform, true);
            controller.bolt = bolt;
            // The low-poly shader reads only the main light, so flash that light rather than an unused extra one.
            controller.directionalLight = weather.directionalLight;
            controller.weather = weather;
            controller.fallbackSky = fallbackSky;
            controller.seed = seed;
            controller.ClearFlash();
        }

        private static void CreateOar(float side, Transform boat, BoatProgress progress, Rig rig, Palette palette, float z)
        {
            var root = Child(side < 0f ? "Left Oar" : "Right Oar", boat, new Vector3(side * 0.8f, 1.2f, z));
            root.transform.localRotation = Quaternion.Euler(0f, side * 35f, 0f);
            var oar = root.AddComponent<Oar>();
            oar.Configure(progress, boat, rig.origin.CameraFloorOffsetObject.transform);
            root.GetComponent<BoxCollider>().size = new Vector3(0.18f, 0.15f, 2.1f);
            Primitive("Oar Shaft", PrimitiveType.Cube, root.transform, Vector3.zero, new Vector3(0.08f, 0.08f, 1.8f), palette.wood, false);
            Primitive("Oar Blade", PrimitiveType.Cube, root.transform, new Vector3(0f, 0f, 1f), new Vector3(0.32f, 0.09f, 0.55f), palette.wood, false);
            var grab = root.GetComponent<XRGrabInteractable>();
            grab.attachTransform = Child("Grip", root.transform, new Vector3(0f, 0f, -0.5f)).transform;
            grab.throwOnDetach = false;
        }

        private static void CreateWalking(Rig rig, Palette palette)
        {
            // The warning voices stay aboard behind Peter, facing along his walking path.
            var witnessBoat = Model("Boat_Storm", null, new Vector3(0f, -0.035f, -9f), Vector3.zero, 1f, palette);
            Model("Disciple_L_Worried", witnessBoat.transform, Vector3.zero, Vector3.zero, 1f, palette);
            Model("Disciple_R_Afraid", witnessBoat.transform, Vector3.zero, Vector3.zero, 1f, palette);
            float distance = WalkOnWaterDirector.DefaultLightDistance;
            float beaconScale = distance / 60f;
            var target = CreateJesus(new Vector3(0f, 0f, distance), palette, false, distance).transform;
            rig.origin.Camera.farClipPlane = 1400f;
            RenderSettings.fogDensity = 0.0045f;
            rig.arm.walkScale = 0.8f; // About two minutes including winding and required encounter windows.
            // Open the bright, wide end toward the player, tapering toward Jesus. The former
            // player-facing tip disappeared between wave crests at 110 m; extend that end too.
            // Keep it flat and slightly above the water; waves naturally break up the reflection.
            var streak = Primitive("Cream Water Reflection", PrimitiveType.Quad, target,
                new Vector3(0f, -1.64f, -19f * beaconScale),
                new Vector3(3f * beaconScale, 38f * beaconScale, 1f), palette.reflection, false);
            streak.transform.localRotation = Quaternion.Euler(90f, 0f, 180f);
            var reflection = streak.GetComponent<Renderer>();
            reflection.shadowCastingMode = ShadowCastingMode.Off;
            reflection.receiveShadows = false;
            var fade = target.GetComponent<BeaconFade>();
            fade.glowRenderers = fade.glowRenderers.Concat(new[] { reflection }).ToArray();
            rig.gauge.lightTarget = target;
            rig.sink.lightTarget = target;
            CreateWalkingDecoration(palette);
            var sinking = new GameObject("Sinking URP Volume").AddComponent<Volume>();
            sinking.isGlobal = true;
            sinking.priority = 10f;
            sinking.weight = 0f;
            sinking.sharedProfile = palette.sinking;
            rig.sink.sinkingVolume = sinking;
            var directorObject = new GameObject("WalkOnWaterDirector and ObstacleSpawner");
            var spawner = directorObject.AddComponent<ObstacleSpawner>();
            spawner.player = rig.Context(target);
            spawner.sections = new List<StageSection>(palette.stages);
            spawner.playOnStart = false; // The director owns start/timing and uses these saved stage assets.
            spawner.driveRunTimer = false;
            var director = directorObject.AddComponent<WalkOnWaterDirector>();
            director.player = spawner.player;
            director.spawner = spawner;
            director.lightTarget = target;
            director.lightDistance = distance;
            var story = directorObject.AddComponent<WalkingStoryController>();
            story.director = director;
            director.story = story;
            var effect = new GameObject("Hand of Light - OnRescued Effect").AddComponent<RescueHandEffect>();
            effect.head = rig.head;
            effect.handVisual = CreateHand(effect.transform, palette.glow);
            effect.handVisual.SetActive(false);
            UnityEventTools.AddPersistentListener(rig.sink.OnRescued, effect.Show);
        }

        private static void CreateWalkingDecoration(Palette palette)
        {
            var root = new GameObject("Walking Scene Decoration").transform;
            // The wave spans ~17 m across its source X axis: yaw it along Z so the whole curl stays outside the lane.
            Decor("WaveWall", new Vector3(-9f, 0f, 18f), new Vector3(0f, -90f, 0f), false);
            Decor("Barrel", new Vector3(6f, 0.12f, 12f), new Vector3(0f, 20f, 0f), true);
            Decor("Plank", new Vector3(-4f, 0.04f, 8f), new Vector3(0f, -25f, 0f), true);

            void Decor(string model, Vector3 position, Vector3 euler, bool bob)
            {
                var instance = Model(model, root, position, euler, 1f, palette, true);
                if (instance == null) return;
                instance.name = "Decor " + model;
                if (bob)
                {
                    var motion = instance.AddComponent<DecorativeMotion>();
                    motion.period = model == "Barrel" ? 2.7f : 3f;
                    motion.height = model == "Barrel" ? 0.07f : 0.025f;
                    motion.rotation = new Vector3(2f, 0f, 3f);
                    motion.phase = model == "Barrel" ? 0f : 1.2f;
                }
            }
        }

        private static void CreateEnding(Rig rig, Subtitle subtitles, WeatherController weather, Palette palette)
        {
            var jesus = CreateJesus(new Vector3(rig.head.position.x, 0f, rig.head.position.z + 3f), palette, true);
            FrameReachingJesus(jesus, rig.head);
            var witnessBoat = Model("Boat_Calm", null, new Vector3(8.36f, -0.035f, 23.6f), new Vector3(0f, -63f, 0f), 0.71f, palette);
            Model("Disciple_L_Awe", witnessBoat.transform, Vector3.zero, Vector3.zero, 1f, palette);
            Model("Disciple_R_Awe", witnessBoat.transform, Vector3.zero, Vector3.zero, 1f, palette);
            var panel = new GameObject("ResultPanel").AddComponent<ResultPanel>();
            panel.Configure(null, rig.head);
            var ending = new GameObject("EndingSequence").AddComponent<EndingSequence>();
            ending.Configure(null, rig.head, subtitles, panel, weather);
        }

        private static GameObject CreateJesus(Vector3 position, Palette palette, bool reaching, float viewDistance = 60f)
        {
            // Root sits at eye height, so focus checks aim at the glowing sphere rather than the feet.
            var target = new GameObject("Jesus Light Target");
            target.transform.position = position + Vector3.up * 1.7f;
            // Model faces -Z, toward the approaching player; its feet sit on the water at the target's base.
            var figure = Model(reaching ? "Jesus_Reaching_Calm" : "Jesus_Standing_Calm", target.transform, Vector3.down * 1.7f,
                Vector3.zero, 1f, palette);
            figure.name = "Jesus (glowing low-poly figure)";
            foreach (var renderer in figure.GetComponentsInChildren<Renderer>()) renderer.sharedMaterial = palette.jesus;
            // Preserve the 7 degree halo at each scene's start distance; S1/S3 keep their framing.
            float beaconScale = reaching ? 1f : viewDistance / 60f;
            float haloSize = reaching ? 1.8f : 2f * (viewDistance + 0.35f) * Mathf.Tan(3.5f * Mathf.Deg2Rad);
            GlowQuad("Soft Cream Halo", target.transform, new Vector3(0f, reaching ? -0.1f : 0.1f, 0.35f),
                new Vector3(haloSize, haloSize, 1f), reaching ? palette.haloNear : palette.halo, false);
            if (!reaching)
            {
                // Reuse the distant beacon in S1. Its base stays at water level, with no gameplay changes.
                var column = GlowQuad("Cream Light Column", target.transform,
                    new Vector3(0f, 21f * beaconScale - 1.7f, 0.5f),
                    new Vector3(2.8f * beaconScale, 42f * beaconScale, 1f), palette.column, true);
                target.AddComponent<BeaconFade>().glowRenderers = new[] { column };
                GlowQuad("Bright Cream Core", target.transform, new Vector3(0f, -0.3f, 0.2f),
                    new Vector3(1.15f * beaconScale, 2.5f * beaconScale, 1f), palette.core, false);
            }
            var light = Child("Jesus Point Light", target.transform, Vector3.zero).AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.95f, 0.86f);
            light.intensity = 6f;
            light.range = 12f;
            return target;
        }

        private static Renderer GlowQuad(string name, Transform parent, Vector3 position, Vector3 scale, Material material, bool yAxisOnly)
        {
            var quad = Primitive(name, PrimitiveType.Quad, parent, position, scale, material, false);
            var renderer = quad.GetComponent<Renderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            quad.AddComponent<Billboard>().yAxisOnly = yAxisOnly;
            return renderer;
        }

        private static Bounds RenderBounds(GameObject model)
        {
            var renderers = model.GetComponentsInChildren<Renderer>(true);
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
            return bounds;
        }

        private static void FrameReachingJesus(GameObject target, Transform head)
        {
            var figure = Find(target.transform, "Jesus (glowing low-poly figure)");
            Bounds bounds = RenderBounds(figure.gameObject);
            var robe = new Bounds();
            var face = new Bounds();
            bool hasRobe = false, hasFace = false;
            foreach (var filter in figure.GetComponentsInChildren<MeshFilter>())
            {
                // Editor API supports non-readable imported meshes without changing their import settings.
                using var data = MeshUtility.AcquireReadOnlyMeshData(filter.sharedMesh);
                using var vertices = new NativeArray<Vector3>(data[0].vertexCount, Allocator.Temp);
                data[0].GetVertices(vertices);
                foreach (Vector3 vertex in vertices)
                {
                    Vector3 point = filter.transform.TransformPoint(vertex);
                    float height = (point.y - bounds.min.y) / bounds.size.y;
                    // The lower robe gives the torso axis without the reaching arm skewing the full bounds.
                    if (height >= 0.15f && height <= 0.35f) Include(ref robe, ref hasRobe, point);
                    if (height >= 0.86f) Include(ref face, ref hasFace, point);
                }
            }
            Vector3 torso = hasRobe ? robe.center : bounds.center;
            Vector3 facePoint = hasFace ? face.center : new Vector3(torso.x, bounds.max.y - 0.18f, torso.z);
            Vector3 shift = new Vector3(head.position.x - torso.x, head.position.y + 0.12f - facePoint.y, 0f);
            figure.position += shift;
            Child("Torso Framing Anchor", target.transform, target.transform.InverseTransformPoint(torso + shift));
            Child("Face Framing Anchor", target.transform, target.transform.InverseTransformPoint(facePoint + shift));
            Find(target.transform, "Soft Cream Halo").position = facePoint + shift + Vector3.forward * 0.35f;

            static void Include(ref Bounds result, ref bool initialized, Vector3 point)
            {
                if (initialized) result.Encapsulate(point);
                else { result = new Bounds(point, Vector3.zero); initialized = true; }
            }
        }

        private static GameObject CreateHand(Transform parent, Material material)
        {
            var root = Child("Reaching Hand of Light", parent, Vector3.zero);
            Primitive("Palm", PrimitiveType.Cube, root.transform, Vector3.zero, new Vector3(0.17f, 0.07f, 0.22f), material, false);
            for (int i = 0; i < 4; i++)
                Primitive("Finger " + (i + 1), PrimitiveType.Cube, root.transform, new Vector3(-0.06f + i * 0.04f, 0f, 0.18f),
                    new Vector3(0.025f, 0.05f, 0.18f), material, false);
            Primitive("Thumb", PrimitiveType.Cube, root.transform, new Vector3(0.12f, 0f, 0.04f),
                new Vector3(0.1f, 0.05f, 0.05f), material, false);
            return root;
        }

        /// <summary>Places a Blender-exported model (Art/Models/NAME.fbx) with the shared vertex-colour material.</summary>
        private static GameObject Model(string name, Transform parent, Vector3 position, Vector3 euler, float scale,
            Palette palette, bool optional = false)
        {
            // Also covers the distant S0 figure without changing the shore builder.
            if (name == "Jesus_Standing" || name == "Jesus_Reaching") name += "_Calm";
            string path = ArtFolder + "/Models/" + name + ".fbx";
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null && optional)
            {
                Debug.LogWarning("Optional scene model missing; skipping " + path);
                return null;
            }
            if (asset == null)
                throw new InvalidOperationException("Missing " + path + ": run lowpoly_reels/export_unity_assets.py first.");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            instance.name = name;
            instance.transform.SetParent(parent, false);
            instance.transform.localPosition = position;
            instance.transform.localRotation = Quaternion.Euler(euler);
            instance.transform.localScale = Vector3.one * scale;
            foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true)) renderer.sharedMaterial = palette.lowPoly;
            return instance;
        }

        private static Transform Find(Transform root, string name)
        {
            var found = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);
            if (found == null) throw new InvalidOperationException(root.name + " has no child named " + name);
            return found;
        }

        private static GameObject Child(string name, Transform parent, Vector3 localPosition)
        {
            var gameObject = new GameObject(name);
            gameObject.transform.SetParent(parent, false);
            gameObject.transform.localPosition = localPosition;
            return gameObject;
        }

        private static GameObject Primitive(string name, PrimitiveType type, Transform parent, Vector3 position,
            Vector3 scale, Material material, bool collider = true)
        {
            var gameObject = GameObject.CreatePrimitive(type);
            gameObject.name = name;
            gameObject.transform.SetParent(parent, false);
            gameObject.transform.localPosition = position;
            gameObject.transform.localScale = scale;
            gameObject.GetComponent<Renderer>().sharedMaterial = material;
            if (!collider) Object.DestroyImmediate(gameObject.GetComponent<Collider>());
            return gameObject;
        }

        private static Palette CreateAssets()
        {
            var palette = new Palette
            {
                water = Material("Water Dark Blue", "Universal Render Pipeline/Lit", new Color(0.015f, 0.08f, 0.15f)),
                wood = Material("Boat Wood", "Universal Render Pipeline/Lit", new Color(0.2f, 0.1f, 0.045f)),
                shore = Material("Shore Sand", "Universal Render Pipeline/Lit", new Color(0.4f, 0.34f, 0.24f)),
                cloth = Material("Disciple Robes", "Universal Render Pipeline/Lit", new Color(0.37f, 0.4f, 0.44f)),
                glow = Material("Jesus and Hand Emissive", "Universal Render Pipeline/Lit", new Color(1f, 0.8f, 0.5f)),
                rain = Material("Rain Unlit", "Universal Render Pipeline/Particles/Unlit", new Color(0.5f, 0.7f, 0.9f, 0.6f))
            };
            palette.water.SetFloat("_Smoothness", 0.85f);
            palette.glow.EnableKeyword("_EMISSION");
            palette.glow.SetColor("_EmissionColor", new Color(2.4f, 1.9f, 0.9f));
            palette.glow.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            palette.skies = new[]
            {
                Sky("S0 Day - Equirectangular Replacement", new Color(0.6f, 0.78f, 0.95f), new Color(0.03f, 0.23f, 0.55f)),
                Sky("S1 Storm - Equirectangular Replacement", new Color(0.13f, 0.19f, 0.27f), new Color(0.015f, 0.025f, 0.065f)),
                Sky("S2 Storm - Equirectangular Replacement", new Color(0.13f, 0.19f, 0.27f), new Color(0.015f, 0.025f, 0.065f)),
                Sky("S3 Dawn - Equirectangular Replacement", new Color(1f, 0.48f, 0.16f), new Color(0.18f, 0.24f, 0.5f))
            };
            palette.lowPoly = Material("LowPoly Vertex Color", "EyesOnTheLight/VertexColorLowPoly", Color.white);
            palette.lowPoly.SetColor("_GlowTint", new Color(1.6f, 1.25f, 0.85f));
            palette.lowPoly.SetFloat("_SelfLight", 0.25f);
            palette.spray = Material("Bow Spray Transparent", "EyesOnTheLight/VertexColorSpray", new Color(1f, 1f, 1f, 0.75f));
            palette.spray.SetFloat("_Surface", 1f);
            palette.spray.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            palette.spray.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            palette.spray.SetFloat("_Cull", (float)CullMode.Off);
            palette.spray.SetFloat("_ZWrite", 0f);
            palette.spray.renderQueue = (int)RenderQueue.Transparent;
            // RGB is already D9B27A-ish in the FBX. Tint multiplies *linear* albedo before lighting;
            // (1.45,1,.56) warmed both sand and green foliage a second time. Keep every channel neutral.
            // A sunlit horizontal D9B27A face is approximately CBAF85 sRGB with the S0 linear lights
            // (ambient .55/.57/.65, sun .8/.88/1 at 35 degrees, SelfLight .25), before post-processing.
            palette.shoreLowPoly = Material("S0 Warm Shore Vertex Color", "EyesOnTheLight/VertexColorLowPoly", Color.white);
            palette.shoreLowPoly.CopyPropertiesFromMaterial(palette.lowPoly);
            palette.shoreLowPoly.SetColor("_Tint", Color.white);
            palette.jesus = Material("Jesus Cream Vertex Color", "EyesOnTheLight/VertexColorLowPoly", Color.white);
            palette.jesus.CopyPropertiesFromMaterial(palette.lowPoly);
            palette.jesus.SetColor("_GlowTint", new Color(1.35f, 1.30f, 1.18f));
            palette.halo = Halo("Jesus Halo Far", 0.8f, intensity: 2.2f);
            palette.haloNear = Halo("Jesus Halo Near", 0.3f, softDisc: false);
            palette.column = Halo("Jesus Cream Light Column", 0.65f, true, 1.8f);
            palette.reflection = Halo("Jesus Cream Water Reflection", 0.30f, intensity: 1.2f, reflection: true);
            palette.core = Halo("Jesus Bright Cream Core", 0.95f, intensity: 3.5f);
            palette.lightning = Material("Storm Lightning Unfogged", "EyesOnTheLight/UnfoggedAdditive", new Color(3f, 3f, 3f, 1f));
            palette.lightning.SetFloat("_VertexColor", 1f);
            palette.lightning.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            palette.lightning.SetFloat("_DstBlend", (float)BlendMode.One);
            palette.lightning.SetFloat("_Cull", (float)CullMode.Off);
            palette.lightning.SetFloat("_ZWrite", 0f);
            palette.lightning.renderQueue = (int)RenderQueue.Transparent;
            palette.skyboxes = SkyImages.Select((image, i) => Skybox(
                new[] { "S0 Day", "S1 Storm", "S2 Storm", "S3 Dawn" }[i] + " Skybox", image)).ToArray();
            SaveObstacleArt(palette.lowPoly);
            palette.environment = Profile("Environment");
            var bloom = Override<Bloom>(palette.environment);
            bloom.intensity.Override(0.6f);
            bloom.threshold.Override(1f);
            bloom.clamp.Override(8f); // avoid magenta HDR artifacts on tiny distant emissive objects
            palette.sinking = Profile("Sinking Blue Tint and Vignette");
            var color = Override<ColorAdjustments>(palette.sinking);
            color.colorFilter.Override(new Color(0.22f, 0.5f, 0.95f));
            color.postExposure.Override(-0.6f);
            var vignette = Override<Vignette>(palette.sinking);
            vignette.intensity.Override(0.55f);
            vignette.smoothness.Override(0.75f);
            palette.stages = SaveDefaultStages();
            foreach (var material in new[] { palette.water, palette.wood, palette.shore, palette.cloth, palette.glow, palette.rain,
                         palette.lowPoly, palette.shoreLowPoly, palette.jesus, palette.halo, palette.haloNear, palette.column, palette.reflection,
                         palette.core, palette.lightning, palette.spray }
                .Concat(palette.skies)) EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssets();
            return palette;
        }

        private static Material Material(string name, string shaderName, Color color)
        {
            string path = GeneratedFolder + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = Shader.Find(shaderName);
            if (shader == null) throw new InvalidOperationException("Required shader is missing: " + shaderName);
            if (material == null)
            {
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            material.SetColor("_BaseColor", color);
            return material;
        }

        private static Material Sky(string name, Color horizon, Color zenith)
        {
            string path = GeneratedFolder + "/" + name + " Gradient.asset";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture == null)
            {
                texture = new Texture2D(512, 256, TextureFormat.RGBA32, false) { name = name + " Placeholder Gradient" };
                AssetDatabase.CreateAsset(texture, path);
            }
            var pixels = new Color[texture.width * texture.height];
            for (int y = 0; y < texture.height; y++)
            {
                float latitude = (float)y / (texture.height - 1);
                Color color = Color.Lerp(horizon, zenith, Mathf.Clamp01((latitude - 0.5f) * 2f));
                if (latitude < 0.5f) color = Color.Lerp(horizon * 0.3f, horizon, latitude * 2f);
                color.a = 1f;
                for (int x = 0; x < texture.width; x++) pixels[y * texture.width + x] = color;
            }
            texture.SetPixels(pixels);
            texture.wrapModeU = TextureWrapMode.Repeat;
            texture.wrapModeV = TextureWrapMode.Clamp;
            texture.Apply(false, false);
            EditorUtility.SetDirty(texture);
            var material = Material(name, "Universal Render Pipeline/Unlit", Color.white);
            material.SetInt("_Cull", (int)CullMode.Off);
            material.SetTexture("_BaseMap", texture); // Replace this slot with a real 360 equirectangular image.
            return material;
        }

        /// <summary>Panoramic skybox from the Blender 360 render (Art/Sky/IMAGE.png); null when it is not exported yet.</summary>
        private static Material Skybox(string name, string image)
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(ArtFolder + "/Sky/" + image + ".png");
            if (texture == null) return null;
            var material = Material(name, "Skybox/Panoramic", Color.white);
            material.SetTexture("_MainTex", texture);
            material.SetFloat("_Mapping", 1f);   // latitude-longitude layout
            material.SetFloat("_ImageType", 0f); // 360 degrees
            material.SetFloat("_Exposure", 1f);
            return material;
        }

        /// <summary>Two-sided additive glow without fog; rebuild the gradients so existing assets get fixes too.</summary>
        private static Material Halo(string name, float opacity, bool column = false, float intensity = 1f, bool softDisc = true, bool reflection = false)
        {
            string path = GeneratedFolder + (reflection ? "/Water Reflection Gradient.asset" : column ? "/Light Column Gradient.asset"
                : softDisc ? "/Halo Far Gradient.asset" : "/Halo Gradient.asset");
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture == null)
            {
                texture = new Texture2D(128, 128, TextureFormat.RGBA32, false) { name = "Halo Gradient", wrapMode = TextureWrapMode.Clamp };
                AssetDatabase.CreateAsset(texture, path);
            }
            var pixels = new Color[texture.width * texture.height];
            for (int y = 0; y < texture.height; y++)
                for (int x = 0; x < texture.width; x++)
                {
                    float u = (float)x / (texture.width - 1), v = (float)y / (texture.height - 1);
                    float d = new Vector2(u - 0.5f, v - 0.5f).magnitude * 2f;
                    float a = reflection ? ReflectionAlpha(u, v) : column ? ColumnAlpha(u, v)
                        : softDisc ? 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.18f, 1f, d))
                        : Mathf.Pow(Mathf.Clamp01(1f - d), 2.2f);
                    pixels[y * texture.width + x] = new Color(1f, 1f, 1f, a);
                }
            texture.SetPixels(pixels);
            texture.Apply(false, false);
            EditorUtility.SetDirty(texture);
            Color cream = new Color(1f, 241f / 255f, 214f / 255f).linear * intensity;
            cream.a = opacity;
            var material = Material(name, "EyesOnTheLight/UnfoggedAdditive", cream);
            material.SetTexture("_BaseMap", texture);
            material.SetFloat("_VertexColor", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.One);
            material.SetFloat("_Cull", (float)CullMode.Off);
            material.SetFloat("_ZWrite", 0f);
            material.shaderKeywords = Array.Empty<string>();
            material.renderQueue = (int)RenderQueue.Transparent;
            return material;
        }

        private static float ColumnAlpha(float u, float v)
        {
            // 1.9 m at the foot, widening to 2.8 m in the clouds. Peak just above the halo,
            // not halfway up the shaft; both ends vanish without a hard rectangle.
            float halfWidth = Mathf.Lerp(0.34f, 0.5f, v);
            float edge = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Abs(u - 0.5f) / halfWidth);
            float foot = Mathf.SmoothStep(0f, 1f, v / 0.035f);
            float rise = Mathf.Lerp(0.75f, 1f, Mathf.SmoothStep(0f, 1f, v / 0.14f));
            float top = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.18f, 1f, v));
            return edge * foot * rise * top;
        }

        private static float ReflectionAlpha(float u, float v)
        {
            float halfWidth = Mathf.Lerp(0.07f, 0.5f, v);
            float edge = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Abs(u - 0.5f) / halfWidth);
            float ends = Mathf.SmoothStep(0f, 1f, v / 0.12f)
                * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.94f, 1f, v)));
            // Static, soft bands leave the existing gold wake glints visible. No temporal flicker.
            float bands = Mathf.Lerp(0.25f, 1f, Mathf.Pow(0.5f + 0.5f * Mathf.Cos(v * Mathf.PI * 22f), 2f));
            return edge * ends * Mathf.Lerp(0.25f, 1f, v) * bands;
        }

        private static void SaveObstacleArt(Material material)
        {
            EnsureFolder("Assets/_Project/Resources");
            string path = "Assets/_Project/Resources/" + ObstacleArt.ResourcePath + ".asset";
            var art = AssetDatabase.LoadAssetAtPath<ObstacleArt>(path);
            if (art == null)
            {
                art = ScriptableObject.CreateInstance<ObstacleArt>();
                AssetDatabase.CreateAsset(art, path);
            }
            GameObject Load(string name) => AssetDatabase.LoadAssetAtPath<GameObject>(ArtFolder + "/Models/" + name + ".fbx");
            art.material = material;
            art.barrel = Load("Barrel");
            art.mastFragment = Load("MastFragment");
            art.plank = Load("Plank");
            art.waveWall = Load("WaveWall");
            art.lightning = Load("Lightning");
            EditorUtility.SetDirty(art);
        }

        private static VolumeProfile Profile(string name)
        {
            string path = GeneratedFolder + "/" + name + ".asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile != null) return profile;
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = name;
            AssetDatabase.CreateAsset(profile, path);
            return profile;
        }

        private static T Override<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (!profile.TryGet<T>(out var component))
            {
                component = profile.Add<T>(true);
                AssetDatabase.AddObjectToAsset(component, profile);
            }
            component.active = true;
            EditorUtility.SetDirty(component);
            EditorUtility.SetDirty(profile);
            return component;
        }

        private static List<StageSection> SaveDefaultStages()
        {
            EnsureFolder(GeneratedFolder + "/Stages");
            var result = new List<StageSection>();
            foreach (var source in DefaultStageFactory.Create())
            {
                string path = GeneratedFolder + "/Stages/" + source.sectionName + ".asset";
                var section = AssetDatabase.LoadAssetAtPath<StageSection>(path);
                if (section == null)
                {
                    section = ScriptableObject.CreateInstance<StageSection>();
                    section.name = source.name;
                    AssetDatabase.CreateAsset(section, path);
                }
                var pattern = section.pattern;
                if (pattern == null)
                {
                    pattern = ScriptableObject.CreateInstance<ObstaclePattern>();
                    AssetDatabase.AddObjectToAsset(pattern, section);
                }
                EditorUtility.CopySerialized(source.pattern, pattern);
                foreach (var entry in pattern.entries)
                    entry.parameters.telegraphSound = GameAudio.Clip(GameAudio.WarningId(entry.type));
                section.sectionName = source.sectionName;
                section.duration = source.duration;
                section.startProgress = source.startProgress;
                section.endProgress = source.endProgress;
                section.pattern = pattern;
                EditorUtility.SetDirty(pattern);
                EditorUtility.SetDirty(section);
                result.Add(section);
                Object.DestroyImmediate(source.pattern);
                Object.DestroyImmediate(source);
            }
            return result;
        }
    }
}
