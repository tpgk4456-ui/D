using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using EyesOnTheLight.Flow;
using EyesOnTheLight.Obstacles;
using EyesOnTheLight.Scenery;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace EyesOnTheLight.Tests
{
    public sealed class DodgeableHazardsTests
    {
        private GameObject root, target;
        private PlayerContext player;
        private ArmSwingLocomotion arm;
        private readonly List<ObstacleBase> obstacles = new List<ObstacleBase>();
        private Language previousLanguage;
        private static readonly PropertyInfo Speed = typeof(ArmSwingLocomotion).GetProperty("CurrentSpeed");
        [SetUp]
        public void SetUp()
        {
            previousLanguage = Localization.Current;
            root = new GameObject("S2 test runner");
            var head = new GameObject("Head", typeof(Camera)).transform;
            head.SetParent(root.transform, false); head.localPosition = Vector3.up * 1.7f;
            head.GetComponent<Camera>().aspect = 16f / 9f;
            var left = new GameObject("Left").transform; left.SetParent(root.transform, false);
            var right = new GameObject("Right").transform; right.SetParent(root.transform, false);
            target = new GameObject("Light"); target.transform.position = new Vector3(0f, 1.7f, 110f);
            var gauge = root.AddComponent<WindUpGauge>(); gauge.Configure();
            var pose = root.AddComponent<BodyPoseDetector>(); pose.head = head; pose.Calibrate();
            arm = root.AddComponent<ArmSwingLocomotion>(); arm.head = head;
            player = new PlayerContext { originRoot = root.transform, head = head, leftHand = left, rightHand = right,
                gauge = gauge, pose = pose, lightTarget = target.transform };
        }
        [TearDown]
        public void TearDown()
        {
            foreach (var o in obstacles) if (o != null) Object.DestroyImmediate(o.gameObject);
            obstacles.Clear(); Object.DestroyImmediate(root); Object.DestroyImmediate(target);
            Localization.SetLanguage(previousLanguage, false); RunStats.Current.Dispose(); StormSea.TimeOverride = -1f;
        }
        private ObstacleBase Spawn(ObstacleType type, ObstacleSide side = ObstacleSide.Left, Transform parent = null)
        { var o = ObstacleFactory.Create(type, player, side, parent: parent); obstacles.Add(o); return o; }

        [TestCase(ObstacleType.Lightning)]
        [TestCase(ObstacleType.SideWave)]
        [TestCase(ObstacleType.WaveWall)]
        public void WarningAnchorAndMarkerStayWorldFixedWhenRigMovesAndTurns(ObstacleType type)
        {
            Speed.SetValue(arm, 4.2f);
            var obstacle = Spawn(type, parent: root.transform);
            Vector3 anchor = obstacle.transform.position;
            var marker = obstacle.GetComponentInChildren<GroundHazardMarker>();
            Vector3 centre = marker.Centre;
            root.transform.position += new Vector3(4f, 0f, 10f); root.transform.rotation = Quaternion.Euler(0f, 35f, 0f);
            obstacle.Step(.1f); marker.Refresh();
            if (type != ObstacleType.WaveWall) Assert.That(Vector3.Distance(obstacle.transform.position, anchor), Is.LessThan(0.001f));
            Assert.That(Vector3.Distance(marker.transform.position, centre), Is.LessThan(0.001f));
            Assert.That(marker.GetComponentsInChildren<MeshRenderer>().Length, Is.EqualTo(1));
            Assert.That(marker.GetComponent<MeshFilter>().sharedMesh.subMeshCount, Is.EqualTo(1));
            Assert.That(centre.z, Is.GreaterThan(0f));
        }
        // The same accelerating/decelerating input model used by desktop and VR drives each path.
        [TestCase(ObstacleType.Lightning, "continue")]
        [TestCase(ObstacleType.Lightning, "stop")]
        [TestCase(ObstacleType.Lightning, "react")]
        [TestCase(ObstacleType.SideWave, "continue")]
        [TestCase(ObstacleType.SideWave, "stop")]
        [TestCase(ObstacleType.SideWave, "react")]
        public void NaturalForwardResponsesCanEscapeAfterSevenTenthsReaction(ObstacleType type, string response)
        {
            var model = new ArmSwingModel();
            bool initiallyRunning = response != "react";
            if (initiallyRunning) model.Tick(2f, 0f, 0f, 1f, false, true);
            Speed.SetValue(arm, initiallyRunning ? 4.2f : 0f);
            var o = Spawn(type);
            for (int frame = 1; frame <= 600 && !o.IsComplete; frame++)
            {
                float time = frame * .01f;
                bool run = response == "continue" || (response == "stop" ? time <= .7f : time > .7f);
                float speed = model.Tick(.01f, 0f, 0f, 1f, false, run);
                root.transform.position += Vector3.forward * speed * .01f;
                o.Step(.01f);
            }
            Assert.That(o.IsComplete, Is.True); Assert.That(o.WasHit, Is.False);
            Assert.That(player.gauge.Spring, Is.EqualTo(1f));
        }
        [TestCase(ObstacleType.Lightning)]
        [TestCase(ObstacleType.SideWave)]
        public void StationaryBodyInsideMarkedAreaIsHit(ObstacleType type)
        {
            var o = Spawn(type);
            if (o is SideWave wave) root.transform.position = wave.LaneCentre;
            for (int i = 0; i < 600 && !o.IsComplete; i++) o.Step(.01f);
            Assert.That(o.IsComplete, Is.True); Assert.That(o.WasHit, Is.True);
            Assert.That(player.gauge.Spring, Is.LessThan(1f));
        }
        [Test]
        public void LightningFillReachesEdgeAtStrikeAndFlashIsBrief()
        {
            var lightning = Spawn(ObstacleType.Lightning);
            var marker = lightning.GetComponentInChildren<GroundHazardMarker>();
            Material material = marker.GetComponent<MeshRenderer>().sharedMaterial;
            Assert.That(material.GetFloat("_Progress"), Is.Zero);
            lightning.Step(1.25f); marker.Refresh();
            Assert.That(material.GetFloat("_Progress"), Is.EqualTo(.5f).Within(.0001f));
            lightning.Step(1.25f); marker.Refresh();
            Assert.That(material.GetFloat("_Progress"), Is.EqualTo(1f));
            Assert.That(material.GetFloat("_Flash"), Is.EqualTo(1f));
            lightning.Step(.21f); marker.Refresh();
            Assert.That(material.GetFloat("_Flash"), Is.Zero);
        }
        [Test]
        public void WallTrackingLossDuringCrossingDoesNotPunishThePlayer()
        {
            var wall = Spawn(ObstacleType.WaveWall);
            for (int frame = 0; frame < 560 && !wall.IsComplete; frame++)
            {
                if (frame == 480) player.leftHand = null;
                wall.Step(.01f);
            }
            Assert.That(wall.IsComplete, Is.True);
            Assert.That(wall.WasHit, Is.False);
        }
        [TestCase(ObstacleSide.Left)]
        [TestCase(ObstacleSide.Right)]
        public void SweptLaneHitsAtLowFrameRate(ObstacleSide side)
        {
            var wave = (SideWave)Spawn(ObstacleType.SideWave, side);
            root.transform.position = wave.LaneCentre;
            for (int i = 0; i < 50; i++) wave.Step(.05f);
            wave.Step(1.8f); wave.Step(.15f);
            Assert.That(wave.WasHit, Is.True, "Large sweep step must not tunnel through a standing body");
        }
        [TestCase(Language.English)]
        [TestCase(Language.Korean)]
        public void EveryTypeShowsLocalizedOutlinedTextAndShrinkingTimeBar(Language language)
        {
            Localization.SetLanguage(language, false);
            foreach (ObstacleType type in Enum.GetValues(typeof(ObstacleType)))
            {
                var o = Spawn(type); var view = o.GetComponent<HazardWarning>();
                view.Step(0f);
                Assert.That(view.WarningCanvas.gameObject.activeSelf, Is.True);
                Assert.That(view.Label.text, Is.EqualTo(Localization.Text(HazardWarning.MessageKey(type, ObstacleSide.Left, DesktopMode.IsActive))));
                Assert.That(view.Label.text, Is.Not.Empty.And.Not.Contains("???"));
                Assert.That(view.Label.GetComponent<UnityEngine.UI.Outline>(), Is.Not.Null);
                float before = view.TimeFraction;
                o.Step(.4f); view.Step(.4f);
                if (o.telegraphDuration > 0f) Assert.That(view.TimeFraction, Is.LessThan(before));
                else
                {
                    player.head.position += o.transform.forward * .5f; view.Step(0f);
                    Assert.That(view.TimeFraction, Is.LessThan(before), "A permanent barrel counts down remaining approach distance.");
                    player.head.position -= o.transform.forward * .5f;
                }
                Assert.That(view.GetComponentInChildren<UnityEngine.UI.Graphic>().raycastTarget, Is.False);
                o.Cancel(); view.Step(0f); Assert.That(view.WarningCanvas.gameObject.activeSelf, Is.False);
            }
            Assert.That(Localization.Text(HazardWarning.MessageKey(ObstacleType.WaveWall, ObstacleSide.Front, false)), Does.Not.Contain("Ctrl"));
            Assert.That(Localization.Text(HazardWarning.MessageKey(ObstacleType.WaveWall, ObstacleSide.Front, true)), Does.Contain("Ctrl"));
        }
        [TestCase(Language.English, 1f)]
        [TestCase(Language.Korean, 1f)]
        [TestCase(Language.English, 1.7777778f)]
        [TestCase(Language.Korean, 1.7777778f)]
        public void WarningFitsBelowFaithAboveSubtitlesAndLazilyFollowsTurns(Language language, float aspect)
        {
            Localization.SetLanguage(language, false);
            var camera = player.head.GetComponent<Camera>(); camera.aspect = aspect; camera.fieldOfView = 60f;
            var hud = root.AddComponent<FaithGaugeHud>();
            hud.Configure(player.gauge, player.head, null, null, null, null, null, null);
            hud.SetPresentationMode(false, true);
            var bark = WorldSpaceUI.CreateCanvas("Bark", root.transform, new Vector2(900f, 90f), camera);
            bark.transform.SetPositionAndRotation(camera.ViewportToWorldPoint(new Vector3(.5f, .22f, 2f)), player.head.rotation);
            var hint = WorldSpaceUI.CreateCanvas("Hint Card", root.transform, new Vector2(900f, 90f), camera);
            hint.transform.SetPositionAndRotation(camera.ViewportToWorldPoint(new Vector3(.5f, .88f, 2f)), player.head.rotation);
            var wave = Spawn(ObstacleType.SideWave); var warning = wave.GetComponent<HazardWarning>();
            warning.Step(0f); Canvas.ForceUpdateCanvases();
            foreach (float yaw in new[] { 0f, 35f })
            {
                player.head.rotation = Quaternion.Euler(0f, yaw, 0f);
                hud.SetPresentationMode(false, true); warning.Step(.016f); Canvas.ForceUpdateCanvases();
                Rect bounds = HazardWarning.Bounds(warning.WarningCanvas, camera);
                Assert.That(bounds.yMax, Is.LessThanOrEqualTo(hud.ViewportBounds(camera).yMin - .017f));
                Assert.That(bounds.yMin, Is.GreaterThanOrEqualTo(HazardWarning.Bounds(bark, camera).yMax + .017f));
                Assert.That(bounds.Overlaps(HazardWarning.Bounds(hint, camera)), Is.False);
                Assert.That(bounds.xMin, Is.GreaterThanOrEqualTo(.029f));
                Assert.That(bounds.xMax, Is.LessThanOrEqualTo(.971f));
                if (yaw > 0f) Assert.That(Quaternion.Angle(warning.WarningCanvas.transform.rotation, player.head.rotation), Is.GreaterThan(1f));
            }
        }
        [Test]
        public void LaneHasTwentyFourMetresAndMarkerVerticesFollowChangingSeaHeight()
        {
            var seaObject = new GameObject("Marker test sea");
            try
            {
                seaObject.AddComponent<StormSea>().intensity = .8f;
                var wave = Spawn(ObstacleType.SideWave);
                var marker = wave.GetComponentInChildren<GroundHazardMarker>();
                Assert.That(marker.Size.x, Is.GreaterThanOrEqualTo(24f));
                Assert.That(marker.Size.y, Is.GreaterThanOrEqualTo(4f));
                float old = 0f;
                foreach (float time in new[] { 0f, 2f })
                {
                    StormSea.TimeOverride = time; marker.Refresh();
                    var vertices = marker.GetComponent<MeshFilter>().sharedMesh.vertices;
                    foreach (var vertex in vertices)
                    {
                        Vector3 world = marker.transform.TransformPoint(vertex);
                        Assert.That(world.y - StormSea.SampleHeight(world, time), Is.EqualTo(.12f).Within(.0001f));
                    }
                    if (time == 0f) old = vertices[0].y;
                    else Assert.That(vertices[0].y, Is.Not.EqualTo(old).Within(.0001f));
                }
            }
            finally { Object.DestroyImmediate(seaObject); }
        }
        [Test]
        public void SweptRectangleHandlesBothCrossingAndAnOutsideParallelPath()
        {
            Assert.That(ObstacleJudge.SweptRectangle(new Vector2(-10f, 0f), new Vector2(10f, 0f),
                new Vector2(.52f, 1.72f), out float enter, out float exit), Is.True);
            Assert.That(enter, Is.LessThan(.5f)); Assert.That(exit, Is.GreaterThan(.5f));
            Assert.That(ObstacleJudge.SweptRectangle(new Vector2(-10f, 3f), new Vector2(10f, 3f),
                new Vector2(.52f, 1.72f), out _, out _), Is.False);
        }
        [Test]
        public void GroundShaderHasNoImportErrorsAndMigrationRetainsItInPlayerBuilds()
        {
            Shader shader = Shader.Find(GroundHazardMarker.ShaderName);
            Assert.That(shader, Is.Not.Null);
            Assert.That(UnityEditor.ShaderUtil.ShaderHasError(shader), Is.False);
            var settings = new UnityEditor.SerializedObject(UnityEngine.Rendering.GraphicsSettings.GetGraphicsSettings());
            var included = settings.FindProperty("m_AlwaysIncludedShaders");
            bool found = false;
            for (int i = 0; i < included.arraySize; i++) found |= included.GetArrayElementAtIndex(i).objectReferenceValue == shader;
            Assert.That(found, Is.True, "Run Migration08a.Run before tests and builds.");
        }
    }
}
