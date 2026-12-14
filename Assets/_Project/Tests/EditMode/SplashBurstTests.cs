using EyesOnTheLight.Flow;
using EyesOnTheLight.Boat;
using NUnit.Framework;
using UnityEngine;

namespace EyesOnTheLight.Tests
{
    public sealed class SplashBurstTests
    {
        [Test]
        public void BoatSprayGainIsZeroAtRestScalesWithSpeedAndMutesDuringDialogue()
        {
            var root = GameObject.CreatePrimitive(PrimitiveType.Quad);
            var material = new Material(Shader.Find("EyesOnTheLight/VertexColorSpray"));
            try
            {
                material.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.75f));
                var renderer = root.GetComponent<Renderer>(); renderer.sharedMaterial = material;
                var progress = root.AddComponent<BoatProgress>();
                var burst = root.AddComponent<SplashBurst>(); burst.progress = progress;
                var block = new MaterialPropertyBlock();
                burst.ShowPeak(); renderer.GetPropertyBlock(block);
                Assert.That(block.GetColor("_BaseColor").a, Is.Zero);
                progress.Step(0.5f, 1f); burst.ShowPeak(); renderer.GetPropertyBlock(block);
                float slow = block.GetColor("_BaseColor").a;
                Assert.That(slow, Is.GreaterThan(0f));
                progress.Step(3f, 1f); burst.ShowPeak(); renderer.GetPropertyBlock(block);
                Assert.That(block.GetColor("_BaseColor").a, Is.GreaterThan(slow));
                progress.Model.Paused = true; burst.Step(10f); renderer.GetPropertyBlock(block);
                Assert.That(block.GetColor("_BaseColor").a, Is.Zero);
                progress.Model.Paused = false; progress.Model.BeginCoast(); progress.Step(2.02f);
                burst.ShowPeak(); renderer.GetPropertyBlock(block);
                Assert.That(block.GetColor("_BaseColor").a, Is.Zero);
                Assert.That(material.GetColor("_BaseColor").a, Is.EqualTo(0.75f));
            }
            finally { Object.DestroyImmediate(root); Object.DestroyImmediate(material); }
        }

        [Test]
        public void BurstGrowsFallsFadesPausesAndRepeatsWithoutChangingSharedMaterial()
        {
            var root = GameObject.CreatePrimitive(PrimitiveType.Quad);
            var material = new Material(Shader.Find("EyesOnTheLight/VertexColorSpray"));
            try
            {
                material.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.75f));
                var renderer = root.GetComponent<Renderer>();
                renderer.sharedMaterial = material;
                root.transform.localPosition = new Vector3(1.7f, 0.04f, 3.9f);
                root.transform.localScale = Vector3.one * 1.75f;
                Vector3 rest = root.transform.localPosition;
                var burst = root.AddComponent<SplashBurst>();
                var block = new MaterialPropertyBlock();
                burst.Step(0f);
                Assert.That(root.transform.localScale.x, Is.EqualTo(0.7f).Within(0.001f));
                burst.Step(burst.growDuration);
                renderer.GetPropertyBlock(block);
                Assert.That(root.transform.localScale.x, Is.EqualTo(1.75f).Within(0.001f));
                Assert.That(root.transform.localPosition.y, Is.EqualTo(rest.y + burst.rise).Within(0.001f));
                Assert.That(block.GetColor("_BaseColor").a, Is.EqualTo(0.75f).Within(0.001f));
                burst.Step(burst.fadeDuration / 2f);
                renderer.GetPropertyBlock(block);
                Assert.That(root.transform.localScale.x, Is.LessThan(1.75f));
                Assert.That(root.transform.localPosition.y, Is.LessThan(rest.y + burst.rise));
                Assert.That(block.GetColor("_BaseColor").a, Is.InRange(0.01f, 0.3f));
                burst.Step(burst.fadeDuration / 2f + 0.05f);
                renderer.GetPropertyBlock(block);
                Assert.That(block.GetColor("_BaseColor").a, Is.Zero);
                burst.Step(burst.period - burst.growDuration - burst.fadeDuration - 0.05f + burst.growDuration);
                renderer.GetPropertyBlock(block);
                Assert.That(block.GetColor("_BaseColor").a, Is.EqualTo(0.75f).Within(0.001f));
                Assert.That(renderer.sharedMaterial, Is.SameAs(material));
                Assert.That(material.GetColor("_BaseColor").a, Is.EqualTo(0.75f));
                burst.Restore();
                Assert.That(root.transform.localPosition, Is.EqualTo(rest));
                Assert.That(root.transform.localScale, Is.EqualTo(Vector3.one * 1.75f));
                renderer.GetPropertyBlock(block);
                Assert.That(block.isEmpty, Is.True);
            }
            finally { Object.DestroyImmediate(root); Object.DestroyImmediate(material); }
        }
    }
}
