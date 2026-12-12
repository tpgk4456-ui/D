using EyesOnTheLight.Boat;
using EyesOnTheLight.Flow;
using EyesOnTheLight.Story;
using NUnit.Framework;
using UnityEngine;

namespace EyesOnTheLight.Tests
{
    public sealed class StormLightningComponentTests
    {
        [Test]
        public void JesusLinesFreezeClockCancelCurrentStrikeAndResumeAfterwards()
        {
            var root = new GameObject("Ambient test");
            var ambient = RenderSettings.ambientLight;
            try
            {
                var flash = root.AddComponent<StormLightning>();
                flash.dialogue = root.AddComponent<DialogueBox>();
                flash.directionalLight = root.AddComponent<Light>();
                flash.Initialize();
                flash.ShowFlash();
                Assert.That(flash.Flashing, Is.True);
                float remaining = flash.Model.Remaining;
                // Exercise DialogueBox.State without constructing any UI or invoking story callbacks.
                var data = DialogueDatabase.Parse("{\"speakers\":{\"jesus\":{\"name\":\"Jesus\",\"color\":\"#FFFFFF\"}},\"lines\":[{\"id\":\"Jesus\",\"speaker\":\"jesus\",\"text\":\"It is I.\",\"mode\":\"dialogue\"}],\"hints\":[]}");
                flash.dialogue.State.PlaySequence(new[] { data.GetLine("Jesus") });
                flash.Step(100f);
                Assert.That(flash.IsSuppressed, Is.True);
                Assert.That(flash.Flashing, Is.False);
                Assert.That(flash.Model.Remaining, Is.EqualTo(remaining));
                Assert.That(RenderSettings.ambientLight, Is.EqualTo(ambient));
                flash.ShowFlash();
                Assert.That(flash.Flashing, Is.False, "Snapshot/manual peak must also respect Scripture");
                flash.dialogue.State.Cancel();
                flash.Step(remaining);
                Assert.That(flash.Flashing, Is.True);
            }
            finally { root.GetComponent<StormLightning>().ClearFlash(); Object.DestroyImmediate(root); RenderSettings.ambientLight = ambient; }
        }

        [Test]
        public void ReduceFlashingHalvesEnvironmentBoostAndCalmRestoresLights()
        {
            var root = new GameObject("Ambient test");
            var ambient = RenderSettings.ambientLight;
            bool reduced = StormAccessibility.ReduceFlashing;
            try
            {
                var flash = root.AddComponent<StormLightning>();
                var sun = root.AddComponent<Light>();
                flash.directionalLight = sun;
                flash.weather = root.AddComponent<WeatherController>();
                flash.weather.Configure(null, null, sun);
                flash.weather.SetStorm();
                StormAccessibility.ReduceFlashing = false;
                flash.ShowFlash();
                float gain = sun.intensity - 0.25f;
                Assert.That(RenderSettings.ambientLight.r, Is.LessThanOrEqualTo(ambient.r * 2.5f + 0.00001f));
                flash.ClearFlash();
                StormAccessibility.ReduceFlashing = true;
                flash.ShowFlash();
                Assert.That(sun.intensity - 0.25f, Is.EqualTo(gain * 0.5f).Within(0.00001f));
                flash.Step(0.4f);
                Assert.That(flash.Flashing, Is.False, "No re-strike in reduced mode");
                flash.ShowFlash();
                flash.weather.SetCalm();
                flash.Step(100f);
                Assert.That(flash.Flashing, Is.False);
                Assert.That(sun.intensity, Is.EqualTo(flash.weather.calmLightIntensity));
                Assert.That(RenderSettings.ambientLight, Is.EqualTo(ambient));
            }
            finally
            {
                root.GetComponent<StormLightning>().ClearFlash(); Object.DestroyImmediate(root); RenderSettings.ambientLight = ambient;
                StormAccessibility.ReduceFlashing = reduced;
            }
        }

        [Test]
        public void LightRevealAndChoiceSuppressAmbientLightningUntilSceneEnds()
        {
            var root = new GameObject("Ambient test");
            var manager = new GameObject("XR Interaction Manager");
            try
            {
                manager.AddComponent<UnityEngine.XR.Interaction.Toolkit.XRInteractionManager>();
                var flash = root.AddComponent<StormLightning>();
                flash.storm = root.AddComponent<StormEvents>();
                flash.storm.Init(null, root.transform);
                flash.storm.StoryControlled = true;
                flash.storm.timeout = 0f;
                flash.Initialize();
                float remaining = flash.Model.Remaining;
                flash.ShowFlash();
                flash.storm.Step(0.01f);
                flash.Step(10f);
                Assert.That(flash.Flashing, Is.False);
                Assert.That(flash.Model.Remaining, Is.EqualTo(remaining));
                flash.storm.AllowLightSelection(); flash.storm.ChooseLight(); flash.Step(100f);
                Assert.That(flash.Flashing, Is.False);
                Assert.That(flash.Model.Remaining, Is.EqualTo(remaining));
            }
            finally { root.GetComponent<StormLightning>().ClearFlash(); Object.DestroyImmediate(root); Object.DestroyImmediate(manager); }
        }
    }
}
