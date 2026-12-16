using System.IO;
using System.Linq;
using EyesOnTheLight.Boat;
using EyesOnTheLight.EditorTools;
using EyesOnTheLight.Flow;
using EyesOnTheLight.Scenery;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace EyesOnTheLight.Tests
{
    public sealed class StormLook08cTests
    {
        private SceneSetup[] previous;
        private Scene scene;
        private Camera camera;
        private StormLens lens;
        [SetUp] public void Setup()
        {
            previous = EditorSceneManager.GetSceneManagerSetup();
            scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "S1_Boat";
            camera = new GameObject("Test camera").AddComponent<Camera>();
            camera.fieldOfView = 67.125f;
            lens = camera.gameObject.AddComponent<StormLens>(); lens.targetCamera = camera;
            lens.InvokeLifecycle("OnEnable"); // Drive scene-change subscription explicitly in EditMode.
        }
        [TearDown] public void Restore()
        {
            if (lens != null) lens.InvokeLifecycle("OnDisable");
            if (previous.Length > 0 && previous.All(s => !string.IsNullOrEmpty(s.path)))
                EditorSceneManager.RestoreSceneManagerSetup(previous);
            else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }
        [Test] public void DesktopKickHasQuickAttackAndRestoresExactBaselineAtReleaseDisableAndSceneChange()
        {
            float before = camera.fieldOfView;
            lens.Stroke(RowingGrade.Perfect); lens.Step(0.1f,false);
            Assert.That(camera.fieldOfView, Is.EqualTo(before+12f));
            lens.Step(0.6f,false); Assert.That(camera.fieldOfView, Is.EqualTo(before));
            lens.Stroke(RowingGrade.Perfect); lens.Step(0.1f,false); lens.enabled=false;
            lens.InvokeLifecycle("OnDisable");
            Assert.That(camera.fieldOfView, Is.EqualTo(before));
            lens.enabled=true; lens.InvokeLifecycle("OnEnable"); lens.Stroke(RowingGrade.Good); lens.Step(0.1f,false);
            Assert.That(camera.fieldOfView-before, Is.EqualTo(12f*0.62f).Within(0.00001f));
            // EditMode cannot add a second untitled scene; call the activeSceneChanged handler itself.
            typeof(StormLens).GetMethod("SceneChanged", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(lens, new object[] { scene, scene });
            Assert.That(camera.fieldOfView, Is.EqualTo(before));
        }
        [Test] public void PauseAndMasterSwitchRestoreFovAndClearPassImmediately()
        {
            float before=camera.fieldOfView;
            var boat=new GameObject("Boat").AddComponent<BoatSpeedEffects>();
            boat.progress=boat.gameObject.AddComponent<BoatProgress>(); lens.boat=boat;
            lens.Stroke(RowingGrade.Perfect); lens.Step(0.1f,false);
            boat.progress.Model.Paused=true; lens.Step(0,false);
            Assert.That(camera.fieldOfView, Is.EqualTo(before)); Assert.That(lens.CanRender, Is.False);
            boat.progress.Model.Paused=false; lens.Stroke(RowingGrade.Perfect); lens.Step(0.1f,false);
            lens.effectsEnabled=false; lens.Step(0,false);
            Assert.That(camera.fieldOfView, Is.EqualTo(before)); Assert.That(lens.CanRender, Is.False);
        }
        [Test] public void XrNeverKicksCameraAndHalvesRainWithReducedEdgeRush()
        {
            float before=camera.fieldOfView;
            lens.Stroke(RowingGrade.Perfect); lens.Step(0.1f,true);
            Assert.That(camera.fieldOfView, Is.EqualTo(before));
            Assert.That(lens.Rain, Is.EqualTo(lens.rainStrength*0.5f));
            Assert.That(lens.Rush, Is.EqualTo(lens.rushStrength*0.35f).Within(0.00001f));
            lens.Step(0.6f,true); Assert.That(camera.fieldOfView, Is.EqualTo(before));
        }
        [Test] public void ZeroStrengthsSkipPassAndLeaveFovUntouched()
        {
            float before=camera.fieldOfView;
            lens.rainStrength=lens.rushStrength=0f;
            lens.Stroke(RowingGrade.Perfect); lens.Step(0.1f,false);
            Assert.That(lens.CanRender, Is.False);
            Assert.That(camera.fieldOfView, Is.EqualTo(before));
        }
        [TestCase("S0_Lakeshore",false)] [TestCase("S3_ReachJesus",false)] [TestCase("Title",false)]
        [TestCase("S1_Boat",true)] [TestCase("S2_WalkOnWater",true)]
        public void OnlyStormScenesEnqueuePass(string name,bool expected)
        {
            Assert.That(StormLens.ShouldRender(name,true,0.5f,0f), Is.EqualTo(expected));
            Assert.That(StormLens.ShouldRender(name,true,0f,0f), Is.False);
            Assert.That(StormLens.ShouldRender(name,false,1f,1f), Is.False);
        }
        [Test] public void GoodAndPerfectJudgmentsReachLensThroughBoatEffects()
        {
            var rowing = new GameObject("Rowing").AddComponent<SwingRowing>();
            var progress = rowing.gameObject.AddComponent<BoatProgress>();
            progress.rowing=rowing; rowing.progress=progress;
            var effects=rowing.gameObject.AddComponent<BoatSpeedEffects>(); effects.progress=progress; effects.lens=lens;
            effects.Apply();
            rowing.Rhythm.Tick(1.5f); rowing.Rhythm.Stroke(); lens.Step(0.1f,false);
            float perfect=lens.Rush;
            rowing.Rhythm.Tick(1.15f); rowing.Rhythm.Stroke(); lens.Step(0.1f,false);
            Assert.That(lens.Rush, Is.GreaterThan(0f).And.LessThan(perfect));
        }
        [TestCase("PC")] [TestCase("Mobile")]
        public void RendererHasExactlyOneRetainedStormLensPass(string name)
        {
            var renderer=AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/"+name+"_Renderer.asset");
            var features=renderer.rendererFeatures.OfType<StormLensFeature>().ToArray();
            Assert.That(features, Has.Length.EqualTo(1)); Assert.That(features[0].isActive, Is.True);
            Assert.That(features[0].material.shader.name, Is.EqualTo("EyesOnTheLight/StormLens"));
        }
        [TestCase("StormSea")] [TestCase("StormWave")] [TestCase("TyphoonSky")] [TestCase("StormRain")] [TestCase("StormLens")]
        public void StormShadersCompileAndRetainStereoVariants(string name)
        {
            var path="Assets/_Project/Art/Shaders/"+name+".shader";
            var shader=AssetDatabase.LoadAssetAtPath<Shader>(path);
            Assert.That(shader, Is.Not.Null); Assert.That(ShaderUtil.ShaderHasError(shader), Is.False);
            string code=File.ReadAllText(path);
            Assert.That(code, Does.Contain("#pragma target 3.5"));
            Assert.That(code, Does.Contain("#pragma multi_compile_instancing"));
            Assert.That(code, Does.Contain("UNITY_VERTEX_OUTPUT_STEREO"));
            Assert.That(code, Does.Contain("UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO"));
            Assert.That(code, Does.Contain("UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX"));
            if (name=="StormLens") Assert.That(code, Does.Contain("SAMPLE_TEXTURE2D_X"));
        }
        [TestCase(1)] [TestCase(2)]
        public void StormSceneRainFollowsPlayerInAllDirectionsAndStaysBelow1500(int index)
        {
            EditorSceneManager.OpenScene(SceneBuilder.ScenePaths[index]);
            var weather=Object.FindAnyObjectByType<WeatherController>();
            var rig=weather.stormRain; Assert.That(rig, Is.Not.Null);
            Assert.That(rig.drops.main.maxParticles+rig.splashes.main.maxParticles, Is.LessThanOrEqualTo(1500));
            Assert.That(rig.drops.shape.scale.x, Is.GreaterThanOrEqualTo(20));
            Assert.That(rig.drops.shape.scale.z, Is.GreaterThanOrEqualTo(20));
            Assert.That(rig.drops.velocityOverLifetime.x.constant, Is.LessThan(-4f));
            Assert.That(rig.drops.velocityOverLifetime.y.constant, Is.LessThan(-20));
            rig.observer.position+=new Vector3(17,0,-21); rig.Follow();
            Assert.That(rig.transform.position.x, Is.EqualTo(rig.observer.position.x));
            Assert.That(rig.transform.position.z, Is.EqualTo(rig.observer.position.z));
            weather.SetCalm(); Assert.That(rig.storm, Is.False); Assert.That(rig.splashes.particleCount, Is.Zero);
        }
    }
}
