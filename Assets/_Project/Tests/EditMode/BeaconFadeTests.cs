using EyesOnTheLight.Flow;
using NUnit.Framework;
using UnityEngine;

namespace EyesOnTheLight.Tests
{
    public sealed class BeaconFadeTests
    {
        [Test]
        public void CameraApproachFadesBothEffectsWithoutChangingSharedMaterialsAndRestoresOverrides()
        {
            var root = new GameObject("Beacon");
            var cameraObject = new GameObject("Test Camera");
            var material = new Material(Shader.Find("EyesOnTheLight/UnfoggedAdditive"));
            try
            {
                var camera = cameraObject.AddComponent<Camera>();
                root.transform.position = new Vector3(0f, 1.7f, 60f);
                material.SetColor("_BaseColor", new Color(1.8f, 1.5f, 1.2f, 0.65f));
                var fade = root.AddComponent<BeaconFade>();
                fade.glowRenderers = new Renderer[2];
                for (int i = 0; i < fade.glowRenderers.Length; i++)
                {
                    var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    quad.transform.SetParent(root.transform);
                    fade.glowRenderers[i] = quad.GetComponent<Renderer>();
                    fade.glowRenderers[i].sharedMaterial = material;
                }
                var original = new MaterialPropertyBlock();
                original.SetFloat("_BeaconTestValue", 0.42f);
                fade.glowRenderers[0].SetPropertyBlock(original);
                var block = new MaterialPropertyBlock();
                camera.transform.position = new Vector3(0f, 1.7f, 10f);
                fade.ApplyForCamera(camera);
                fade.glowRenderers[0].GetPropertyBlock(block);
                float farAlpha = block.GetColor("_BaseColor").a;
                Assert.That(farAlpha, Is.EqualTo(0.65f).Within(0.001f));
                camera.transform.position = new Vector3(0f, 1.7f, 50f);
                fade.ApplyForCamera(camera);
                foreach (var renderer in fade.glowRenderers)
                {
                    renderer.GetPropertyBlock(block);
                    Assert.That(block.GetColor("_BaseColor").a, Is.LessThan(farAlpha));
                    Assert.That(block.GetColor("_BaseColor").a, Is.EqualTo(0.65f * fade.AlphaAtDistance(10f)).Within(0.001f));
                    Assert.That(block.GetColor("_BaseColor").r, Is.EqualTo(1.8f).Within(0.001f));
                    Assert.That(renderer.sharedMaterial, Is.SameAs(material));
                }
                // Height changes (including sinking) must not undo the close-range fade.
                camera.transform.position = new Vector3(0f, -5f, 59f);
                fade.ApplyForCamera(camera);
                fade.ApplyForCamera(camera); // Repeated application must not compound the alpha.
                fade.glowRenderers[0].GetPropertyBlock(block);
                Assert.That(block.GetColor("_BaseColor").a, Is.EqualTo(0.65f * 0.3f).Within(0.001f));
                Assert.That(block.GetFloat("_BeaconTestValue"), Is.EqualTo(0.42f).Within(0.001f));
                Assert.That(material.GetColor("_BaseColor").a, Is.EqualTo(0.65f).Within(0.001f));
                // OnDisable is not invoked for edit-mode components; call what it calls (Restore) directly.
                fade.Restore();
                fade.glowRenderers[0].GetPropertyBlock(block);
                Assert.That(block.GetFloat("_BeaconTestValue"), Is.EqualTo(0.42f).Within(0.001f));
                fade.glowRenderers[1].GetPropertyBlock(block);
                Assert.That(block.isEmpty, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(cameraObject);
                Object.DestroyImmediate(material);
            }
        }
    }
}
