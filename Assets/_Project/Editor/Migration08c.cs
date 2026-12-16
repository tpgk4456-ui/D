using System;
using System.IO;
using System.Linq;
using EyesOnTheLight.Boat;
using EyesOnTheLight.Flow;
using EyesOnTheLight.Scenery;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace EyesOnTheLight.EditorTools
{
    /// <summary>Targeted, repeatable upgrade of saved S1/S2 only. Never invokes SceneBuilder.</summary>
    public static class Migration08c
    {
        private const string Generated = "Assets/_Project/Generated/";
        [Serializable] private sealed class WaveData
        {
            public Vector3[] vertices;
            public Vector2[] uv;
            public Color[] colors;
            public int[] triangles;
            public int segments, ringSize, bodyVertexCount;
            public float judgedLength;
        }
        // Authored by .orchestra/build_08c_waves_v3.py; the decorative swell shares the hazard style.
        private static readonly string[] WaveNames = { "Storm Side Wave", "Storm Wave Wall", "Storm Decorative Wave" };
        // Fix 08c-r2 changes only existing mesh assets. Accepted sky, sea, rain,
        // lens, scene edits and artist material overrides are left intact.
        [MenuItem("Eyes on the Light/Migrations/08c Wave Mesh Fix Only")]
        public static void RunWaves()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("08c requires Edit mode.");
            AssetDatabase.Refresh();
            foreach (string wave in WaveNames) ImportWave(wave);
            AssetDatabase.SaveAssets();
            Debug.Log("MIGRATION_08c_WAVES_COMPLETE");
        }
        [MenuItem("Eyes on the Light/Migrations/08c Storm Look")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("08c requires Edit mode.");
            // Never discard the user's unsaved scene work during a batch migration.
            for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
                if (UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("Save open scene edits before Migration08c.Run.");
            var setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                AssetDatabase.Refresh();
                foreach (string waveName in WaveNames) ImportWave(waveName);
                var waveMaterial = Require<Material>(Generated + "Storm Wave.mat");
                StyleWater(waveMaterial);
                Material lensMaterial = Material("Storm08c/Storm Lens", "EyesOnTheLight/StormLens");
                Material rainMaterial = Material("Storm08c/Storm Rain", "EyesOnTheLight/StormRain");
                InstallRenderer("Assets/Settings/PC_Renderer.asset", lensMaterial);
                InstallRenderer("Assets/Settings/Mobile_Renderer.asset", lensMaterial);
                foreach (string name in new[] { "S1_Boat", "S2_WalkOnWater" })
                {
                    var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/" + name + ".unity", OpenSceneMode.Single);
                    T Find<T>() where T : Component => scene.GetRootGameObjects()
                        .SelectMany(r => r.GetComponentsInChildren<T>(true)).Single();
                    var camera = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Camera>(true))
                        .Single(c => c.CompareTag("MainCamera"));
                    var weather = Find<WeatherController>();
                    var sea = Find<StormSea>();
                    var lightning = Find<StormLightning>();
                    if (weather.rain == null || weather.directionalLight == null || sea.GetComponent<Renderer>() == null)
                        throw new InvalidOperationException(name + " is missing storm scene references.");
                    StyleWater(sea.GetComponent<Renderer>().sharedMaterial);
                    // Create private S1/S2 assets; do not alter the Idyllic sky material shared with other scenes.
                    Material sky = Material("Storm08c/" + name + " Typhoon Sky", "EyesOnTheLight/TyphoonSky");
                    sky.SetFloat("_Exposure", 1f);
                    sky.SetColor("_BaseColor", new Color(0.018f, 0.025f, 0.037f));
                    EditorUtility.SetDirty(sky);
                    RenderSettings.skybox = sky;
                    RenderSettings.ambientMode = AmbientMode.Flat;
                    RenderSettings.ambientLight = new Color(0.045f, 0.06f, 0.08f);
                    RenderSettings.fog = true;
                    RenderSettings.fogMode = FogMode.ExponentialSquared;
                    RenderSettings.fogDensity = 0.009f;
                    RenderSettings.fogColor = new Color(0.022f, 0.03f, 0.043f);
                    if (lightning.fallbackSky != null)
                    {
                        lightning.fallbackSky.sharedMaterial = sky;
                        lightning.fallbackSky.enabled = false; // Skybox covers all directions without a mesh seam.
                    }
                    weather.stormLightIntensity = 0.18f;
                    weather.directionalLight.intensity = 0.18f;
                    var lens = GetOrAdd<StormLens>(camera.gameObject);
                    lens.targetCamera = camera; lens.weather = weather;
                    // Leave the artist's switch/strength overrides intact on subsequent runs.
                    var speed = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<BoatSpeedEffects>(true)).SingleOrDefault();
                    if (name == "S1_Boat" && speed == null) throw new InvalidOperationException("S1 BoatSpeedEffects is missing.");
                    lens.boat = speed;
                    if (speed != null) speed.lens = lens;
                    ConfigureRain(weather, camera.transform, rainMaterial);
                    foreach (var wave in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<StormWave>(true)))
                        wave.ApplySurface();
                    foreach (var target in new Object[] { weather, weather.directionalLight, lens, speed,
                        lightning.fallbackSky, weather.rain, weather.rain.transform,
                        weather.rain.GetComponent<ParticleSystemRenderer>(), weather.stormRain,
                        weather.stormRain.splashes, weather.stormRain.splashes.transform,
                        weather.stormRain.splashes.GetComponent<ParticleSystemRenderer>() })
                    {
                        if (target == null) continue;
                        EditorUtility.SetDirty(target);
                        PrefabUtility.RecordPrefabInstancePropertyModifications(target);
                    }
                    EditorSceneManager.MarkSceneDirty(scene);
                    if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save " + name);
                }
                AssetDatabase.SaveAssets();
                Debug.Log("MIGRATION_08c_COMPLETE");
            }
            finally
            {
                // Batch mode starts with an unsaved empty scene, which cannot be restored by path.
                if (setup.Length > 0 && setup.All(x => !string.IsNullOrEmpty(x.path))) EditorSceneManager.RestoreSceneManagerSetup(setup);
                else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }
        // Unity's missing-component placeholder is not C# null, so ?? must not be used here.
        private static T GetOrAdd<T>(GameObject target) where T : Component =>
            target.TryGetComponent(out T found) ? found : target.AddComponent<T>();
        private static T Require<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path)
            ?? throw new InvalidOperationException("Missing 08c asset: " + path);
        private static Material Material(string name, string shaderName)
        {
            var shader = Shader.Find(shaderName) ?? throw new InvalidOperationException("Missing shader " + shaderName);
            string path = Generated + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null) { material = new Material(shader); AssetDatabase.CreateAsset(material, path); }
            else if (material.shader != shader) material.shader = shader;
            return material;
        }
        private static void StyleWater(Material material)
        {
            if (material == null) throw new InvalidOperationException("Missing storm water material.");
            material.SetColor("_DeepColor", new Color(0.008f, 0.023f, 0.035f));
            material.SetColor("_CrestColor", new Color(0.025f, 0.082f, 0.095f));
            material.SetColor("_FoamColor", new Color(0.65f, 0.73f, 0.74f));
            material.SetFloat("_DetailStrength", 0f);
            if (material.HasProperty("_FoamAmount")) material.SetFloat("_FoamAmount", 1f);
            EditorUtility.SetDirty(material);
        }
        private static void ImportWave(string name)
        {
            var data = JsonUtility.FromJson<WaveData>(File.ReadAllText(Generated + "Storm08c/" + name + ".json"));
            if (data.vertices == null || data.triangles == null || data.triangles.Length % 3 != 0
                || data.triangles.Length / 3 >= 6000 || data.uv == null || data.colors == null
                || data.uv.Length != data.vertices.Length || data.colors.Length != data.vertices.Length
                || data.bodyVertexCount != data.vertices.Length
                || (data.segments + 1) * data.ringSize != data.vertices.Length
                || data.triangles.Any(i => i < 0 || i >= data.vertices.Length)
                || data.vertices.Any(v => float.IsNaN(v.sqrMagnitude) || float.IsInfinity(v.sqrMagnitude)))
                throw new InvalidOperationException("Invalid Blender wave data " + name);
            var saved = Require<Mesh>(Generated + name + ".asset");
            // Updating the existing object retains its GUID, every scene and ObstacleArt reference.
            saved.Clear(); saved.vertices = data.vertices; saved.uv = data.uv; saved.colors = data.colors;
            saved.triangles = data.triangles; saved.RecalculateNormals(); saved.RecalculateTangents(); saved.RecalculateBounds();
            EditorUtility.SetDirty(saved);
        }
        private static void InstallRenderer(string path, Material material)
        {
            var data = Require<UniversalRendererData>(path);
            var features = data.rendererFeatures.OfType<StormLensFeature>().ToArray();
            if (features.Length > 1) throw new InvalidOperationException("Duplicate StormLens features in " + path);
            var feature = features.SingleOrDefault();
            if (feature == null)
            {
                feature = ScriptableObject.CreateInstance<StormLensFeature>(); feature.name = "StormLens";
                feature.hideFlags = HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(feature, data); data.rendererFeatures.Add(feature);
            }
            // URP keeps local IDs beside the feature list for recovery after script reloads.
            var serialized = new SerializedObject(data);
            var map = serialized.FindProperty("m_RendererFeatureMap");
            if (map == null) throw new InvalidOperationException("URP renderer feature map is missing.");
            map.arraySize = data.rendererFeatures.Count;
            for (int i = 0; i < data.rendererFeatures.Count; i++)
            {
                if (data.rendererFeatures[i] == null || !AssetDatabase.TryGetGUIDAndLocalFileIdentifier(
                    data.rendererFeatures[i], out string guid, out long id))
                    throw new InvalidOperationException("Renderer has an unresolved feature: " + path);
                map.GetArrayElementAtIndex(i).longValue = id;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            feature.material = material; feature.SetActive(true); feature.Create();
            EditorUtility.SetDirty(feature); data.SetDirty(); EditorUtility.SetDirty(data);
        }
        private static void ConfigureRain(WeatherController weather, Transform head, Material material)
        {
            var drops = weather.rain;
            drops.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var rig = GetOrAdd<StormRainRig>(drops.gameObject);
            rig.observer = head; rig.drops = drops; weather.stormRain = rig;
            drops.transform.rotation = Quaternion.identity;
            var main = drops.main;
            main.loop = true; main.playOnAwake = true; main.prewarm = true;
            main.maxParticles = StormRainRig.DropBudget;
            main.startLifetime = 0.75f; main.startSpeed = 0f; main.startSize = new ParticleSystem.MinMaxCurve(0.018f, 0.035f);
            main.startColor = new Color(0.68f, 0.78f, 0.84f, 0.75f);
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            main.gravityModifier = 0f;
            var velocity = drops.velocityOverLifetime;
            velocity.enabled = true; velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = -5.5f; velocity.y = -23f; velocity.z = -2.5f;
            var shape = drops.shape; shape.enabled = true; shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(22f, 1f, 22f);
            var emission = drops.emission; emission.enabled = true; emission.rateOverTime = 1500f;
            weather.stormRainRate = 1500f;
            var renderer = drops.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material; renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 8f; renderer.velocityScale = 0.035f;
            renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
            Transform existing = drops.transform.Find("Near Sea Splashes 08c");
            GameObject go = existing != null ? existing.gameObject : new GameObject("Near Sea Splashes 08c");
            go.transform.SetParent(drops.transform, false);
            var splashes = GetOrAdd<ParticleSystem>(go);
            rig.splashes = splashes;
            splashes.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            main = splashes.main; main.loop = true; main.playOnAwake = true;
            main.maxParticles = StormRainRig.SplashBudget; main.startLifetime = new ParticleSystem.MinMaxCurve(0.12f, 0.28f);
            main.startSpeed = 0f; main.startSize = new ParticleSystem.MinMaxCurve(0.035f,0.09f);
            main.startColor = new Color(0.62f,0.73f,0.77f,0.6f);
            main.simulationSpace = ParticleSystemSimulationSpace.World; main.gravityModifier = 0.4f;
            emission = splashes.emission; emission.enabled = false;
            shape = splashes.shape; shape.enabled = false;
            renderer = splashes.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material; renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
            rig.Follow();
        }
    }
}
