using System;
using EyesOnTheLight.Boat;
using EyesOnTheLight.Flow;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace EyesOnTheLight.EditorTools
{
    public static partial class SceneBuilder
    {
        public static readonly Vector3 BoatStartPosition = new Vector3(0f, 0f, -100f);
        public const float BoatLakeMargin = 30f;

        private static void ValidateBoatLakeRoute(Vector3 start)
        {
            // Read the imported mesh's transformed bounds, rather than assuming a 500 m plane.
            // Water_Storm_Boat currently measures approximately +/-250.18 m on X/Z.
            Bounds lake = WorldMeshBounds(GameObject.Find("Water (" + WaterModels[1] + ")"));
            float end = start.z + BoatSpeedModel.DefaultRouteLength;
            float furthest = end + BoatSpeedModel.MaximumCoastDistance + LightRevealModel.StartDistance;
            if (start.x - 6f < lake.min.x + BoatLakeMargin || start.x + 6f > lake.max.x - BoatLakeMargin
                || start.z - 6f < lake.min.z + BoatLakeMargin || furthest > lake.max.z - BoatLakeMargin)
                throw new InvalidOperationException("S1 travel/reveal must stay at least 30 m inside the measured lake: " + lake);
        }

        private static void ConfigureBoatFollowers(Transform boat, Rig rig, WeatherController weather, Subtitle subtitles)
        {
            // Subtitle smooths world position; carrying its owner prevents that smoothing
            // from lagging behind the boat. Story panels follow the head after BoatTravel.
            subtitles.transform.SetParent(boat, false);
            subtitles.Configure(rig.head);
            weather.transform.SetParent(boat, false);
            if (weather.rain != null) weather.rain.transform.SetParent(boat, false);
            var lightning = UnityEngine.Object.FindAnyObjectByType<StormLightning>();
            if (lightning != null)
            {
                // Also translate the saved, pre-flash bolt so snapshots frame the new start.
                lightning.transform.SetParent(boat, false);
                lightning.observer = rig.head;
            }
        }

        private static void CreateBoatSpeedEffects(Transform boat, BoatProgress progress)
        {
            var effects = boat.gameObject.AddComponent<BoatSpeedEffects>();
            effects.progress = progress;
            var foam = Material("S1 Speed Foam", "Universal Render Pipeline/Particles/Unlit", Color.white);
            foam.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(GeneratedFolder + "/Halo Far Gradient.asset"));
            foam.SetFloat("_Surface", 1f);
            foam.SetFloat("_Blend", 0f);
            foam.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            foam.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            foam.SetFloat("_ZWrite", 0f);
            foam.SetOverrideTag("RenderType", "Transparent");
            foam.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            foam.renderQueue = (int)RenderQueue.Transparent;
            effects.bow = CreateBoatFoam("Bow Speed Spray", boat, new Vector3(0f, 0.06f, 5.2f),
                new Vector3(0.8f, 0.05f, 0.25f), foam, true);
            effects.port = CreateBoatFoam("Port Foam Trail", boat, new Vector3(-1.8f, 0.04f, -0.3f),
                new Vector3(0.12f, 0.02f, 2.8f), foam, false);
            effects.starboard = CreateBoatFoam("Starboard Foam Trail", boat, new Vector3(1.8f, 0.04f, -0.3f),
                new Vector3(0.12f, 0.02f, 2.8f), foam, false);
            effects.rush = GameAudio.Source(effects.bow.gameObject, GameAudio.Clip("wind_gust"), true, 0f, true);
            // The listener sits ~9 m aft of the bow; retain the intended gain there.
            effects.rush.minDistance = 12f;
            effects.Apply();
        }

        private static ParticleSystem CreateBoatFoam(string name, Transform boat, Vector3 position,
            Vector3 size, Material material, bool spray)
        {
            var root = Child(name, boat, position);
            root.transform.localRotation = Quaternion.Euler(spray ? -18f : 0f, 180f, 0f);
            var particles = root.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.loop = true; main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            // Do not inherit the boat's forward velocity: foam must remain in its wake.
            var inherit = particles.inheritVelocity; inherit.enabled = false;
            main.startLifetime = spray ? 0.65f : 0.8f;
            main.startSize = spray ? 0.18f : 0.27f;
            main.startColor = new Color(0.9f, 0.96f, 1f, 0.75f);
            main.startSpeed = 0f; main.gravityModifier = spray ? 0.12f : 0f;
            main.maxParticles = spray ? 100 : 60;
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Box; shape.scale = size;
            var emission = particles.emission; emission.rateOverTime = 0f;
            var fade = particles.colorOverLifetime; fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.8f, 0.12f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            var shrink = particles.sizeOverLifetime; shrink.enabled = true;
            shrink.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
            var renderer = particles.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = spray ? ParticleSystemRenderMode.Billboard : ParticleSystemRenderMode.HorizontalBillboard;
            renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
            return particles;
        }
    }
}
