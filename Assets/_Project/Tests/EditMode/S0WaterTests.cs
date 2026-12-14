using System.Linq;
using EyesOnTheLight.EditorTools;
using EyesOnTheLight.Flow;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace EyesOnTheLight.Tests
{
    public sealed class S0WaterTests
    {
        private SceneSetup[] previous;
        [SetUp] public void Open()
        {
            previous = EditorSceneManager.GetSceneManagerSetup();
            EditorSceneManager.OpenScene(SceneBuilder.ScenePaths[0], OpenSceneMode.Single);
        }
        [TearDown] public void Restore()
        {
            if (previous.Length > 0 && previous.All(s => !string.IsNullOrEmpty(s.path)))
                EditorSceneManager.RestoreSceneManagerSetup(previous);
            else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        [Test] public void LakeUsesPackageShaderAndNormalsAtOriginalRestHeightWithoutFacets()
        {
            var lake = GameObject.Find("Water (Water_Day)");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SceneBuilder.IdyllicWaterPrefabPath);
            var renderer = lake.GetComponent<MeshRenderer>();
            var source = prefab.GetComponent<MeshRenderer>().sharedMaterial;
            Assert.That(renderer.sharedMaterial.shader, Is.SameAs(source.shader));
            Assert.That(ShaderUtil.ShaderHasError(renderer.sharedMaterial.shader), Is.False);
            Assert.That(AssetDatabase.GetAssetPath(renderer.sharedMaterial), Is.EqualTo(SceneBuilder.S0WaterMaterialPath));
            foreach (string normal in new[] { "_Refraction_Normal", "_Second_Refraction_Normal" })
                Assert.That(renderer.sharedMaterial.GetTexture(normal), Is.SameAs(source.GetTexture(normal)));
            // Water_Day was instantiated at the origin; its rest water level was y=0.
            Assert.That(lake.transform.position.y, Is.EqualTo(0f).Within(0.01f));
            var filter = lake.GetComponent<MeshFilter>();
            Assert.That(filter.sharedMesh, Is.SameAs(prefab.GetComponent<MeshFilter>().sharedMesh));
            Assert.That(filter.sharedMesh.vertices.All(v => Mathf.Abs(lake.transform.TransformPoint(v).y) < 0.01f), Is.True);
            Assert.That(filter.sharedMesh.normals.All(n => Vector3.Dot(n, Vector3.up) > 0.999f), Is.True);
            Assert.That(renderer.bounds.min.x, Is.LessThanOrEqualTo(-250.2f));
            Assert.That(renderer.bounds.max.x, Is.GreaterThanOrEqualTo(250.2f));
            Assert.That(renderer.bounds.min.z, Is.LessThanOrEqualTo(-250.2f));
            Assert.That(renderer.bounds.max.z, Is.GreaterThanOrEqualTo(250.2f));
            Assert.That(renderer.shadowCastingMode, Is.EqualTo(ShadowCastingMode.Off));
            Assert.That(renderer.receiveShadows, Is.False);
            var camera = Camera.main.GetUniversalAdditionalCameraData();
            Assert.That(camera.requiresDepthOption, Is.EqualTo(CameraOverrideOption.On));
            Assert.That(camera.requiresColorOption, Is.EqualTo(CameraOverrideOption.On));
        }

        [TestCase(1, "Water_Storm_Boat")]
        [TestCase(2, "Water_Storm")]
        [TestCase(3, "Water_Dawn")]
        public void OtherScenesKeepTheirWaterMeshesMaterialsAndCameraOptions(int index, string model)
        {
            EditorSceneManager.OpenScene(SceneBuilder.ScenePaths[index], OpenSceneMode.Single);
            var water = GameObject.Find("Water (" + model + ")");
            var original = AssetDatabase.LoadAssetAtPath<GameObject>(SceneBuilder.ArtFolder + "/Models/" + model + ".fbx");
            Assert.That(water.GetComponentsInChildren<MeshFilter>().Select(f => f.sharedMesh),
                Is.EqualTo(original.GetComponentsInChildren<MeshFilter>().Select(f => f.sharedMesh)));
            foreach (var r in water.GetComponentsInChildren<MeshRenderer>())
            {
                Assert.That(r.sharedMaterial.shader.name, Is.EqualTo("EyesOnTheLight/VertexColorLowPoly"));
                Assert.That(r.enabled, Is.EqualTo(index == 3));
            }
            Assert.That(water.transform.position, Is.EqualTo(Vector3.zero));
            var camera = Camera.main.GetUniversalAdditionalCameraData();
            Assert.That(camera.requiresDepthOption, Is.Not.EqualTo(CameraOverrideOption.On));
            Assert.That(camera.requiresColorOption, Is.Not.EqualTo(CameraOverrideOption.On));
        }

        [Test] public void GraphicsRenderCompilesAssetWaterShaderWithoutErrors()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("Requires graphics run");
            var camera = Camera.main;
            var target = RenderTexture.GetTemporary(128, 128, 24);
            var previousTarget = camera.targetTexture;
            try
            {
                camera.targetTexture = target;
                camera.Render();
                var shader = GameObject.Find("Water (Water_Day)").GetComponent<MeshRenderer>().sharedMaterial.shader;
                Assert.That(shader.isSupported, Is.True);
                Assert.That(ShaderUtil.ShaderHasError(shader), Is.False,
                    string.Join("\n", ShaderUtil.GetShaderMessages(shader).Select(m => m.message)));
            }
            finally { camera.targetTexture = previousTarget; RenderTexture.ReleaseTemporary(target); }
        }

        [Test] public void GraphicsLakeDoesNotDrawOverTitleStartButton()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("Requires graphics run");
            var title = Object.FindAnyObjectByType<TitleMenu>();
            title.RefreshPresentation();
            title.MenuCanvas.GetComponent<CanvasGroup>().alpha = 1f;
            Canvas.ForceUpdateCanvases();
            var camera = Camera.main;
            var target = RenderTexture.GetTemporary(SceneSnapshot.Width, SceneSnapshot.Height, 24);
            var pixels = new Texture2D(SceneSnapshot.Width, SceneSnapshot.Height, TextureFormat.RGB24, false);
            var previousTarget = camera.targetTexture;
            var previousActive = RenderTexture.active;
            try
            {
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, pixels.width, pixels.height), 0, 0);
                pixels.Apply();
                var button = title.StartButton.GetComponent<RectTransform>();
                var sample = camera.WorldToScreenPoint(button.TransformPoint(new Vector3(button.rect.width * 0.3f, 0, 0)));
                Color color = pixels.GetPixel(Mathf.RoundToInt(sample.x), Mathf.RoundToInt(sample.y));
                Assert.That(color.r, Is.GreaterThan(color.b * 1.5f), "The gold start button must not be covered by blue water: " + color);
                Assert.That(color.g, Is.GreaterThan(color.b * 1.5f), "The gold start button must remain visible: " + color);
            }
            finally
            {
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(pixels);
            }
        }
    }
}
