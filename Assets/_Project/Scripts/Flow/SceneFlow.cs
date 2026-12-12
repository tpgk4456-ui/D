using System;
using System.Collections;
using EyesOnTheLight.Obstacles;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace EyesOnTheLight.Flow
{
    public class SceneFlow : MonoBehaviour
    {
        public static SceneFlow Instance { get; private set; }
        [Min(0f)] public float fadeDuration = 0.6f;
        public bool IsTransitioning => state.IsTransitioning;
        public float FadeAlpha => alpha;
        public bool FadeVisible => fadeObject != null && fadeObject.activeInHierarchy;
        private readonly SceneTransitionState state = new SceneTransitionState();
        private GameObject fadeObject;
        private Material fadeMaterial;
        private float alpha;

        public static SceneFlow EnsureInstance()
        {
            if (Instance == null) new GameObject("Scene Flow").AddComponent<SceneFlow>();
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            transform.SetParent(null);
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded += HandleSceneLoaded;
            if (SceneManager.GetActiveScene().name == SceneNames.S1_Boat) RunStats.Reset();
        }

        public void Configure(float duration = 0.6f) => fadeDuration = Mathf.Max(0f, duration);

        public void GoTo(string scene)
        {
            if (IsTransitioning) return;
            if (!SceneNames.IsValid(scene)) throw new ArgumentException("Unknown scene name.", nameof(scene));
            if (!Application.CanStreamedLevelBeLoaded(scene))
                throw new InvalidOperationException("Add " + scene + " to the build scene list before transitioning.");
            if (state.TryBegin(scene)) StartCoroutine(Transition(scene));
        }

        private IEnumerator Transition(string scene)
        {
            try
            {
                TryAttachFade(Camera.main);
                AsyncOperation loading = SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
                if (loading == null) throw new InvalidOperationException("Could not load " + scene);
                loading.allowSceneActivation = false;
                yield return FadeTo(1f);
                while (loading.progress < 0.9f) yield return null;
                // The old camera will be destroyed; preserve the blackout until the new camera exists.
                if (fadeObject != null) fadeObject.transform.SetParent(transform, true);
                loading.allowSceneActivation = true;
                yield return loading;
                while (Camera.main == null) yield return null;
                TryAttachFade(Camera.main);
                yield return FadeTo(0f);
            }
            finally { state.Complete(); }
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == SceneNames.S1_Boat) RunStats.Reset();
            // Direct loads (including returning to S0) must not inherit a previous blackout.
            // Transition() owns alpha while a real transition is in flight.
            if (!IsTransitioning) SetAlpha(0f);
            // Exceptions escaping a sceneLoaded subscriber also prevent later subscribers running.
            // Keep each setup step independent, including when a renderer/driver fails in a player.
            TryAttachFade(Camera.main);
            SetupStep("desktop rig", () => DesktopMode.Attach(scene));
            SetupStep("title", () =>
            {
                foreach (GameObject root in scene.GetRootGameObjects())
                    foreach (TitleMenu title in root.GetComponentsInChildren<TitleMenu>(true))
                        title.PrepareForSceneLoad();
            });
        }

        private static void SetupStep(string name, Action setup)
        {
            try { setup(); }
            catch (Exception exception) { Debug.LogWarning("Scene setup continued after " + name + " failed: " + exception.Message); }
        }

        private void TryAttachFade(Camera camera) => SetupStep("fade", () => AttachFade(camera));

        private IEnumerator FadeTo(float target)
        {
            float start = alpha;
            float elapsed = 0f;
            float duration = DebugSceneControls.FastTransitions ? 0.01f : fadeDuration;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                SetAlpha(Mathf.Lerp(start, target, Mathf.Clamp01(elapsed / duration)));
                yield return null;
            }
            SetAlpha(target);
        }

        protected virtual void AttachFade(Camera camera)
        {
            if (camera == null) return;
            if (fadeObject == null)
            {
                if (fadeMaterial == null) fadeMaterial = RuntimeMaterials.Fade("VR Fade", 5000);
                if (fadeMaterial == null) return; // Continue the transition without its optional fade.
                fadeObject = GameObject.CreatePrimitive(PrimitiveType.Quad);
                fadeObject.name = "VR Camera Fade";
                Collider collider = fadeObject.GetComponent<Collider>();
                collider.enabled = false;
                Destroy(collider);
                Renderer renderer = fadeObject.GetComponent<Renderer>();
                renderer.sharedMaterial = fadeMaterial;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
            fadeObject.transform.SetParent(camera.transform, false);
            for (int layer = 0; layer < 32; layer++)
                if ((camera.cullingMask & (1 << layer)) != 0) { fadeObject.layer = layer; break; }
            // URP Unlit depth-tests normally. Place just beyond the near plane so scene geometry
            // cannot cover the fade, while retaining a stereo-rendered mesh in both eyes.
            float distance = Mathf.Max(0.01f, camera.nearClipPlane) + 0.001f;
            fadeObject.transform.localPosition = Vector3.forward * distance;
            fadeObject.transform.localRotation = Quaternion.identity;
            fadeObject.transform.localScale = Vector3.one * Mathf.Max(4f, distance * 40f);
            SetAlpha(alpha);
        }

        private void SetAlpha(float value)
        {
            alpha = value;
            if (fadeMaterial != null) fadeMaterial.SetColor("_BaseColor", new Color(0f, 0f, 0f, alpha));
            if (fadeObject != null) fadeObject.SetActive(alpha > 0f);
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            Instance = null;
            if (fadeObject != null) Destroy(fadeObject);
            if (fadeMaterial != null) Destroy(fadeMaterial);
        }
    }
}
