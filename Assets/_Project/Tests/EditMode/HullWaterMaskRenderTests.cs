using EyesOnTheLight.Boat;
using EyesOnTheLight.Scenery;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace EyesOnTheLight.Tests
{
    public sealed class HullWaterMaskRenderTests
    {
        [TestCase(-14f, 0f)]
        [TestCase(14f, 0f)]
        [TestCase(-14f, 3f)]
        [TestCase(14f, 3f)]
        public void LakeShaderRendersExteriorButNoWaterPixelsInsideHullAtMaximumRoll(float roll, float waterHeight)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("Pixel verification requires a graphics-enabled Unity test run.");
            var cameraObject = new GameObject("Hull mask render camera");
            var hull = new GameObject("Test hull");
            var lake = GameObject.CreatePrimitive(PrimitiveType.Plane);
            Material material = null;
            RenderTexture target = null;
            Texture2D image = null;
            var previous = RenderTexture.active;
            try
            {
                var shader = Shader.Find("EyesOnTheLight/StormSea");
                Assert.That(shader, Is.Not.Null);
                Assert.That(shader.isSupported, Is.True);
                material = new Material(shader);
                lake.layer = 31;
                // The elevated cases reject the old 1.5 m ceiling in the actual fragment shader.
                lake.transform.position = Vector3.up * waterHeight;
                lake.transform.localScale = Vector3.one * 2f;
                lake.GetComponent<Renderer>().sharedMaterial = material;
                var sea = lake.AddComponent<StormSea>();
                sea.calmCenter = hull.transform;
                sea.calmRadius = 4f;
                sea.ApplySettings();
                hull.transform.rotation = Quaternion.Euler(2f, 0f, roll);
                var mask = hull.AddComponent<HullWaterMask>();
                mask.boat = hull.transform;
                mask.water = new[] { lake.GetComponent<Renderer>() };
                mask.Apply();
                var camera = cameraObject.AddComponent<Camera>();
                camera.enabled = false;
                camera.transform.SetPositionAndRotation(new Vector3(0f, 8f, 0f), Quaternion.Euler(90f, 0f, 0f));
                camera.orthographic = true;
                camera.orthographicSize = 6f;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.magenta;
                camera.cullingMask = 1 << 31;
                camera.allowHDR = false;
                camera.allowMSAA = false;
                var data = camera.GetUniversalAdditionalCameraData();
                data.allowXRRendering = false;
                data.renderPostProcessing = false;
                target = new RenderTexture(128, 128, 24);
                camera.targetTexture = target;
                camera.aspect = 1f;
                camera.Render();
                camera.Render();
                RenderTexture.active = target;
                image = new Texture2D(128, 128, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, 128, 128), 0, 0);
                image.Apply();
                // At +3 m, roll moves a world-vertical sample toward the tapered sides;
                // keep the elevated samples inside the footprint rather than over its narrow tips.
                float[] stations = waterHeight > 0f ? new[] { -3f, -1.5f, 0f, 1.5f, 3f }
                    : new[] { -4f, -2f, 0f, 2f, 4f };
                foreach (float z in stations)
                {
                    var point = camera.WorldToViewportPoint(new Vector3(0f, waterHeight, z));
                    var pixel = image.GetPixel(Mathf.FloorToInt(point.x * 128), Mathf.FloorToInt(point.y * 128));
                    Assert.That(pixel.r, Is.GreaterThan(0.9f), "Interior lake fragment must be discarded");
                    Assert.That(pixel.b, Is.GreaterThan(0.9f));
                    Assert.That(pixel.g, Is.LessThan(0.1f));
                }
                var outside = camera.WorldToViewportPoint(new Vector3(3f, waterHeight, 0f));
                var waterPixel = image.GetPixel(Mathf.FloorToInt(outside.x * 128), Mathf.FloorToInt(outside.y * 128));
                Assert.That(waterPixel.g > 0.1f || waterPixel.r < 0.9f || waterPixel.b < 0.9f, Is.True,
                    "Exterior storm water must still render; a disabled renderer cannot pass this check");
            }
            finally
            {
                RenderTexture.active = previous;
                Object.DestroyImmediate(cameraObject);
                Object.DestroyImmediate(hull);
                Object.DestroyImmediate(lake);
                if (image != null) Object.DestroyImmediate(image);
                if (target != null) { target.Release(); Object.DestroyImmediate(target); }
                if (material != null) Object.DestroyImmediate(material);
            }
        }
    }
}
