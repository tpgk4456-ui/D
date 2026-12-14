using System;
using System.Linq;
using EyesOnTheLight.EditorTools;
using EyesOnTheLight.Scenery;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace EyesOnTheLight.Tests
{
    public sealed class StormSeaTests
    {
        private SceneSetup[] previous;
        private StormSea sea;
        private Material material;

        [SetUp]
        public void SetUp()
        {
            previous = EditorSceneManager.GetSceneManagerSetup();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("Test sea");
            var renderer = root.AddComponent<MeshRenderer>();
            material = new Material(Shader.Find("EyesOnTheLight/StormSea"));
            renderer.sharedMaterial = material;
            sea = root.AddComponent<StormSea>();
            StormSea.TimeOverride = -1f;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(sea.gameObject);
            Object.DestroyImmediate(material);
            StormSea.TimeOverride = -1f;
            if (previous.Length > 0 && previous.All(s => !string.IsNullOrEmpty(s.path)))
                EditorSceneManager.RestoreSceneManagerSetup(previous);
        }

        // Independent double-precision reference. Fixed-point inversion avoids copying the production Newton solver.
        private Vector3 ReferenceSurface(double x, double z, double time)
        {
            double scale = sea.intensity;
            if (sea.calmCenter != null && sea.calmRadius > 0f)
            {
                double a = x - sea.calmCenter.position.x, b = z - sea.calmCenter.position.z;
                double falloff = Math.Max(0.001, sea.calmOuterRadius - sea.calmRadius);
                double t = Math.Max(0, Math.Min(1, (Math.Sqrt(a * a + b * b) - sea.calmRadius) / falloff));
                scale *= 0.20 + 0.80 * t * t * (3 - 2 * t);
            }
            double dx = 0, dy = 0, dz = 0;
            for (int i = 0; i < StormSea.WaveCount; i++)
            {
                Vector4 wave = sea.GetWaveParameters(i);
                double k = 2 * Math.PI / wave.w, amplitude = wave.z / k;
                double phase = k * (wave.x * x + wave.y * z) - Math.Sqrt(9.81 * k) * time;
                dx += wave.x * amplitude * Math.Cos(phase);
                dy += amplitude * Math.Sin(phase);
                dz += wave.y * amplitude * Math.Cos(phase);
            }
            return new Vector3((float)(x + dx * scale), (float)(sea.transform.position.y + dy * scale), (float)(z + dz * scale));
        }

        [TestCase(0f, 0f, 0f)]
        [TestCase(17.2f, -91.3f, 3.7f)]
        [TestCase(-40f, 120f, 19f)]
        [TestCase(6.5f, 1.2f, 7f)]
        [TestCase(13f, 0f, 23f)]
        [TestCase(19.99f, 0f, 51f)]
        [TestCase(20.01f, 0f, 119f)]
        public void WorldHeightMatchesIndependentGerstnerReference(float x, float z, float time)
        {
            sea.transform.position = Vector3.up * 0.35f;
            sea.intensity = 0.8f;
            sea.calmCenter = new GameObject("Calm center").transform;
            sea.calmCenter.SetParent(sea.transform, false);
            sea.calmRadius = StormSea.CalmInnerRadius;
            sea.calmOuterRadius = StormSea.CalmOuterRadius;
            sea.ApplySettings();
            double px = x, pz = z;
            for (int i = 0; i < 60; i++)
            {
                Vector3 p = ReferenceSurface(px, pz, time);
                px += x - p.x; pz += z - p.z;
            }
            Assert.That(StormSea.SampleHeight(new Vector3(x, 0f, z), time),
                Is.EqualTo(ReferenceSurface(px, pz, time).y).Within(0.0001f));
        }

        [Test]
        public void HeightChangesWithTimeAndCalmCoreRetainsRollingSwell()
        {
            Vector2 point = new Vector2(3f, 7f);
            float min = float.PositiveInfinity, max = float.NegativeInfinity;
            var center = new GameObject("Moving calm center").transform;
            center.SetParent(sea.transform, false);
            center.position = new Vector3(point.x, 0f, point.y);
            for (int i = 0; i < 120; i++)
            {
                float t = i * 0.15f;
                sea.calmCenter = null;
                sea.EvaluateSurface(point, t, out Vector3 rough, out _, out _);
                sea.calmCenter = center;
                sea.EvaluateSurface(point, t, out Vector3 calm, out _, out _);
                Assert.That(calm.y, Is.EqualTo(rough.y * StormSea.CalmAmplitude).Within(1e-6f));
                Assert.That(Mathf.Abs(calm.y), Is.LessThanOrEqualTo(Mathf.Abs(rough.y) * 0.3f + 1e-6f));
                float sample = StormSea.SampleHeight(center.position, t);
                min = Mathf.Min(min, sample); max = Mathf.Max(max, sample);
            }
            Assert.That(max - min, Is.GreaterThan(0.1f));
        }

        [TestCase(1f)]
        [TestCase(6.8f)]
        [TestCase(13f)]
        [TestCase(19.99f)]
        [TestCase(20.01f)]
        [TestCase(12f)]
        public void AnalyticNormalMatchesWorldHeightGradientIncludingCalmFalloff(float x)
        {
            var center = new GameObject("Calm center").transform;
            center.SetParent(sea.transform, false);
            sea.calmCenter = center;
            Vector3 p = new Vector3(x, 0f, 1.3f);
            const float e = 0.005f, t = 4.1f;
            float dx = (StormSea.SampleHeight(p + Vector3.right * e, t) - StormSea.SampleHeight(p - Vector3.right * e, t)) / (2f * e);
            float dz = (StormSea.SampleHeight(p + Vector3.forward * e, t) - StormSea.SampleHeight(p - Vector3.forward * e, t)) / (2f * e);
            Assert.That(Vector3.Distance(StormSea.SampleNormal(p, t), new Vector3(-dx, 1f, -dz).normalized), Is.LessThan(0.003f));
        }

        [Test]
        public void MaterialSpectrumAndMovingCalmGlobalsExactlyMatchCpu()
        {
            var center = new GameObject("Moving center").transform;
            center.SetParent(sea.transform, false);
            sea.calmCenter = center;
            sea.calmRadius = 4f;
            sea.intensity = 0.8f;
            StormSea.TimeOverride = 12f;
            for (int frame = 0; frame < 2; frame++)
            {
                center.position = new Vector3(3f + frame * 30f, 2f, -10f);
                sea.ApplySettings();
                for (int i = 0; i < StormSea.WaveCount; i++)
                {
                    Vector4 wave = sea.GetWaveParameters(i);
                    Assert.That(material.GetVector("_StormSeaWave" + i), Is.EqualTo(wave));
                    Assert.That(new Vector2(wave.x, wave.y).magnitude, Is.EqualTo(1f).Within(1e-6f));
                    Assert.That(wave.w, Is.InRange(6f, 60f));
                }
                Assert.That(material.GetFloat("_StormSeaIntensity"), Is.EqualTo(sea.intensity));
                Assert.That(Shader.GetGlobalVector("_StormSeaCalm"), Is.EqualTo(new Vector4(center.position.x, center.position.z, 4f, StormSea.CalmAmplitude)));
                Assert.That(Shader.GetGlobalFloat("_StormSeaCalmOuterRadius"), Is.EqualTo(sea.calmOuterRadius));
                Assert.That(Shader.GetGlobalFloat("_StormSeaTime"), Is.EqualTo(12f));
            }
        }

        [TestCase(0f)]
        [TestCase(5.999f)]
        [TestCase(6.001f)]
        [TestCase(13f)]
        [TestCase(19.999f)]
        [TestCase(20.001f)]
        [TestCase(60f)]
        public void UploadedCalmFactorMatchesCpuDisplacementAndAnalyticTangents(float radius)
        {
            var center = new GameObject("Boat calm center").transform;
            center.SetParent(sea.transform, false);
            sea.calmCenter = center;
            sea.intensity = 1.2f;
            foreach (Vector3 location in new[] { Vector3.zero, new Vector3(31f, 2f, -83f) })
            {
                center.position = location;
                sea.ApplySettings();
                Vector4 calm = Shader.GetGlobalVector("_StormSeaCalm");
                float outer = Shader.GetGlobalFloat("_StormSeaCalmOuterRadius");
                Vector2 point = new Vector2(location.x + radius * 0.6f, location.z + radius * 0.8f);
                float distance = Vector2.Distance(point, new Vector2(calm.x, calm.y));
                float t = Mathf.Clamp01((distance - calm.z) / Mathf.Max(0.001f, outer - calm.z));
                float factor = Mathf.Lerp(calm.w, 1f, t * t * (3f - 2f * t));
                sea.EvaluateSurface(point, 17f, out Vector3 sheltered, out Vector3 dx, out Vector3 dz);
                sea.calmCenter = null;
                sea.EvaluateSurface(point, 17f, out Vector3 rough, out _, out _);
                Vector3 rest = new Vector3(point.x, sea.transform.position.y, point.y);
                Assert.That(Vector3.Distance(sheltered - rest, (rough - rest) * factor), Is.LessThan(0.00002f),
                    "The uploaded factor must attenuate horizontal AND vertical displacement.");
                sea.calmCenter = center;
                const float e = 0.01f;
                Vector3 refX = (ReferenceSurface(point.x + e, point.y, 17f) - ReferenceSurface(point.x - e, point.y, 17f)) / (2f * e);
                Vector3 refZ = (ReferenceSurface(point.x, point.y + e, 17f) - ReferenceSurface(point.x, point.y - e, 17f)) / (2f * e);
                Assert.That(Vector3.Distance(dx, refX), Is.LessThan(0.001f));
                Assert.That(Vector3.Distance(dz, refZ), Is.LessThan(0.001f));
            }
        }

        [Test]
        public void ShelterIsDisabledWithoutBoatOrAfterSeaIsDisabled()
        {
            var center = new GameObject("Boat calm center").transform;
            center.SetParent(sea.transform, false);
            sea.calmCenter = center;
            sea.ApplySettings();
            sea.calmCenter = null;
            sea.ApplySettings();
            Assert.That(Shader.GetGlobalVector("_StormSeaCalm").z, Is.Zero);
            sea.EvaluateSurface(Vector2.zero, 3f, out Vector3 unsheltered, out _, out _);
            Assert.That(unsheltered.y, Is.EqualTo(ReferenceSurface(0, 0, 3).y).Within(0.00001f));
            sea.enabled = false;
            Assert.That(Shader.GetGlobalVector("_StormSeaCalm"), Is.EqualTo(Vector4.zero));
            Assert.That(Shader.GetGlobalFloat("_StormSeaCalmOuterRadius"), Is.Zero);
        }
    }
}
