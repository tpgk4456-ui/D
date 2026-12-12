using System;
using System.Collections;
using System.Globalization;
using System.IO;
using EyesOnTheLight.Shore;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EyesOnTheLight.Flow
{
    /// <summary>Opt-in development-player check, using the presented backbuffer and no simulated input.</summary>
    public sealed class PlayerSmokeRun : MonoBehaviour
    {
#if DEVELOPMENT_BUILD && !UNITY_EDITOR
        private bool smoke, titleSeen, failed;
        private float seconds;
        private double started;
        private Camera renderedCamera;
        private int renderedFrame = -1;
        private string presentationFailure = "Main camera has not rendered";
        private bool presentationReady;
#endif

        // Pure argument parsing also runs in the standalone regression suite.
        public static bool TryReadOptions(string[] args, out bool smoke, out float seconds)
        {
            smoke = args != null && Array.IndexOf(args, "-smoketest") >= 0;
            seconds = smoke ? 20f : 0f;
            int index = args == null ? -1 : Array.IndexOf(args, "-autoquit");
            if (index >= 0)
            {
                if (index + 1 >= args.Length || !float.TryParse(args[index + 1], NumberStyles.Float,
                    CultureInfo.InvariantCulture, out float value) || float.IsNaN(value) || float.IsInfinity(value)
                    || value <= 0f || value > 3600f) return false;
                seconds = value;
            }
            return smoke || seconds > 0f;
        }

#if DEVELOPMENT_BUILD && !UNITY_EDITOR
        // Keep every player lifecycle callback out of release builds and editor test sessions.
        // The pure validation helpers below remain available to regression tests.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            if (Application.isEditor) return;
            string[] args = Environment.GetCommandLineArgs();
            if (!TryReadOptions(args, out bool smoke, out float seconds)) return;
            var host = new GameObject("Player Smoke Run");
            DontDestroyOnLoad(host);
            var runner = host.AddComponent<PlayerSmokeRun>();
            runner.smoke = smoke;
            runner.seconds = seconds;
            runner.started = Time.realtimeSinceStartupAsDouble;
            Application.runInBackground = true;
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += SceneLoaded;
            Application.logMessageReceived += Logged;
            RenderPipelineManager.endCameraRendering += CameraRendered;
        }

        private IEnumerator Start()
        {
            if (smoke && SceneManager.GetActiveScene().name != SceneNames.S0_Lakeshore)
                yield return SceneManager.LoadSceneAsync(SceneNames.S0_Lakeshore);
            bool sampled = false;
            var endOfFrame = new WaitForEndOfFrame();
            while (true)
            {
                // ReadPixels must observe the actual presented frame, after URP and UI rendering.
                // Never render a substitute camera/RT or change Screen settings to make smoke pass.
                if (smoke) yield return endOfFrame;
                else yield return null;
                double elapsed = Time.realtimeSinceStartupAsDouble - started;
                if (smoke && !sampled && elapsed >= 2f && CurrentFrameReady(out _))
                {
                    sampled = true;
                    titleSeen = ReadPresentedFrame(false);
                    if (titleSeen) Debug.Log("SMOKE_TITLE_VISIBLE");
                }
                if (elapsed < seconds) continue;
                if (smoke)
                {
                    bool ready = CurrentFrameReady(out string reason);
                    bool bright = ReadPresentedFrame(true);
                    failed |= !titleSeen || !ready || !bright;
                    if (!ready) Debug.Log("SMOKE_PRESENTATION_FAIL " + reason);
                }
                Debug.Log(failed ? "SMOKE_FAIL" : "SMOKE_PASS");
                enabled = false;
                Application.Quit(failed ? 1 : 0);
                yield break;
            }
        }

        private void SceneLoaded(Scene scene, LoadSceneMode mode) => Debug.Log("SMOKE_SCENE_LOADED " + scene.name);

        private void Logged(string message, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) failed = true;
        }

        private void CameraRendered(ScriptableRenderContext context, Camera camera)
        {
            if (!smoke || camera != Camera.main) return;
            renderedCamera = camera;
            renderedFrame = Time.frameCount;
            // Project with the live camera at render time, including its real pixel viewport.
            presentationReady = CheckTitlePresentation(camera, FindAnyObjectByType<TitleMenu>(),
                SceneFlow.Instance, out presentationFailure);
        }

        private bool CurrentFrameReady(out string reason)
        {
            reason = presentationFailure;
            if (renderedFrame != Time.frameCount || renderedCamera == null)
            { reason = "No main-camera backbuffer render this frame"; return false; }
            if (!presentationReady) return false;
            var shore = FindAnyObjectByType<ShoreSceneController>();
            if (shore == null || shore.HasBegun || shore.State.OarsLoaded != 0)
            { reason = "Title entered gameplay or restored cargo progress"; return false; }
            return true;
        }
#endif

        public static bool CheckTitlePresentation(Camera camera, TitleMenu title, SceneFlow flow, out string reason)
        {
            reason = "Title/main camera missing or not rendering to the screen";
            if (camera == null || !camera.isActiveAndEnabled || camera.targetTexture != null
                || camera.targetDisplay != 0 || title == null || !title.IsShowing) return false;
            reason = "Camera viewport does not match the live backbuffer";
            // pixelRect can be clipped to the backbuffer even for an oversized normalized viewport.
            if (camera.rect != new Rect(0f, 0f, 1f, 1f)) return false;
            Rect pixels = camera.pixelRect;
            if (Mathf.Abs(pixels.x) > 1f || Mathf.Abs(pixels.y) > 1f
                || Mathf.Abs(pixels.width - Screen.width) > 1f || Mathf.Abs(pixels.height - Screen.height) > 1f) return false;
            reason = "Scene fade has not cleared";
            if (flow == null || flow.IsTransitioning || flow.FadeAlpha > 0.001f || flow.FadeVisible) return false;
            reason = "Title fade or input is not ready";
            var group = title.MenuCanvas.GetComponent<CanvasGroup>();
            if (group == null || group.alpha < 0.99f || !group.interactable || !group.blocksRaycasts) return false;
            reason = "Title panel or a button is clipped/hidden by the rendered camera";
            if (title.MenuCanvas.worldCamera != camera || !Visible(camera, (RectTransform)title.MenuCanvas.transform)
                || !VisibleButton(camera, title.StartButton) || !VisibleButton(camera, title.EnglishButton)
                || !VisibleButton(camera, title.KoreanButton)) return false;
            Vector3 centre = camera.WorldToViewportPoint(title.MenuCanvas.transform.position);
            reason = "Title panel is off-centre";
            if (Mathf.Abs(centre.x - 0.5f) > 0.02f || Mathf.Abs(centre.y - 0.5f) > 0.02f) return false;
            reason = "";
            return true;
        }

#if DEVELOPMENT_BUILD && !UNITY_EDITOR
        private bool ReadPresentedFrame(bool save)
        {
            Texture2D frame = null;
            RenderTexture previous = RenderTexture.active;
            try
            {
                RenderTexture.active = null;
                frame = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
                frame.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
                frame.Apply();
                // Preserve evidence even when clipping, a missing title or a fade fails readiness.
                if (save)
                {
                    string[] args = Environment.GetCommandLineArgs();
                    int logIndex = Array.IndexOf(args, "-logFile");
                    if (logIndex >= 0 && logIndex + 1 < args.Length && !string.IsNullOrWhiteSpace(args[logIndex + 1])
                        && args[logIndex + 1] != "-")
                    {
                        string path = Path.ChangeExtension(Path.GetFullPath(args[logIndex + 1]), null) + "-frame.png";
                        File.WriteAllBytes(path, frame.EncodeToPNG());
                        Debug.Log("SMOKE_FRAME_SAVED " + path);
                    }
                }
                var title = FindAnyObjectByType<TitleMenu>();
                if (renderedCamera == null || title == null || title.StartButton == null || SceneFlow.Instance == null
                    || frame.width < 3 || frame.height < 3) return false;
                var rect = (RectTransform)title.StartButton.transform;
                // The left interior of the always-gold Start button avoids text, outline and bevel.
                Vector3 sample = renderedCamera.WorldToScreenPoint(rect.TransformPoint(
                    new Vector3(rect.rect.xMin + rect.rect.width * 0.15f, rect.rect.yMin + rect.rect.height * 0.3f, 0f)));
                int x = Mathf.Clamp(Mathf.RoundToInt(sample.x), 1, frame.width - 2);
                int y = Mathf.Clamp(Mathf.RoundToInt(sample.y), 1, frame.height - 2);
                Color color = Color.clear;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++) color += frame.GetPixel(x + dx, y + dy) / 9f;
                bool bright = IsTitleSampleBright(color);
                Debug.Log($"SMOKE_FRAME {frame.width}x{frame.height} camera={renderedCamera.name} "
                    + $"fov={renderedCamera.fieldOfView:F1} viewport={renderedCamera.pixelRect} "
                    + $"fade={SceneFlow.Instance.FadeAlpha:F3} titleSample={color} bright={bright}");
                return bright;
            }
            catch (Exception exception)
            {
                Debug.Log("SMOKE_READBACK_FAIL " + exception.Message);
                return false;
            }
            finally
            {
                RenderTexture.active = previous;
                if (frame != null) Destroy(frame);
            }
        }
#endif

        // The reference Start fill is about 0.68 in sRGB; the supplied dim capture is ~0.37.
        public static bool IsTitleSampleBright(Color sample) => sample.grayscale >= 0.5f
            && sample.r >= 0.55f && sample.g >= 0.45f;

        private static bool VisibleButton(Camera camera, Button button) => button != null
            && button.isActiveAndEnabled && button.IsInteractable() && Visible(camera, (RectTransform)button.transform);

        private static bool Visible(Camera camera, RectTransform rect)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            foreach (Vector3 corner in corners)
            {
                Vector3 point = camera.WorldToViewportPoint(corner);
                if (float.IsNaN(point.x) || float.IsNaN(point.y) || float.IsNaN(point.z)
                    || point.z <= camera.nearClipPlane || point.z >= camera.farClipPlane
                    || point.x < 0f || point.x > 1f || point.y < 0f || point.y > 1f) return false;
            }
            return (camera.cullingMask & (1 << rect.gameObject.layer)) != 0;
        }

#if DEVELOPMENT_BUILD && !UNITY_EDITOR
        private void OnDisable()
        {
            SceneManager.sceneLoaded -= SceneLoaded;
            Application.logMessageReceived -= Logged;
            RenderPipelineManager.endCameraRendering -= CameraRendered;
        }
#endif
    }
}
