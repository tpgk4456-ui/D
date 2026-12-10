using System;
using System.Globalization;
using EyesOnTheLight.Shore;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EyesOnTheLight.Flow
{
    /// <summary>Opt-in development-player startup check. Uses a real graphics device, no simulated input.</summary>
    public sealed class PlayerSmokeRun : MonoBehaviour
    {
        private bool smoke, titleSeen, failed;
        private float seconds;
        private double started;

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

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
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
#endif
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += SceneLoaded;
            Application.logMessageReceived += Logged;
        }

        private void Start()
        {
            if (smoke && SceneManager.GetActiveScene().name != SceneNames.S0_Lakeshore)
                SceneManager.LoadSceneAsync(SceneNames.S0_Lakeshore);
        }

        private void SceneLoaded(Scene scene, LoadSceneMode mode) => Debug.Log("SMOKE_SCENE_LOADED " + scene.name);

        private void Logged(string message, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) failed = true;
        }

        private void LateUpdate()
        {
            if (smoke && !titleSeen && Time.realtimeSinceStartupAsDouble - started >= 1f)
            {
                var title = FindAnyObjectByType<TitleMenu>();
                var shore = FindAnyObjectByType<ShoreSceneController>();
                var camera = Camera.main;
                if (title != null && title.IsShowing && shore != null && !shore.HasBegun && shore.State.OarsLoaded == 0
                    && title.MenuCanvas.GetComponent<CanvasGroup>().alpha >= 0.99f && camera != null
                    && Visible(camera, (RectTransform)title.MenuCanvas.transform)
                    && VisibleButton(camera, title.StartButton) && VisibleButton(camera, title.EnglishButton)
                    && VisibleButton(camera, title.KoreanButton))
                {
                    titleSeen = true;
                    Debug.Log("SMOKE_TITLE_VISIBLE");
                }
            }
            if (Time.realtimeSinceStartupAsDouble - started < seconds) return;
            // Recheck state at the deadline: a momentary title before unsolicited gameplay is a failure.
            if (smoke)
            {
                var title = FindAnyObjectByType<TitleMenu>();
                var shore = FindAnyObjectByType<ShoreSceneController>();
                failed |= !titleSeen || title == null || !title.IsShowing || shore == null
                    || shore.HasBegun || shore.State.OarsLoaded != 0;
            }
            Debug.Log(failed ? "SMOKE_FAIL" : "SMOKE_PASS");
            enabled = false;
            Application.Quit(failed ? 1 : 0);
        }

        private static bool VisibleButton(Camera camera, Button button) => button != null
            && button.isActiveAndEnabled && button.IsInteractable() && Visible(camera, (RectTransform)button.transform);

        private static bool Visible(Camera camera, RectTransform rect)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            foreach (Vector3 corner in corners)
            {
                Vector3 point = camera.WorldToViewportPoint(corner);
                if (point.z <= camera.nearClipPlane || point.x < 0f || point.x > 1f || point.y < 0f || point.y > 1f) return false;
            }
            return true;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= SceneLoaded;
            Application.logMessageReceived -= Logged;
        }
    }
}
