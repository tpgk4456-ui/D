using System.IO;
using System.Linq;
using EyesOnTheLight.Boat;
using EyesOnTheLight.EditorTools;
using EyesOnTheLight.Ending;
using EyesOnTheLight.Flow;
using EyesOnTheLight.Obstacles;
using EyesOnTheLight.Shore;
using EyesOnTheLight.Story;
using NUnit.Framework;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;

namespace EyesOnTheLight.Tests
{
    public sealed class SceneBuilderTests
    {
        private SceneSetup[] previousScenes;

        [OneTimeSetUp]
        public void OpenSavedScenes()
        {
            previousScenes = EditorSceneManager.GetSceneManagerSetup();
            // Importing scripts here would invalidate the test runner through a domain reload.
            // Saved scenes are opened without saving; tests must preserve hand edits.
            XriSamples.RequireImported();
            EditorSceneManager.OpenScene(SceneBuilder.ScenePaths[0], OpenSceneMode.Single);
        }

        [OneTimeTearDown]
        public void RestoreOpenScenes()
        {
            if (previousScenes != null && previousScenes.Length > 0 && previousScenes.All(s => !string.IsNullOrEmpty(s.path)))
                EditorSceneManager.RestoreSceneManagerSetup(previousScenes);
            else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        [Test]
        public void FourSceneAssetsExistAndBuildSettingsHaveExactOrder()
        {
            foreach (string path in SceneBuilder.ScenePaths) Assert.That(File.Exists(path), Is.True, path);
            Assert.That(EditorBuildSettings.scenes.Select(s => s.path), Is.EqualTo(SceneBuilder.ScenePaths));
            Assert.That(EditorBuildSettings.scenes.All(s => s.enabled), Is.True);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void SavedScenesHaveNoMissingScriptsAndKeepPersistentEnvironmentAssets(int index)
        {
            Open(index);
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                foreach (var transform in root.GetComponentsInChildren<Transform>(true))
                    Assert.That(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject), Is.Zero,
                        transform.name);
            var origin = One<XROrigin>();
            Assert.That(All<Camera>().Count(c => c.CompareTag("MainCamera")), Is.EqualTo(1));
            Assert.That(One<Subtitle>().head, Is.SameAs(origin.Camera.transform));
            var weather = One<WeatherController>();
            Assert.That(weather.directionalLight, Is.Not.Null);
            Assert.That(weather.stormOnStart, Is.EqualTo(index == 1 || index == 2));
            if (weather.stormOnStart) Assert.That(weather.rain, Is.Not.Null);
            Assert.That(All<Volume>().Any(v => v.isGlobal && v.weight == 1f && v.sharedProfile != null), Is.True);
            // S0 uses the package sky, S1/S2 use private procedural typhoon skies, S3 keeps its dawn copy.
            var skybox = RenderSettings.skybox;
            var packageSky = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/Idyllic Fantasy Nature/Materials/Skybox/Skybox.mat");
            Assert.That(packageSky, Is.Not.Null);
            Assert.That(skybox, Is.Not.Null);
            string skyPath = index == 1 || index == 2
                ? "/Storm08c/" + (index == 1 ? "S1_Boat" : "S2_WalkOnWater") + " Typhoon Sky.mat"
                : "/Idyllic/S3 Idyllic Dawn Skybox.mat";
            Assert.That(skybox, Is.SameAs(index == 0 ? packageSky : AssetDatabase.LoadAssetAtPath<Material>(SceneBuilder.GeneratedFolder + skyPath)));
            Assert.That(AssetDatabase.Contains(skybox), Is.True);
            if (index == 1 || index == 2) Assert.That(skybox.shader.name, Is.EqualTo("EyesOnTheLight/TyphoonSky"));
            else
            {
                Assert.That(skybox.shader, Is.SameAs(packageSky.shader));
                Assert.That(skybox.GetTexture("_Tex"), Is.Not.Null);
                Assert.That(skybox.GetTexture("_Tex"), Is.SameAs(packageSky.GetTexture("_Tex")));
            }
            // S0 uses the smooth Idyllic lake; the other scenes retain their imported sampling surfaces.
            var water = All<MeshRenderer>().Where(r => r.GetComponentsInParent<Transform>(true).Any(t => t.name.StartsWith("Water ("))).ToArray();
            Assert.That(water, Is.Not.Empty);
            string waterShader = index == 0 ? AssetDatabase.LoadAssetAtPath<GameObject>(SceneBuilder.IdyllicWaterPrefabPath)
                .GetComponent<MeshRenderer>().sharedMaterial.shader.name : "EyesOnTheLight/VertexColorLowPoly";
            Assert.That(water.All(r => r.sharedMaterial != null && r.sharedMaterial.shader.name == waterShader
                && AssetDatabase.Contains(r.sharedMaterial)), Is.True);
            Assert.That(water.All(r => r.enabled == (index == 0 || index == 3)), Is.True);
            Assert.That(All<EditorOnlySimulator>(), Has.Length.EqualTo(1));
            Assert.That(All<SceneFlow>().Length, Is.EqualTo(index == 0 ? 1 : 0));
        }

        [Test]
        public void SavedWalkingSceneHasCompleteRigStageAndRescueReferences()
        {
            Open(2);
            var origin = One<XROrigin>();
            var gauge = One<WindUpGauge>();
            var fear = One<FearLookDetector>();
            var pose = One<BodyPoseDetector>();
            var headHitbox = One<HeadHitbox>();
            var arm = One<ArmSwingLocomotion>();
            var sink = One<SinkRescueController>();
            var director = One<WalkOnWaterDirector>();
            var spawner = One<ObstacleSpawner>();
            Assert.That(origin.Camera, Is.Not.Null);
            Assert.That(origin.CameraFloorOffsetObject, Is.Not.Null);
            Assert.That(origin.transform.position, Is.EqualTo(Vector3.zero));
            Assert.That(gauge.head, Is.SameAs(origin.Camera.transform));
            Assert.That(gauge.fearLookDetector, Is.SameAs(fear));
            Assert.That(fear.head, Is.SameAs(gauge.head));
            Assert.That(pose.head, Is.SameAs(gauge.head));
            Assert.That(headHitbox.head, Is.SameAs(gauge.head));
            Assert.That(arm.xrOrigin, Is.SameAs(origin));
            Assert.That(arm.head, Is.SameAs(gauge.head));
            Assert.That(arm.leftHand, Is.Not.Null);
            Assert.That(arm.rightHand, Is.Not.Null);
            Assert.That(arm.gauge, Is.SameAs(gauge));
            Assert.That(arm.sinkRescue, Is.SameAs(sink));
            Assert.That(arm.enabled && sink.enabled, Is.True);
            Assert.That(sink.xrOrigin, Is.SameAs(origin));
            Assert.That(sink.gauge, Is.SameAs(gauge));
            Assert.That(sink.cameraOffset, Is.SameAs(origin.CameraFloorOffsetObject.transform));
            Assert.That(gauge.lightTarget, Is.Not.Null);
            Assert.That(sink.lightTarget, Is.SameAs(gauge.lightTarget));
            Assert.That(Vector3.ProjectOnPlane(gauge.lightTarget.position - origin.transform.position, Vector3.up).magnitude,
                Is.InRange(100f, 120f));
            Assert.That(director.lightTarget, Is.SameAs(gauge.lightTarget));
            Assert.That(director.spawner, Is.SameAs(spawner));
            Assert.That(director.lightDistance, Is.InRange(100f, 120f));
            Assert.That(director.nearLightDistance, Is.EqualTo(12f));
            Assert.That(origin.Camera.farClipPlane, Is.GreaterThanOrEqualTo(1400f));
            Assert.That(RenderSettings.fog, Is.True);
            Assert.That(RenderSettings.fogMode, Is.EqualTo(FogMode.ExponentialSquared));
            Assert.That(arm.walkScale, Is.EqualTo(ArmSwingModel.DefaultWalkScale));
            foreach (var context in new[] { director.player, spawner.player })
            {
                Assert.That(context.head, Is.SameAs(gauge.head));
                Assert.That(context.originRoot, Is.SameAs(origin.Origin.transform));
                Assert.That(context.leftHand, Is.SameAs(arm.leftHand));
                Assert.That(context.rightHand, Is.SameAs(arm.rightHand));
                Assert.That(context.gauge, Is.SameAs(gauge));
                Assert.That(context.pose, Is.SameAs(pose));
                Assert.That(context.sinkController, Is.SameAs(sink));
                Assert.That(context.lightTarget, Is.SameAs(gauge.lightTarget));
            }
            Assert.That(spawner.playOnStart, Is.False);
            Assert.That(spawner.sections, Has.Count.EqualTo(5));
            Assert.That(spawner.sections.Select(section => section.startProgress),
                Is.EqualTo(new[] { 0f, 0.08f, 0.20f, 0.75f, 0.92f }));
            Assert.That(spawner.sections.Select(section => section.endProgress),
                Is.EqualTo(new[] { 0.08f, 0.20f, 0.75f, 0.92f, 1f }));
            Assert.That(spawner.sections.SelectMany(section => section.pattern.entries)
                .Where(entry => entry.required).Select(entry => entry.type),
                Is.EqualTo(new[] { ObstacleType.FloatingDebris, ObstacleType.FloatingDebris,
                    ObstacleType.FloatingDebris, ObstacleType.SideWave, ObstacleType.Lightning,
                    ObstacleType.SideWave, ObstacleType.Lightning, ObstacleType.WaveWall }));
            foreach (var section in spawner.sections)
            {
                Assert.That(AssetDatabase.Contains(section), Is.True);
                Assert.That(section.pattern, Is.Not.Null);
                Assert.That(AssetDatabase.Contains(section.pattern), Is.True);
            }
            Assert.That(sink.sinkingVolume, Is.Not.Null);
            Assert.That(sink.sinkingVolume.weight, Is.Zero);
            Assert.That(sink.sinkingVolume.sharedProfile.TryGet<ColorAdjustments>(out _), Is.True);
            Assert.That(sink.sinkingVolume.sharedProfile.TryGet<Vignette>(out _), Is.True);
            var effect = One<RescueHandEffect>();
            Assert.That(effect.head, Is.SameAs(gauge.head));
            Assert.That(effect.handVisual, Is.Not.Null);
            Assert.That(effect.handVisual.activeSelf, Is.False);
            Assert.That(sink.OnRescued.GetPersistentEventCount(), Is.EqualTo(1));
            Assert.That(sink.OnRescued.GetPersistentTarget(0), Is.SameAs(effect));
            Assert.That(sink.OnRescued.GetPersistentMethodName(0), Is.EqualTo(nameof(RescueHandEffect.Show)));
        }

        [Test]
        public void WalkingHazardsKeepSixtyPercentContrastAtTheirFarthestWarningDistance()
        {
            Open(2);
            var spawner = One<ObstacleSpawner>();
            var arm = One<ArmSwingLocomotion>();
            var speed = typeof(ArmSwingLocomotion).GetProperty(nameof(ArmSwingLocomotion.CurrentSpeed));
            float previous = arm.CurrentSpeed;
            Assert.That(RenderSettings.fogMode, Is.EqualTo(FogMode.ExponentialSquared));
            try
            {
                foreach (float metresPerSecond in new[] { 0f, ArmSwingModel.DesktopSpeed })
                {
                    speed.SetValue(arm, metresPerSecond);
                    foreach (var entry in spawner.sections.SelectMany(s => s.pattern.entries))
                    {
                        var obstacle = ObstacleFactory.Create(entry.type, spawner.player, entry.side, entry.parameters);
                        try
                        {
                            Vector3 eye = spawner.player.head.position;
                            float farthest = Vector3.Distance(eye, obstacle.transform.position);
                            foreach (var renderer in obstacle.GetComponentsInChildren<Renderer>(true))
                            {
                                // Bound the entire warning mesh, including its far edge, conservatively.
                                Bounds bounds = renderer.bounds;
                                farthest = Mathf.Max(farthest, Vector3.Distance(eye, bounds.center) + bounds.extents.magnitude);
                            }
                            // URP EXP2 transmittance is exp(-(density * distance)^2).
                            // Radial distance is conservative relative to the shader's view depth.
                            float opticalDepth = RenderSettings.fogDensity * farthest;
                            float contrast = Mathf.Exp(-opticalDepth * opticalDepth);
                            TestContext.WriteLine(entry.type + " at " + farthest + " m keeps " + contrast + " contrast");
                            Assert.That(contrast, Is.GreaterThanOrEqualTo(0.6f), entry.type + " warning visibility");
                        }
                        finally { Object.DestroyImmediate(obstacle.gameObject); }
                    }
                }
            }
            finally { speed.SetValue(arm, previous); }
        }

        [TestCase(1)]
        [TestCase(2)]
        public void BoatAndWalkingDisableStarterLocomotionAndRetainUIRays(int sceneIndex)
        {
            Open(sceneIndex);
            var origin = One<XROrigin>();
            Assert.That(origin.GetComponentsInChildren<LocomotionProvider>(true), Is.Not.Empty);
            Assert.That(origin.GetComponentsInChildren<LocomotionProvider>(true).All(p => !p.enabled), Is.True);
            var rays = origin.GetComponentsInChildren<XRRayInteractor>(true)
                .Where(r => r.gameObject.activeInHierarchy && r.enabled && r.enableUIInteraction).ToArray();
            Assert.That(rays.Length, Is.GreaterThanOrEqualTo(2));
            foreach (var ray in rays)
            {
                Assert.That(ray.selectInput.inputActionPerformed, Is.Not.Null);
                Assert.That(ray.uiPressInput.inputActionPerformed, Is.Not.Null);
            }
            Assert.That(One<EditorOnlySimulator>().CompareTag("EditorOnly"), Is.True);
            if (sceneIndex == 2)
            {
                var director = One<WalkOnWaterDirector>();
                Assert.That(director.story, Is.SameAs(One<WalkingStoryController>()));
                Assert.That(director.story.director, Is.SameAs(director));
                Assert.That(director.spawner.playOnStart, Is.False, "Dialogue owns the run start");
                return;
            }
            var boatStory = One<BoatStoryController>();
            Assert.That(boatStory.head, Is.SameAs(origin.Camera.transform));
            Assert.That(boatStory.progress, Is.SameAs(One<BoatProgress>()));
            Assert.That(boatStory.storm, Is.SameAs(One<StormEvents>()));
            Assert.That(origin.transform.parent.GetComponent<BoatRocker>(), Is.Not.Null);
            Assert.That(All<DiscipleRower>().Length, Is.EqualTo(2));
            Assert.That(All<Oar>().Length, Is.EqualTo(2));
            foreach (var oar in All<Oar>())
            {
                Assert.That(oar.rowing, Is.SameAs(One<SwingRowing>()));
                Assert.That(oar.GetComponent<XRGrabInteractable>(), Is.Null);
                Assert.That(oar.GetComponent<Rigidbody>(), Is.Null);
                Assert.That(oar.GetComponentsInChildren<Collider>(), Is.Empty);
            }
            var rowing = One<SwingRowing>();
            Assert.That(rowing.progress, Is.SameAs(boatStory.progress));
            Assert.That(boatStory.progress.rowing, Is.SameAs(rowing));
            Assert.That(rowing.trackingSpace, Is.SameAs(origin.CameraFloorOffsetObject.transform));
            Assert.That(rowing.leftHand, Is.Not.Null);
            Assert.That(rowing.rightHand, Is.Not.Null);
            Assert.That(All<DiscipleRower>().All(r => r.rowing == rowing), Is.True);
            Assert.That(new SerializedObject(One<StormEvents>()).FindProperty("lightInteractable").objectReferenceValue, Is.Not.Null);
        }

        [Test]
        public void ShoreHasTwoGroundedStandingDisciplesFacingBoatAwayFromPlayerInStartView()
        {
            RequireModels("Disciple_Standing_B", "Disciple_Standing_D");
            Open(0);
            var disciples = All<Transform>().Where(t => t.name == "Disciple_Standing_B" || t.name == "Disciple_Standing_D").ToArray();
            Assert.That(disciples, Has.Length.EqualTo(2));
            var boat = All<Transform>().Single(t => t.name == "Boat_Calm");
            var camera = One<XROrigin>().Camera;
            Assert.That(Vector3.Distance(disciples[0].position, disciples[1].position), Is.EqualTo(1.5f).Within(0.15f));
            foreach (var disciple in disciples)
            {
                Assert.That(Vector3.Distance(disciple.position, boat.position), Is.LessThan(7f));
                Assert.That(disciple.GetComponentsInChildren<Renderer>().Min(r => r.bounds.min.y), Is.InRange(0f, 0.7f));
                Vector3 screen = camera.WorldToViewportPoint(disciple.position + Vector3.up);
                Assert.That(screen.z, Is.GreaterThan(0f));
                Assert.That(screen.x, Is.InRange(0f, 1f));
                Assert.That(screen.y, Is.InRange(0f, 1f));
                Vector3 towardPlayer = camera.transform.position - disciple.position;
                towardPlayer.y = 0f;
                Vector3 face = Vector3.ProjectOnPlane(-disciple.forward, Vector3.up).normalized;
                Assert.That(Vector3.Dot(face, towardPlayer.normalized), Is.LessThan(0f), disciple.name);
                Vector3 towardBow = Vector3.ProjectOnPlane(One<ShoreSceneController>().bow.position - disciple.position, Vector3.up);
                Assert.That(Vector3.Dot(face, towardBow.normalized), Is.GreaterThan(0.99f), disciple.name);
                Assert.That(disciple.GetComponent<ShoreDisciple>(), Is.Not.Null);
            }
            var shore = All<Transform>().Single(t => t.name == "Lakeshore");
            var shared = AssetDatabase.LoadAssetAtPath<Material>(SceneBuilder.GeneratedFolder + "/LowPoly Vertex Color.mat");
            Assert.That(shore.GetComponentInChildren<Renderer>().sharedMaterial, Is.Not.SameAs(shared));
            foreach (var renderer in shore.GetComponentsInChildren<Renderer>())
                Assert.That(renderer.sharedMaterial.GetColor("_Tint"), Is.EqualTo(Color.white), "Preserve beige sand and green foliage");
            Assert.That(shared.GetColor("_Tint"), Is.EqualTo(Color.white));
        }

        [Test]
        public void ShoreContainsDeparturePropsTypedSocketsAndLookPoints()
        {
            Open(0);
            var shore = One<ShoreSceneController>();
            var items = All<ShoreItem>();
            Assert.That(items.Count(i => i.kind == ShoreItemKind.Oar), Is.EqualTo(2));
            Assert.That(items.Where(i => i.kind == ShoreItemKind.Oar).Select(i => i.oarId), Is.EquivalentTo(new[] { 0, 1 }));
            Assert.That(items.Count(i => i.kind == ShoreItemKind.Basket), Is.EqualTo(12));
            Assert.That(items.Count(i => i.kind == ShoreItemKind.Net), Is.EqualTo(1));
            Assert.That(shore.hiddenOar.gameObject.activeSelf, Is.False, "Covered oar must be invisible and ungrabbable");
            Assert.That(items.All(i => i.GetComponent<Rigidbody>() != null && i.colliders.Count > 0), Is.True);
            Assert.That(All<ShoreSocket>().Count(s => s.accepts == ShoreItemKind.Oar), Is.EqualTo(2));
            Assert.That(All<ShoreSocket>().Count(s => s.accepts == ShoreItemKind.Basket), Is.EqualTo(1));
            foreach (var socket in shore.sockets)
            {
                Assert.That(socket.GetComponent<Collider>().isTrigger, Is.True);
                Assert.That(socket.attachTransform, Is.Not.Null);
                Assert.That(socket.glow.activeSelf, Is.True);
                Assert.That(socket.transform.IsChildOf(shore.boat), Is.True);
            }
            Assert.That(One<ShoreKnot>().stake, Is.SameAs(shore.stake));
            Assert.That(shore.stake.Find("Stake"), Is.Not.Null);
            Assert.That(shore.stake.Find("Coil"), Is.Not.Null);
            Assert.That(shore.bowLine.positionCount, Is.EqualTo(ShoreMooringRope.SegmentCount));
            Assert.That(One<ShoreBoat>().colliders, Is.Not.Empty);
            Assert.That(All<ShoreDisciple>(), Has.Length.EqualTo(2));
            Assert.That(All<ShoreLookPoint>().Select(p => p.barkId), Is.EquivalentTo(new[] { "S0_30", "S0_31", "S0_32" }));
            var crowd = All<ShorePathMotion>().Single(p => p.name == "Crowd");
            Assert.That(Vector3.Distance(crowd.transform.position, shore.origin.position), Is.InRange(40f, 60f));
            Assert.That(crowd.loop && crowd.path.Length > 1, Is.True);
            var light = All<ShorePathMotion>().Single(p => p.name == "Distant Mountain Prayer Light");
            Assert.That(Vector3.Distance(light.transform.position, shore.origin.position), Is.GreaterThanOrEqualTo(80f));
            Assert.That(light.path.Last().y, Is.GreaterThan(light.path.First().y));
        }

        [Test]
        public void ShoreTeleportAndDesktopBoundsUseOnlyDrySand()
        {
            Open(0);
            Physics.SyncTransforms();
            var shore = One<ShoreSceneController>();
            var area = One<TeleportationArea>();
            Assert.That(area.gameObject, Is.SameAs(shore.walkArea.gameObject));
            Assert.That(area.GetComponent<Renderer>(), Is.Null);
            Assert.That(area.colliders, Is.EquivalentTo(new[] { shore.walkArea.sand }));
            Assert.That(area.teleportationProvider, Is.SameAs(One<TeleportationProvider>()));
            Assert.That(area.interactionLayers.value, Is.EqualTo(unchecked((int)0x80000000)));
            Assert.That(shore.walkArea.TryGround(Vector3.zero, out _), Is.True);
            foreach (var point in new[] { new Vector3(20, 0, 0), new Vector3(0, 0, 60), shore.boat.position })
            {
                Assert.That(shore.walkArea.TryGround(point, out _), Is.False, "No teleport destination off the sand");
                var clamped = shore.walkArea.Clamp(point);
                Assert.That(shore.walkArea.TryGround(clamped, out _), Is.True);
            }
            foreach (var vertex in shore.walkArea.sand.sharedMesh.vertices)
            {
                Assert.That(vertex.x, Is.InRange(-13.501f, 1.201f));
                Assert.That(vertex.z, Is.InRange(-5.801f, 10.001f));
                Assert.That(vertex.y, Is.InRange(0.034f, 0.8f));
            }
            var boundaries = All<Transform>().Single(t => t.name == "Shore Boundary Colliders");
            Assert.That(boundaries.GetComponentsInChildren<BoxCollider>().Length, Is.GreaterThan(10));
            Assert.That(boundaries.GetComponentsInChildren<Renderer>(), Is.Empty);
            var origin = One<XROrigin>();
            Assert.That(origin.GetComponentsInChildren<ContinuousMoveProvider>(true).All(p => !p.enabled), Is.True);
            var enabled = origin.GetComponentsInChildren<LocomotionProvider>(true).Where(p => p.enabled).ToArray();
            Assert.That(enabled.Any(p => p is TeleportationProvider), Is.True);
            Assert.That(enabled.Any(p => p is SnapTurnProvider), Is.True);
            Assert.That(enabled.All(p => p is TeleportationProvider || p is SnapTurnProvider), Is.True);
            Assert.That(One<SnapTurnProvider>().turnAmount, Is.EqualTo(45f));
            Assert.That(One<SnapTurnProvider>().enableTurnAround, Is.False);
        }

        [Test]
        public void TitleStartsShoreDialogueWithoutAcquiringSceneTransition()
        {
            Open(0);
            var title = One<TitleMenu>();
            var shore = One<ShoreSceneController>();
            Assert.That(title.shore, Is.SameAs(shore));
            title.Begin();
            Assert.That(shore.HasBegun, Is.True);
            Assert.That(title.MenuCanvas.gameObject.activeSelf, Is.False);
            Assert.That(shore.Story.Dialogue.IsOpen, Is.True);
            Assert.That(shore.Story.Dialogue.State.Current.Id, Is.EqualTo("S0_01"));
            title.Begin();
            Assert.That(shore.Story.Dialogue.State.Current.Id, Is.EqualTo("S0_01"), "Repeated start is ignored");
            Assert.That(One<SceneFlow>().IsTransitioning, Is.False);
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(SceneNames.S0_Lakeshore));
            for (int i = 0; i < 100 && shore.Story.Dialogue.IsOpen; i++) shore.Story.Dialogue.Advance();
            Assert.That(shore.Story.Dialogue.IsOpen, Is.False);
            Assert.That(shore.QuestsActive, Is.True);
            Assert.That(shore.Story.Quests.Model.Get("Q2").State, Is.EqualTo(QuestState.Locked));
            Assert.That(shore.Story.Quests.Model.Get("Q3").Optional, Is.True);
        }

        [Test]
        public void RowersFaceBowWithSmallHeadsComfortablyAheadOfPlayer()
        {
            RequireModels("Disciple_L_Worried", "Disciple_R_Afraid");
            Open(1);
            var camera = One<XROrigin>().Camera;
            float aspect = camera.aspect;
            try
            {
                camera.aspect = SceneSnapshot.Width / (float)SceneSnapshot.Height;
                foreach (var rower in All<DiscipleRower>())
                {
                    var head = rower.transform.Find("Body/Head");
                    var forward = rower.transform.Find("Body/HeadForward");
                    Assert.That(head, Is.Not.Null, rower.name);
                    Assert.That(forward, Is.Not.Null, rower.name);
                    Vector3 headForward = (forward.position - head.position).normalized;
                    Vector3 camToHead = head.position - camera.transform.position;
                    Assert.That(Vector3.Dot(headForward, camToHead.normalized), Is.GreaterThan(0.5f));
                    Assert.That(Vector3.Dot(headForward, rower.transform.parent.forward), Is.GreaterThan(0.99f));
                    Assert.That(camToHead.magnitude, Is.GreaterThanOrEqualTo(1.3f));
                    Vector3 screen = camera.WorldToViewportPoint(head.position);
                    Assert.That(screen.z, Is.GreaterThan(0f));
                    Assert.That(screen.x, rower.name.EndsWith("1") ? Is.InRange(0.25f, 0.49f) : Is.InRange(0.51f, 0.75f));
                    Assert.That(screen.y, Is.InRange(0.2f, 0.7f));
                    // A conservative 0.48 m hair/ears envelope must fit in 15% of the image height.
                    Vector3 top = camera.WorldToViewportPoint(head.position + Vector3.up * 0.24f);
                    Vector3 bottom = camera.WorldToViewportPoint(head.position - Vector3.up * 0.24f);
                    Assert.That(top.y - bottom.y, Is.LessThanOrEqualTo(0.15f));
                    Assert.That(rower.transform.Find("Body"), Is.Not.Null);
                    Assert.That(rower.leftArm, Is.SameAs(rower.transform.Find("Arms")));
                }
                Assert.That(All<Transform>().Any(t => t.name == "SwingingBoom Pivot"), Is.False);
            }
            finally { camera.aspect = aspect; }
        }

        private static string[] ExpressionModels => new[] { "Disciple_L", "Disciple_R", "Disciple_Standing_B", "Disciple_Standing_D" }
            .SelectMany(model => new[] { "Worried", "Afraid", "Awe" }.Select(expression => model + "_" + expression))
            .Concat(new[] { "Jesus_Standing_Calm", "Jesus_Reaching_Calm", "Peter_Standing_Afraid" }).ToArray();

        [TestCaseSource(nameof(ExpressionModels))]
        public void ExpressionModelsKeepOriginalTriangleCountsRigidPartsAndImportSettings(string name)
        {
            string original = name.Substring(0, name.LastIndexOf('_'));
            string path = SceneBuilder.ArtFolder + "/Models/" + name + ".fbx";
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var basis = AssetDatabase.LoadAssetAtPath<GameObject>(SceneBuilder.ArtFolder + "/Models/" + original + ".fbx");
            Assert.That(asset, Is.Not.Null, path);
            Assert.That(basis, Is.Not.Null, original);
            var meshes = asset.GetComponentsInChildren<MeshFilter>(true);
            var originals = basis.GetComponentsInChildren<MeshFilter>(true);
            Assert.That(meshes.Select(m => m.name).OrderBy(n => n), Is.EqualTo(originals.Select(m => m.name).OrderBy(n => n)));
            long Triangles(Mesh mesh) => Enumerable.Range(0, mesh.subMeshCount).Sum(i => (long)mesh.GetIndexCount(i) / 3);
            long tris = meshes.Sum(m => Triangles(m.sharedMesh));
            Assert.That(tris, Is.EqualTo(originals.Sum(m => Triangles(m.sharedMesh))));
            Assert.That(tris, Is.LessThanOrEqualTo(3000));
            foreach (var mesh in meshes)
            {
                var old = originals.Single(m => m.name == mesh.name);
                Assert.That(Vector3.Distance(mesh.transform.localPosition, old.transform.localPosition), Is.LessThan(0.0001f));
                Assert.That(Quaternion.Angle(mesh.transform.localRotation, old.transform.localRotation), Is.LessThan(0.001f));
                Assert.That(mesh.transform.localScale, Is.EqualTo(old.transform.localScale));
                Assert.That(Vector3.Distance(mesh.sharedMesh.bounds.center, old.sharedMesh.bounds.center), Is.LessThan(0.0001f));
                Assert.That(Vector3.Distance(mesh.sharedMesh.bounds.size, old.sharedMesh.bounds.size), Is.LessThan(0.0001f));
            }
            if (name.StartsWith("Disciple_L_") || name.StartsWith("Disciple_R_"))
            {
                Assert.That(asset.transform.Find("Body/Head"), Is.Not.Null);
                Assert.That(asset.transform.Find("Body/HeadForward"), Is.Not.Null);
                Assert.That(asset.transform.Find("Arms"), Is.Not.Null);
            }
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            Assert.That(importer.importAnimation, Is.False);
            Assert.That(importer.animationType, Is.EqualTo(ModelImporterAnimationType.None));
            Assert.That(importer.importNormals, Is.EqualTo(ModelImporterNormals.Import));
            Assert.That(importer.materialImportMode, Is.EqualTo(ModelImporterMaterialImportMode.None));
            Assert.That(importer.globalScale, Is.EqualTo(1f));
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void ScenesUseStoryExpressionsAndJesusAlwaysUsesCalm(int index)
        {
            Open(index);
            // Inspect mesh asset paths: the builder renames rower and Jesus prefab instances.
            var models = All<MeshFilter>().Select(m => Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(m.sharedMesh)))
                .Where(n => !string.IsNullOrEmpty(n)).Distinct().ToArray();
            var jesus = models.Where(n => n.StartsWith("Jesus_")).ToArray();
            Assert.That(jesus, Is.Not.Empty);
            Assert.That(jesus.All(n => n.EndsWith("_Calm")), Is.True, string.Join(", ", jesus));
            var disciples = models.Where(n => n.StartsWith("Disciple_")).ToArray();
            Assert.That(disciples.Length, Is.GreaterThanOrEqualTo(2), "Visible boat/shore witnesses must be present");
            if (index == 0)
                Assert.That(disciples.OrderBy(n => n), Is.EqualTo(new[] { "Disciple_Standing_B", "Disciple_Standing_D" }));
            else if (index == 3)
                Assert.That(disciples.All(n => n.EndsWith("_Awe")), Is.True, string.Join(", ", disciples));
            else
            {
                Assert.That(disciples.All(n => n.EndsWith("_Worried") || n.EndsWith("_Afraid")), Is.True,
                    "S1/S2 must contain no default/smile variants: " + string.Join(", ", disciples));
                Assert.That(disciples, Does.Contain("Disciple_R_Afraid"), "James fears the ghost reveal (S1_31/32)");
            }
        }

        [Test]
        public void BoatHasHarmlessSkyLightningAndAnimatedBowSplash()
        {
            RequireModels("Lightning", "BowSplash");
            Open(1);
            var lightning = One<StormLightning>();
            Assert.That(lightning.bolt, Is.Not.Null);
            Assert.That(lightning.bolt.activeSelf, Is.False);
            Assert.That(lightning.directionalLight.type, Is.EqualTo(LightType.Directional));
            Assert.That(lightning.directionalLight, Is.SameAs(One<WeatherController>().directionalLight));
            Assert.That(lightning.interval, Is.EqualTo(new Vector2(6f, 14f)));
            Assert.That(lightning.visibleDuration, Is.EqualTo(0.25f));
            Assert.That(lightning.GetComponentsInChildren<Collider>(true), Is.Empty);
            Assert.That(lightning.GetComponentsInChildren<MonoBehaviour>(true).Any(b => b is IObstacle), Is.False);
            var boltBounds = lightning.bolt.GetComponentInChildren<Renderer>(true).bounds;
            var camera = One<XROrigin>().Camera;
            Assert.That(Vector3.Distance(camera.transform.position, boltBounds.center), Is.InRange(80f, 150f));
            Vector3 screen = camera.WorldToViewportPoint(boltBounds.center);
            Assert.That(screen.z, Is.GreaterThan(0f));
            Assert.That(screen.x, Is.InRange(0.5f, 1f));
            Assert.That(screen.y, Is.InRange(0.5f, 1f));
            var ambient = RenderSettings.ambientLight;
            float intensity = lightning.directionalLight.intensity;
            try
            {
                lightning.ShowFlash();
                Assert.That(lightning.bolt.activeSelf, Is.True);
                Assert.That(lightning.directionalLight.intensity, Is.EqualTo(intensity + 0.18f).Within(0.001f));
            }
            finally { lightning.ClearFlash(); }
            Assert.That(RenderSettings.ambientLight, Is.EqualTo(ambient));
            Assert.That(lightning.directionalLight.intensity, Is.EqualTo(intensity));
            var splash = All<Transform>().Single(t => t.name == "BowSplash");
            Assert.That(splash.parent.name, Is.EqualTo("Boat Root"));
            Assert.That(splash.localPosition.z, Is.InRange(3.5f, 5.4f));
            Assert.That(splash.GetComponentsInChildren<Collider>(true), Is.Empty);
            var burst = splash.GetComponent<SplashBurst>();
            Assert.That(burst, Is.Not.Null);
            Assert.That(burst.progress, Is.SameAs(One<BoatProgress>()));
            Assert.That(burst.period, Is.InRange(2.5f, 4f));
            Assert.That(burst.growDuration + burst.fadeDuration, Is.LessThan(burst.period));
            Assert.That(splash.GetComponent<DecorativeMotion>(), Is.Null);
            foreach (var renderer in splash.GetComponentsInChildren<Renderer>())
            {
                var material = renderer.sharedMaterial;
                Assert.That(material.shader.name, Is.EqualTo("EyesOnTheLight/VertexColorSpray"));
                Assert.That(material.GetTag("RenderType", false), Is.EqualTo("Transparent"));
                Assert.That(material.renderQueue, Is.EqualTo((int)RenderQueue.Transparent));
                Assert.That(material.GetFloat("_Surface"), Is.EqualTo(1f));
                Assert.That(material.GetFloat("_ZWrite"), Is.Zero);
                Assert.That(material.GetFloat("_SrcBlend"), Is.EqualTo((float)BlendMode.SrcAlpha));
                Assert.That(material.GetFloat("_DstBlend"), Is.EqualTo((float)BlendMode.OneMinusSrcAlpha));
                Assert.That(material.GetColor("_BaseColor").a, Is.EqualTo(0.75f).Within(0.001f));
                Assert.That(renderer.shadowCastingMode, Is.EqualTo(ShadowCastingMode.Off));
                Assert.That(renderer.receiveShadows, Is.False);
            }
            Assert.That(splash.localScale.x, Is.InRange(1.5f, 2f));
            var splashCentre = camera.WorldToViewportPoint(splash.GetComponentInChildren<Renderer>().bounds.center);
            var rower = All<Transform>().Single(t => t.name == "Disciple Rower 2");
            var body = rower.Find("Body").GetComponent<Renderer>().bounds;
            var headRight = camera.WorldToViewportPoint(new Vector3(body.max.x, body.max.y - 0.17f, body.max.z));
            Assert.That(splashCentre.x, Is.GreaterThan(headRight.x), "Spray should read to the right of the rower's head");
            Assert.That(splashCentre.x, Is.LessThan(0.9f));
        }

        [Test]
        public void BoatSnapshotFlashPlacesBoltInsideUpperRightViewportAndFarClip()
        {
            RequireModels("Lightning");
            Open(1); // OneTimeSetUp has rebuilt S1 with the current builder.
            var camera = One<XROrigin>().Camera;
            float previousAspect = camera.aspect;
            StormLightning lightning = null;
            try
            {
                camera.aspect = SceneSnapshot.Width / (float)SceneSnapshot.Height;
                lightning = SceneSnapshot.PrepareForCapture(camera);
                Assert.That(lightning, Is.Not.Null);
                Assert.That(lightning.bolt.activeInHierarchy, Is.True);
                var renderer = lightning.bolt.GetComponentInChildren<Renderer>();
                Assert.That(renderer.enabled, Is.True);
                Vector3 viewport = camera.WorldToViewportPoint(renderer.bounds.center);
                Assert.That(viewport.x, Is.GreaterThan(0.55f).And.LessThan(0.95f));
                Assert.That(viewport.y, Is.GreaterThan(0.55f).And.LessThan(0.95f));
                Assert.That(viewport.z, Is.GreaterThan(0f).And.LessThan(camera.farClipPlane));
                Assert.That(Vector3.Distance(camera.transform.position, renderer.bounds.center), Is.LessThan(camera.farClipPlane));
                Assert.That(renderer.sharedMaterial.shader.name, Is.EqualTo("EyesOnTheLight/UnfoggedAdditive"));
                Assert.That(renderer.sharedMaterial.GetFloat("_Cull"), Is.EqualTo((float)CullMode.Off), "The FBX faces away from the player");
                Assert.That(renderer.sharedMaterial.GetFloat("_DstBlend"), Is.EqualTo((float)BlendMode.One));
            }
            finally
            {
                if (lightning != null) lightning.ClearFlash();
                camera.aspect = previousAspect;
            }
        }

        [Test]
        public void WalkingDecorationStaysOutsideLaneWithoutCollidersOrObstacles()
        {
            RequireModels("WaveWall", "Barrel");
            Open(2);
            var decor = All<Transform>().Single(t => t.name == "Walking Scene Decoration");
            Assert.That(decor.childCount, Is.EqualTo(2));
            Assert.That(decor.Find("Decor Plank"), Is.Null);
            Assert.That(decor.GetComponentsInChildren<Collider>(true), Is.Empty);
            Assert.That(decor.GetComponentsInChildren<MonoBehaviour>(true).Any(b => b is IObstacle || b is ObstacleBase), Is.False);
            foreach (Transform item in decor)
            {
                Assert.That(Mathf.Abs(item.position.x), Is.GreaterThanOrEqualTo(2.5f));
                foreach (var renderer in item.GetComponentsInChildren<Renderer>())
                    Assert.That(renderer.bounds.max.x <= -2.5f || renderer.bounds.min.x >= 2.5f, Is.True, item.name);
            }
            Assert.That(All<DecorativeMotion>().Length, Is.EqualTo(1), "Only Decor Barrel bobs after removing Decor Plank");
            Assert.That(decor.Find("Decor Barrel").GetComponent<DecorativeMotion>(), Is.Not.Null);
            Assert.That(One<ObstacleSpawner>().ActiveObstacles, Is.Empty);
        }

        [Test]
        public void WalkingHaloReadsAtSevenDegreesAndColumnIsVerticalAtOneHundredTenMeters()
        {
            Open(2);
            var target = One<WindUpGauge>().lightTarget;
            Assert.That(target.position, Is.EqualTo(new Vector3(0f, 1.7f, 110f)));
            SceneSnapshot.PrepareForCapture(One<XROrigin>().Camera);
            var halo = target.Find("Soft Cream Halo");
            float distance = Vector3.Distance(One<XROrigin>().Camera.transform.position, halo.position);
            Assert.That(2f * Mathf.Atan(halo.localScale.y / (2f * distance)) * Mathf.Rad2Deg, Is.EqualTo(7f).Within(0.01f));
            Assert.That(halo.GetComponent<Renderer>().sharedMaterial.GetColor("_BaseColor").a, Is.GreaterThanOrEqualTo(0.75f));
            var core = target.Find("Bright Cream Core");
            Assert.That(core, Is.Not.Null);
            foreach (var glow in new[] { halo, core, target.Find("Cream Light Column") })
            {
                var glowMaterial = glow.GetComponent<Renderer>().sharedMaterial;
                Assert.That(glowMaterial.shader.name, Is.EqualTo("EyesOnTheLight/UnfoggedAdditive"));
                Assert.That(glowMaterial.GetFloat("_SrcBlend"), Is.EqualTo((float)BlendMode.SrcAlpha));
                Assert.That(glowMaterial.GetFloat("_DstBlend"), Is.EqualTo((float)BlendMode.One));
                Assert.That(glowMaterial.GetColor("_BaseColor").r, Is.GreaterThan(1f));
                Assert.That(glow.GetComponentsInChildren<Collider>(), Is.Empty);
            }
            var column = target.Find("Cream Light Column");
            Assert.That(column, Is.Not.Null);
            Assert.That(column.GetComponent<Billboard>().yAxisOnly, Is.True);
            var bounds = column.GetComponent<Renderer>().bounds;
            Assert.That(bounds.min.y, Is.EqualTo(0f).Within(0.01f));
            Assert.That(bounds.max.y, Is.InRange(75f, 80f));
            Assert.That(bounds.size.x, Is.LessThanOrEqualTo(5.6f));
            Assert.That(column.GetComponentsInChildren<Collider>(), Is.Empty);
            var material = column.GetComponent<Renderer>().sharedMaterial;
            Assert.That(material.GetFloat("_DstBlend"), Is.EqualTo((float)BlendMode.One));
            var texture = (Texture2D)material.GetTexture("_BaseMap");
            Assert.That(texture.GetPixel(texture.width / 2, 0).a, Is.Zero);
            Assert.That(texture.GetPixel(texture.width / 2, texture.height - 1).a, Is.LessThan(0.01f));
            Assert.That(texture.GetPixel(texture.width / 2, texture.height / 5).a,
                Is.GreaterThan(texture.GetPixel(texture.width / 2, texture.height * 4 / 5).a), "Beam fades into the clouds");
        }

        [Test]
        public void WalkingReflectionLiesBetweenPlayerAndJesusAndSharesBeaconFade()
        {
            Open(2);
            var camera = One<XROrigin>().Camera;
            var target = One<WindUpGauge>().lightTarget;
            var streak = target.Find("Cream Water Reflection");
            Assert.That(streak, Is.Not.Null);
            Assert.That(streak.GetComponentsInChildren<Collider>(true), Is.Empty);
            Assert.That(streak.GetComponent<Billboard>(), Is.Null, "Reflection must remain flat");
            Assert.That(Mathf.Abs(Vector3.Dot(streak.forward, Vector3.up)), Is.EqualTo(1f).Within(0.001f));
            var renderer = streak.GetComponent<Renderer>();
            var bounds = renderer.bounds;
            Assert.That(bounds.min.y, Is.EqualTo(0.06f).Within(0.001f));
            Assert.That(bounds.max.y, Is.EqualTo(0.06f).Within(0.001f));
            Assert.That(bounds.min.z, Is.GreaterThan(camera.transform.position.z));
            Assert.That(bounds.max.z, Is.EqualTo(target.position.z).Within(0.001f));
            Assert.That(bounds.size.z, Is.InRange(60f, 70f));
            Assert.That(bounds.size.x, Is.LessThanOrEqualTo(5.6f));
            Assert.That(renderer.shadowCastingMode, Is.EqualTo(ShadowCastingMode.Off));
            Assert.That(renderer.receiveShadows, Is.False);
            var material = renderer.sharedMaterial;
            Assert.That(material.shader.name, Is.EqualTo("EyesOnTheLight/UnfoggedAdditive"));
            Assert.That(material.GetFloat("_ZTest"), Is.EqualTo((float)CompareFunction.Always),
                "Only the reflection overlays storm crests; other beacon glow retains depth testing");
            Assert.That(target.Find("Cream Light Column").GetComponent<Renderer>()
                .sharedMaterial.GetFloat("_ZTest"), Is.EqualTo((float)CompareFunction.LessEqual));
            Assert.That(target.Find("Soft Cream Halo").GetComponent<Renderer>()
                .sharedMaterial.GetFloat("_ZTest"), Is.EqualTo((float)CompareFunction.LessEqual));
            Assert.That(material.GetFloat("_ZWrite"), Is.Zero);
            Assert.That(material.GetFloat("_SrcBlend"), Is.EqualTo((float)BlendMode.SrcAlpha));
            Assert.That(material.GetFloat("_DstBlend"), Is.EqualTo((float)BlendMode.One));
            var texture = (Texture2D)material.GetTexture("_BaseMap");
            Assert.That(texture.GetPixel(texture.width / 2, 0).a, Is.Zero);
            Assert.That(texture.GetPixel(texture.width / 2, texture.height - 1).a, Is.Zero);
            // At this lateral offset only the far/wider half of the path remains visible.
            Assert.That(texture.GetPixel(texture.width / 4, texture.height / 5).a, Is.Zero);
            Assert.That(texture.GetPixel(texture.width / 4, texture.height * 4 / 5).a, Is.GreaterThan(0f));
            var fade = One<BeaconFade>();
            Assert.That(fade.transform, Is.SameAs(target));
            Assert.That(fade.glowRenderers, Is.EquivalentTo(new[] { target.Find("Cream Light Column").GetComponent<Renderer>(), renderer }));
            Assert.That(fade.AlphaAtDistance(10f), Is.LessThan(fade.AlphaAtDistance(50f)));
            Assert.That(fade.AlphaAtDistance(0f), Is.EqualTo(0.3f).Within(0.001f));
            Assert.That(fade.AlphaAtDistance(50f), Is.EqualTo(1f));
        }

        [Test]
        public void WalkingSnapshotShowsDiscBeamAboveHaloAndReflectionOnWater()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("Pixel verification requires graphics; SceneSnapshot.Run also performs this check.");
            Open(2);
            var camera = One<XROrigin>().Camera;
            Texture2D snapshot = null;
            try
            {
                snapshot = SceneSnapshot.Capture(camera);
                Assert.DoesNotThrow(() => SceneSnapshot.VerifyWalkingGlow(camera, snapshot));
            }
            finally { if (snapshot != null) Object.DestroyImmediate(snapshot); }
        }

        [TestCase(1, Language.English)]
        [TestCase(1, Language.Korean)]
        [TestCase(2, Language.English)]
        [TestCase(2, Language.Korean)]
        public void StoryPanelsLeaveTheLightVisibleAndDetectAnOccludingPanel(int scene, Language language)
        {
            Language previous = Localization.Current;
            try
            {
                Open(scene);
                Localization.SetLanguage(language, false);
                var camera = One<XROrigin>().Camera;
                camera.aspect = 1280f / 720f;
                camera.fieldOfView = 60f;
                camera.transform.rotation = Quaternion.Euler(0f, camera.transform.eulerAngles.y, 0f);
                var target = All<Transform>().Single(t => t.name == "Jesus Light Target");
                target.gameObject.SetActive(true);
                Vector3 point = camera.WorldToViewportPoint(target.position);
                Assert.That(point.z, Is.GreaterThan(0f));
                Assert.That(point.x, Is.InRange(0f, 1f));
                Assert.That(point.y, Is.InRange(0f, 1f));
                var story = StoryDirector.Instance;
                story.LoadScene("S" + scene, camera.transform);
                story.PlaySequence(new[] { scene == 1 ? "S1_33" : "S2_03" });
                story.Dialogue.Advance();
                story.Dialogue.RefreshPresentation();
                Canvas.ForceUpdateCanvases();
                Assert.DoesNotThrow(() => SceneSnapshot.VerifyStoryText(camera, "light dialogue"));
                if (scene == 1)
                {
                    target.position = camera.transform.position
                        + Quaternion.AngleAxis(LightRevealModel.BearingDegrees, Vector3.up)
                        * Vector3.ProjectOnPlane(One<StormEvents>().boat.forward, Vector3.up).normalized * LightRevealModel.StopDistance;
                    Assert.DoesNotThrow(() => SceneSnapshot.VerifyStoryText(camera, "approached light dialogue"));
                }
                story.Dialogue.Cancel();
                story.Hints.Show(scene == 1 ? "T3" : "T4");
                story.Bark(scene == 1 ? "S1_36" : "S2_10");
                story.Hints.RefreshPresentation();
                story.Barks.RefreshPresentation();
                Canvas.ForceUpdateCanvases();
                Assert.DoesNotThrow(() => SceneSnapshot.VerifyStoryText(camera, "light hint and bark"));

                var hint = story.Hints.GetComponentsInChildren<Canvas>().Single(c => c.name == "Hint Card");
                var rect = (RectTransform)hint.transform;
                rect.pivot = Vector2.one * 0.5f;
                hint.transform.SetPositionAndRotation(camera.transform.position + camera.transform.forward * 2f,
                    camera.transform.rotation);
                var error = Assert.Throws<System.InvalidOperationException>(() =>
                    SceneSnapshot.VerifyStoryLayout(camera, "intentional overlap"));
                Assert.That(error.Message, Does.Contain("covers the light target"));
            }
            finally { Localization.SetLanguage(previous, false); }
        }

        [Test]
        public void EndingJesusIsCenteredAtThreeMetersWithHisOwnCreamMaterial()
        {
            Open(3);
            var camera = One<XROrigin>().Camera;
            var target = All<Transform>().Single(t => t.name == "Jesus Light Target");
            Assert.That(target.Find("Cream Light Column"), Is.Null);
            Assert.That(target.Find("Cream Water Reflection"), Is.Null);
            Assert.That(All<BeaconFade>(), Is.Empty);
            Assert.That(Mathf.Abs(target.position.x - camera.transform.position.x), Is.LessThan(0.2f));
            Assert.That(target.position.z - camera.transform.position.z, Is.EqualTo(3f).Within(0.01f));
            var torso = target.Find("Torso Framing Anchor");
            var face = target.Find("Face Framing Anchor");
            Assert.That(Mathf.Abs(camera.transform.InverseTransformPoint(torso.position).x), Is.LessThan(0.2f));
            Vector3 screen = camera.WorldToViewportPoint(face.position);
            Assert.That(screen.x, Is.EqualTo(0.5f).Within(0.04f));
            Assert.That(screen.y, Is.InRange(0.51f, 0.6f));
            var shared = AssetDatabase.LoadAssetAtPath<Material>(SceneBuilder.GeneratedFolder + "/LowPoly Vertex Color.mat");
            foreach (var renderer in target.Find("Jesus (glowing low-poly figure)").GetComponentsInChildren<Renderer>())
            {
                Assert.That(renderer.sharedMaterial, Is.Not.SameAs(shared));
                Assert.That(AssetDatabase.Contains(renderer.sharedMaterial), Is.True);
                Assert.That(renderer.sharedMaterial.GetColor("_GlowTint"), Is.EqualTo(new Color(1.35f, 1.30f, 1.18f)));
            }
            Assert.That(shared.GetColor("_GlowTint"), Is.EqualTo(new Color(1.6f, 1.25f, 0.85f)));
            Assert.That(target.GetComponentInChildren<Light>().color, Is.EqualTo(new Color(1f, 0.95f, 0.86f)));
        }

        [Test]
        public void SavedUIReferencesSurviveReopeningAndReconfigureWithoutDuplicateCanvases()
        {
            Open(0);
            var title = One<TitleMenu>();
            Assert.That(All<SceneFlow>().Length, Is.EqualTo(1));
            Assert.That(title.MenuCanvas, Is.Not.Null);
            Assert.That(title.StartButton, Is.Not.Null);
            int canvasCount = All<Canvas>().Length;
            One<Subtitle>().Configure(One<XROrigin>().Camera.transform);
            title.Configure(One<SceneFlow>(), One<XROrigin>().Camera.transform, One<Subtitle>());
            Assert.That(All<Canvas>().Length, Is.EqualTo(canvasCount));
            Open(3);
            Assert.That(All<SceneFlow>(), Is.Empty);
            var ending = One<EndingSequence>();
            var panel = One<ResultPanel>();
            Assert.That(ending.resultPanel, Is.SameAs(panel));
            Assert.That(ending.weather, Is.Not.Null);
            Assert.That(ending.subtitle, Is.Not.Null);
            Assert.That(panel.PanelCanvas, Is.Not.Null);
            Assert.That(panel.RetryButton, Is.Not.Null);
            Assert.That(panel.TitleButton, Is.Not.Null);
            Assert.That(panel.PanelCanvas.gameObject.activeSelf, Is.False);
            canvasCount = All<Canvas>().Length;
            panel.Configure(null, One<XROrigin>().Camera.transform);
            Assert.That(All<Canvas>().Length, Is.EqualTo(canvasCount));
        }

        [Test]
        public void ReopeningKeepsAssetGuidsAndSceneOrder()
        {
            var paths = AssetDatabase.FindAssets("", new[] { SceneBuilder.GeneratedFolder, SceneBuilder.SceneFolder })
                .Select(AssetDatabase.GUIDToAssetPath).Where(p => !AssetDatabase.IsValidFolder(p)).OrderBy(p => p).ToArray();
            var guids = paths.Select(AssetDatabase.AssetPathToGUID).ToArray();
            EditorSceneManager.OpenScene(SceneBuilder.ScenePaths[0], OpenSceneMode.Single);
            Assert.That(paths.Select(AssetDatabase.AssetPathToGUID), Is.EqualTo(guids));
            Assert.That(EditorBuildSettings.scenes.Select(s => s.path), Is.EqualTo(SceneBuilder.ScenePaths));
            var rebuiltPaths = AssetDatabase.FindAssets("", new[] { SceneBuilder.GeneratedFolder, SceneBuilder.SceneFolder })
                .Select(AssetDatabase.GUIDToAssetPath).Where(p => !AssetDatabase.IsValidFolder(p)).OrderBy(p => p).ToArray();
            Assert.That(rebuiltPaths, Is.EqualTo(paths));
        }

        private static void RequireModels(params string[] names)
        {
            foreach (string name in names)
                if (AssetDatabase.LoadAssetAtPath<GameObject>(SceneBuilder.ArtFolder + "/Models/" + name + ".fbx") == null)
                    Assert.Ignore("Optional art has not been supplied: " + name);
        }

        [Test]
        public void BuiltScenesHaveAmbienceListenersAndAllFourScheduledWarningAssignments()
        {
            for (int i = 0; i < 4; i++)
            {
                Open(i);
                var weather = One<WeatherController>();
                Assert.That(weather.wind.clip, Is.Not.Null);
                Assert.That(weather.wind.clip.name, Is.EqualTo(i == 1 || i == 2 ? "storm_ambience_loop" : "calm_shore_loop"));
                Assert.That(weather.wind.spatialBlend, Is.Zero);
                Assert.That(weather.wind.loop, Is.True);
                Assert.That(All<AudioListener>().Length, Is.EqualTo(1));
                Assert.That(One<AudioListener>().GetComponent<Camera>(), Is.Not.Null);
            }
            Open(2);
            var entries = One<ObstacleSpawner>().sections.SelectMany(s => s.pattern.entries).ToArray();
            foreach (var entry in entries)
            {
                var expected = GameAudio.Clip(GameAudio.WarningId(entry.type));
                Assert.That(expected, Is.Not.Null, entry.type + " catalog warning");
                Assert.That(entry.parameters.telegraphSound, Is.SameAs(expected), entry.type.ToString());
            }
            Assert.That(entries.Select(e => e.type).Distinct(), Is.EquivalentTo(new[] {
                ObstacleType.FloatingDebris, ObstacleType.SideWave, ObstacleType.Lightning, ObstacleType.WaveWall }));
        }

        [Test]
        public void BuiltBoatHasOnlySwingRowingAndKeepsHullMaskAndLevelRig()
        {
            Open(1);
            var progress = One<BoatProgress>();
            var rowing = One<SwingRowing>();
            Assert.That(progress.rowing, Is.SameAs(rowing));
            Assert.That(rowing.progress, Is.SameAs(progress));
            Assert.That(All<HandDeflector>(), Is.Empty);
            Assert.That(All<ThreatIndicator>(), Is.Empty);
            Assert.That(All<Transform>().Any(t => t.name.Contains("Balance") || t.name.Contains("Barrel")
                || t.name.Contains("Boom") || t.name.Contains("Bailing") || t.name.Contains("Bucket")
                || t.name == "Water Inside Hull"), Is.False);
            Assert.That(All<MonoBehaviour>().Any(c => c != null && new[] { "BalanceController", "RollingBarrel",
                "BarrelContact", "SwingingBoom" }.Contains(c.GetType().Name)), Is.False);
            Assert.That(All<AudioSource>().Any(a => a.clip != null && (a.clip.name == "boom_creak" || a.clip.name == "barrel_roll")), Is.False);
            Assert.That(One<BoatRocker>().stableRig, Is.SameAs(One<XROrigin>().transform));
            Assert.That(One<BoatRocker>().progress, Is.SameAs(progress));
            Assert.That(One<HullWaterMask>().water, Is.Not.Empty);
            Assert.That(One<StormEvents>().timeout, Is.EqualTo(120f));
        }

        [Test]
        public void BoatTravelsOnlyAlongStartForwardWhileRowingPausesAndRockingKeepsCameraLevel()
        {
            Open(1);
            var progress = One<BoatProgress>();
            var rocker = One<BoatRocker>();
            var rig = One<XROrigin>();
            var travel = One<BoatTravel>();
            rocker.Configure(rocker.boat);
            Vector3 boatPosition = progress.transform.position, rigPosition = rig.transform.position;
            Quaternion rigRotation = rig.transform.rotation;
            progress.Step(0.5f, 1f); rocker.Step(0.5f); travel.Apply();
            Assert.That(progress.Distance, Is.GreaterThan(0f));
            Vector3 delta = travel.StartForward * progress.Distance;
            Assert.That(Vector3.Distance(progress.transform.position, boatPosition + delta), Is.LessThan(1e-4f));
            Assert.That(Vector3.Distance(rig.transform.position, rigPosition + delta), Is.LessThan(1e-4f));
            Assert.That(Quaternion.Angle(rig.transform.rotation, rigRotation), Is.LessThan(0.001f));
            float distance = progress.Distance, speed = progress.Speed, roll = rocker.RollDegrees;
            progress.Model.Paused = true;
            progress.Step(100f, 1f); rocker.Step(100f); travel.Apply();
            Assert.That(progress.Distance, Is.EqualTo(distance));
            Assert.That(progress.Speed, Is.EqualTo(speed));
            Assert.That(rocker.RollDegrees, Is.EqualTo(roll));
            Assert.That(Vector3.Distance(progress.transform.position, boatPosition + delta), Is.LessThan(1e-4f));
            progress.Model.Paused = false; progress.Model.BeginCoast();
            One<SwingRowing>().Step(0.02f);
            Assert.That(One<SwingRowing>().Paused, Is.True);
            Assert.That(One<SwingRowing>().StrokePower, Is.Zero);
            progress.Step(2.02f, 1f); travel.Apply();
            Assert.That(progress.Speed, Is.Zero);
            Assert.That(Vector3.Distance(progress.transform.position, boatPosition + travel.StartForward * progress.Distance), Is.LessThan(1e-4f));
            Assert.That(Quaternion.Angle(rig.transform.rotation, rigRotation), Is.LessThan(0.001f));
        }

        [Test]
        public void S1RouteRevealAndEveryMovingFollowerUseTheBoatFrame()
        {
            Open(1);
            var travel = One<BoatTravel>();
            var boat = travel.transform;
            Assert.That(Vector3.Distance(travel.StartPosition, SceneBuilder.BoatStartPosition), Is.LessThan(1e-4f));
            var water = GameObject.Find("Water (Water_Storm_Boat)").GetComponentsInChildren<Renderer>();
            Bounds lake = water[0].bounds;
            foreach (var renderer in water.Skip(1)) lake.Encapsulate(renderer.bounds);
            foreach (float distance in new[] { -6f, 0f, 160f, 160f + BoatSpeedModel.MaximumCoastDistance,
                160f + BoatSpeedModel.MaximumCoastDistance + LightRevealModel.StartDistance })
            {
                Vector3 point = travel.StartPosition + travel.StartForward * distance;
                Assert.That(point.x, Is.InRange(lake.min.x + 30f, lake.max.x - 30f));
                Assert.That(point.z, Is.InRange(lake.min.z + 30f, lake.max.z - 30f));
            }
            var weather = One<WeatherController>();
            Assert.That(weather.rain.transform.parent, Is.SameAs(boat));
            Assert.That(weather.rain.main.simulationSpace, Is.EqualTo(ParticleSystemSimulationSpace.Local));
            Assert.That(weather.rain.velocityOverLifetime.enabled, Is.True);
            Assert.That(weather.rain.velocityOverLifetime.space, Is.EqualTo(ParticleSystemSimulationSpace.World));
            var rainRig = weather.stormRain;
            Assert.That(rainRig.drops, Is.SameAs(weather.rain));
            Vector3 rainObserverPosition = rainRig.observer.position;
            rainRig.Follow();
            Vector3 rainPosition = rainRig.transform.position;
            boat.position += new Vector3(17f, 0f, 29f);
            boat.rotation = Quaternion.AngleAxis(35f, Vector3.up) * boat.rotation;
            rainRig.Follow();
            Vector3 observerDelta = rainRig.observer.position - rainObserverPosition;
            Assert.That(Vector3.Distance(rainRig.transform.position, rainPosition + observerDelta), Is.LessThan(0.001f));
            Assert.That(Quaternion.Angle(rainRig.transform.rotation, Quaternion.identity), Is.LessThan(0.001f),
                "Boat yaw must not rotate the world-directed rain");
            Assert.That(weather.wind.transform.IsChildOf(boat), Is.True);
            var lightning = One<StormLightning>();
            Assert.That(lightning.transform.parent, Is.SameAs(boat));
            Assert.That(lightning.observer, Is.SameAs(One<XROrigin>().Camera.transform));
            Assert.That(One<HullWaterMask>().boat, Is.SameAs(One<BoatRocker>().boat));
            Assert.That(One<BoatRocker>().boat.parent, Is.SameAs(boat));
            Assert.That(One<XROrigin>().transform.parent, Is.SameAs(boat));
            Assert.That(One<Subtitle>().head, Is.SameAs(One<XROrigin>().Camera.transform));
            Assert.That(One<Subtitle>().transform.parent, Is.SameAs(boat));
            var effects = One<BoatSpeedEffects>();
            foreach (var foam in new[] { effects.bow, effects.port, effects.starboard })
            {
                Assert.That(foam.transform.parent, Is.SameAs(boat));
                Assert.That(foam.main.simulationSpace, Is.EqualTo(ParticleSystemSimulationSpace.World));
                Assert.That(foam.emission.rateOverTime.constant, Is.Zero);
            }
            Assert.That(effects.rush.clip.name, Is.EqualTo("wind_gust"));
            Assert.That(effects.rush.loop, Is.True);
            Assert.That(effects.rush.dopplerLevel, Is.Zero);
            Assert.That(effects.rush.transform, Is.SameAs(effects.bow.transform));
            Assert.That(One<SwingRowing>().strokeAudio.transform.IsChildOf(boat), Is.True);
            Assert.That(All<Transform>().Single(t => t.name == "BowSplash").IsChildOf(boat), Is.True);
        }

        [Test]
        public void ReefedSailAndYardClearPlayerSightlineThroughoutS1LightApproach()
        {
            Open(1);
            var camera = One<XROrigin>().Camera;
            var storm = One<StormEvents>();
            var boat = One<BoatProgress>().transform;
            var hull = One<BoatRocker>().boat;
            var rig = All<Transform>().Single(t => t.name == "Reefed Sail Rig");
            var renderers = rig.GetComponentsInChildren<Renderer>();
            Assert.That(renderers.Length, Is.GreaterThanOrEqualTo(2));
            var light = storm.LightTarget.GetComponent<XRSimpleInteractable>();
            storm.Init(One<BoatProgress>(), boat, light: light);
            storm.timeout = 0f;
            storm.Step(0.01f);
            Assert.That(storm.LightRevealed, Is.True);
            for (int step = 0; step <= 30; step++)
            {
                if (step > 0) storm.Step(0.7f);
                foreach (float height in new[] { 1.3f, 1.7f, 2f })
                    foreach (float pitch in new[] { -2f, 0f, 2f })
                        foreach (float roll in new[] { -3f, 3f })
                        {
                            camera.transform.localPosition = Vector3.up * height;
                            hull.localRotation = Quaternion.Euler(pitch, 0f, roll);
                            Vector3 eye = camera.transform.position;
                            var ray = new Ray(eye, (storm.LightTarget.position - eye).normalized);
                            float distance = Vector3.Distance(eye, storm.LightTarget.position);
                            foreach (var renderer in renderers)
                            {
                                var bounds = renderer.bounds;
                                Assert.That(bounds.IntersectRay(ray, out float hit) && hit <= distance, Is.False, renderer.name);
                                foreach (float x in new[] { bounds.min.x, bounds.max.x })
                                    foreach (float z in new[] { bounds.min.z, bounds.max.z })
                                    {
                                        Vector3 delta = new Vector3(x, bounds.min.y, z) - eye;
                                        float elevation = Mathf.Atan2(delta.y, new Vector2(delta.x, delta.z).magnitude) * Mathf.Rad2Deg;
                                        Assert.That(elevation, Is.GreaterThan(28f), renderer.name);
                                    }
                            }
                        }
            }
        }

        [Test]
        public void S1LakeIsClippedAcrossHullAtMaximumRollAndKeepsExteriorStormShading()
        {
            Open(1);
            var mask = One<HullWaterMask>();
            Assert.That(mask.water, Is.Not.Empty);
            foreach (var renderer in mask.water)
                Assert.That(renderer.sharedMaterial.shader.name, Is.EqualTo("EyesOnTheLight/StormSea"));
            foreach (float roll in new[] { -14f, 0f, 14f })
                foreach (float pitch in new[] { -2f, 2f })
                {
                    mask.boat.rotation = Quaternion.Euler(pitch, 0f, roll);
                    mask.Apply();
                    foreach (float z in new[] { -4.5f, -3.1f, 0f, 3.1f, 4.2f })
                        foreach (float side in new[] { -0.95f, 0f, 0.95f })
                        {
                            float x = HullWaterMask.HalfWidth(z) * side;
                            Vector3 point = mask.boat.TransformPoint(new Vector3(x, 0f, z));
                            point.y = 0f; // sample the actual lake plane, not the rolled deck
                            Assert.That(mask.Masks(point), Is.True, $"Lake inside hull at {roll}/{pitch}: {point}");
                        }
                    Vector3 exterior = mask.boat.TransformPoint(new Vector3(3f, 0f, 0f)); exterior.y = 0f;
                    Assert.That(mask.Masks(exterior), Is.False);
                    var block = new MaterialPropertyBlock();
                    mask.water[0].GetPropertyBlock(block);
                    Assert.That(block.GetFloat("_HullMaskEnabled"), Is.EqualTo(1f));
                    Assert.That(block.GetMatrix("_WorldToHull"), Is.EqualTo(mask.boat.worldToLocalMatrix));
                }
            Vector3 originalCentre = mask.boat.position;
            One<BoatProgress>().Model.CompleteRoute(); One<BoatTravel>().Apply(); mask.Apply();
            Assert.That(mask.Masks(new Vector3(mask.boat.position.x, 0f, mask.boat.position.z)), Is.True);
            Assert.That(mask.Masks(originalCentre), Is.False, "The mask must leave its original world position with the hull");
        }

        [Test]
        public void S1RevealFadesAtHorizonThenArrivesBeforeDialogueSelectionWithoutPopping()
        {
            Open(1);
            var storm = One<StormEvents>();
            var target = storm.LightTarget;
            var visual = target.GetComponent<BoatLightReveal>();
            Assert.That(visual, Is.Not.Null);
            Assert.That(target.GetComponent<BeaconFade>(), Is.Null);
            Assert.That(target.GetComponent<SphereCollider>().radius, Is.GreaterThanOrEqualTo(7.5f));
            Assert.That(One<XROrigin>().Camera.farClipPlane, Is.GreaterThan(150f));
            storm.Init(One<BoatProgress>(), One<BoatProgress>().transform,
                light: target.GetComponent<XRSimpleInteractable>());
            storm.StoryControlled = true;
            storm.timeout = 0f;
            storm.Step(0.01f);
            Assert.That(visual.Brightness, Is.Zero);
            Assert.That(visual.FigureOpacity, Is.Zero);
            Assert.That(Vector3.Distance(storm.boat.position, target.position), Is.GreaterThan(100f));
            storm.AllowLightSelection();
            Assert.That(storm.CanChooseLight, Is.False, "A premature skip must not teleport/unlock the light");
            int arrivals = 0;
            storm.OnLightArrived += () => arrivals++;
            for (int i = 0; i < 210; i++)
            {
                storm.Step(0.1f);
                Assert.That(Vector3.Distance(storm.boat.position, target.position), Is.GreaterThan(59.9f));
                if (i < 65) Assert.That(visual.Brightness, Is.LessThan(1f));
            }
            storm.Step(0.01f);
            Assert.That(arrivals, Is.EqualTo(1));
            Assert.That(visual.Brightness, Is.EqualTo(1f));
            Assert.That(visual.FigureOpacity, Is.EqualTo(1f));
            Assert.That(storm.CanChooseLight, Is.True);
            Assert.That(Vector3.ProjectOnPlane(target.position - storm.boat.position, Vector3.up).magnitude, Is.EqualTo(60f).Within(0.01f));
        }

        [Test]
        public void BothStormScenesHaveAmbientLightningAndCalmSceneHasNone()
        {
            foreach (int scene in new[] { 1, 2 })
            {
                Open(scene);
                var flash = One<StormLightning>();
                Assert.That(flash.weather, Is.SameAs(One<WeatherController>()));
                Assert.That(flash.weather.stormOnStart, Is.True);
            }
            Open(3);
            Assert.That(All<StormLightning>(), Is.Empty);
        }


        private static void Open(int index) => EditorSceneManager.OpenScene(SceneBuilder.ScenePaths[index], OpenSceneMode.Single);
        private static T[] All<T>() where T : Component => SceneManager.GetActiveScene().GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();
        private static T One<T>() where T : Component
        {
            var components = All<T>();
            Assert.That(components, Has.Length.EqualTo(1), typeof(T).Name);
            return components[0];
        }
    }
}
