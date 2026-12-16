using System;
using System.IO;
using System.Linq;
using EyesOnTheLight.Flow;
using EyesOnTheLight.Obstacles;
using EyesOnTheLight.Shore;
using EyesOnTheLight.Story;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace EyesOnTheLight.EditorTools
{
    // Batch helper: renders each built scene from its main camera into .orchestra/snapshots/*.png
    public static class SceneSnapshot
    {
        public const int Width = 1280, Height = 720;
        static readonly string[] Scenes =
        {
            "Assets/_Project/Scenes/S0_Lakeshore.unity",
            "Assets/_Project/Scenes/S1_Boat.unity",
            "Assets/_Project/Scenes/S2_WalkOnWater.unity",
            "Assets/_Project/Scenes/S3_ReachJesus.unity",
        };

        [MenuItem("Eyes on the Light/3. Take Scene Snapshots")]
        public static void Run()
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../.orchestra/snapshots"));
            Directory.CreateDirectory(dir);
            foreach (string path in Scenes)
            {
                EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                Camera cam = Camera.main != null ? Camera.main : Object.FindAnyObjectByType<Camera>();
                if (cam == null) { Debug.LogWarning("SNAPSHOT_NO_CAMERA " + path); continue; }
                Texture2D tex = null;
                try
                {
                    tex = Capture(cam);
                    if (path == Scenes[2]) VerifyWalkingGlow(cam, tex);
                    File.WriteAllBytes(Path.Combine(dir, Path.GetFileNameWithoutExtension(path) + ".png"), tex.EncodeToPNG());
                    if (path == Scenes[1])
                        File.WriteAllBytes(Path.Combine(dir, "S1_lightning.png"), tex.EncodeToPNG());
                }
                finally
                {
                    if (tex != null) Object.DestroyImmediate(tex);
                }
            }
            TitleViews(dir);
            ShoreViews(dir);
            StoryViews(dir);
            Boat08bViews(dir);
            CloseUp(dir);
            ObstacleLineup(dir);
            StormLook08cViews(dir);
            Debug.Log("SNAPSHOT_COMPLETE " + dir);
        }

        // Saved S1, from the seated camera: held-oar poses, judgment colours and the 60 m arrival.
        // EditMode does not run Start/LateUpdate, so explicitly configure and sample each visual.
        public static void Boat08bViews(string dir)
        {
            Directory.CreateDirectory(dir);
            EditorSceneManager.OpenScene(Scenes[1], OpenSceneMode.Single);
            var camera = Camera.main;
            var rowing = Object.FindAnyObjectByType<Boat.SwingRowing>();
            if (camera == null || rowing == null) throw new InvalidOperationException("Missing S1 rowing snapshot context.");
            var rowers = Object.FindObjectsByType<Boat.DiscipleRower>();
            var oars = Object.FindObjectsByType<Boat.Oar>();
            if (rowers.Length != 2 || rowers.Any(r => r.torso == null))
                throw new InvalidOperationException("Run Migration08b before rowing snapshots.");
            rowing.progress.Model.Paused = false;
            foreach (var rower in rowers) rower.Configure(rower.leftArm, rower.rightArm, rowing, rower.amplitude);
            foreach (var oar in oars) oar.Configure(rowing, oar.side);
            var hud = Object.FindAnyObjectByType<Boat.RhythmRingHud>();
            hud.Configure(rowing, camera.transform);
            rowing.Rhythm.Tick(Boat.RhythmRowingModel.LeadSeconds); rowing.Rhythm.Stroke();
            Pose(0.16d, "S1_rowers_catch_perfect-blue.png");
            Pose(0.34d, "S1_rowers_drive.png");
            Pose(0.31d, "S1_rowers_recovered.png");
            rowing.Rhythm.Tick(0.34d); rowing.Rhythm.Stroke(); hud.Refresh(0f);
            Save("S1_judgment_good-yellow.png");
            var storm = Object.FindAnyObjectByType<Boat.StormEvents>();
            var target = storm.LightTarget;
            target.position = storm.boat.position + Vector3.up * 1.7f + Quaternion.AngleAxis(Boat.LightRevealModel.BearingDegrees, Vector3.up) * storm.boat.forward * Boat.LightRevealModel.StopDistance;
            target.gameObject.SetActive(true); target.GetComponent<Boat.BoatLightReveal>().Apply(1f, 1f);
            rowing.progress.Model.BeginCoast(); hud.Refresh(0f);
            Save("S1_light_60m_arrived.png");

            void Pose(double seconds, string name)
            {
                rowing.Rhythm.Tick(seconds);
                foreach (var rower in rowers) rower.ApplyStroke();
                foreach (var oar in oars) oar.ApplyStroke();
                hud.Refresh((float)seconds); Save(name);
            }
            void Save(string name)
            {
                Texture2D texture = null;
                try { texture = Capture(camera); File.WriteAllBytes(Path.Combine(dir, name), texture.EncodeToPNG()); }
                finally { if (texture != null) Object.DestroyImmediate(texture); }
            }
        }

        // Deterministic views of the new storm look. Never saves the temporary camera/hazard changes.
        public static void StormLook08cViews(string dir)
        {
            Directory.CreateDirectory(dir);
            float previousTime = Scenery.StormSea.TimeOverride;
            try
            {
                Scenery.StormSea.TimeOverride = 12f;
                EditorSceneManager.OpenScene(Scenes[1], OpenSceneMode.Single);
                var camera = Camera.main;
                var lens = camera != null ? camera.GetComponent<Scenery.StormLens>() : null;
                if (lens == null) throw new InvalidOperationException("Run Migration08c before storm captures.");
                try
                {
                    foreach (var sea in Object.FindObjectsByType<Scenery.StormSea>(FindObjectsSortMode.None)) sea.ApplySettings();
                    foreach (var rain in Object.FindObjectsByType<Scenery.StormRainRig>(FindObjectsSortMode.None)) rain.Preview();
                    lens.PreviewStrokePeak();
                    Write(camera, "S1_stroke-peak.png");
                }
                finally { lens.ResetEffects(); }
                EditorSceneManager.OpenScene(Scenes[2], OpenSceneMode.Single);
                camera = Camera.main;
                var spawner = Object.FindAnyObjectByType<ObstacleSpawner>();
                if (camera == null || spawner == null) throw new InvalidOperationException("Missing S2 snapshot context.");
                var created = new System.Collections.Generic.List<GameObject>();
                try
                {
                    Vector3 forward = Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up).normalized;
                    Vector3 right = Vector3.Cross(Vector3.up, forward);
                    Vector3 origin = new Vector3(camera.transform.position.x, 0, camera.transform.position.z);
                    foreach (var item in new[] {
                        (ObstacleType.SideWave, ObstacleSide.Left, origin + forward * 9f - right * 4f),
                        (ObstacleType.WaveWall, ObstacleSide.Front, origin + forward * 22f + right * 3f),
                        (ObstacleType.Lightning, ObstacleSide.Front, origin + forward * 7f + right * 2.4f + Vector3.up * 0.03f) })
                    {
                        var obstacle = ObstacleFactory.Create(item.Item1, spawner.player, item.Item2);
                        created.Add(obstacle.gameObject); obstacle.transform.position = item.Item3;
                        if (obstacle.visualCue != null) obstacle.visualCue.SetActive(item.Item1 == ObstacleType.Lightning);
                        if (obstacle.activeVisual != null) obstacle.activeVisual.SetActive(item.Item1 != ObstacleType.Lightning);
                        // Factory markers deliberately hold a predicted world centre. Recreate them
                        // at the staged position so EditMode cannot leave their height samples behind.
                        foreach (var marker in obstacle.GetComponentsInChildren<GroundHazardMarker>(true))
                            Object.DestroyImmediate(marker.gameObject);
                        GroundHazardMarker.Create(obstacle,
                            item.Item1 == ObstacleType.SideWave ? item.Item3 + right * 4f : item.Item3,
                            forward, item.Item2);
                    }
                    foreach (var sea in Object.FindObjectsByType<Scenery.StormSea>(FindObjectsSortMode.None)) sea.ApplySettings();
                    foreach (var rain in Object.FindObjectsByType<Scenery.StormRainRig>(FindObjectsSortMode.None)) rain.Preview();
                    Write(camera, "S2_storm-hazards.png");
                }
                finally { foreach (var go in created) Object.DestroyImmediate(go); }
            }
            finally { Scenery.StormSea.TimeOverride = previousTime; }

            void Write(Camera camera, string name)
            {
                Texture2D texture = null;
                try { texture = Capture(camera); File.WriteAllBytes(Path.Combine(dir, name), texture.EncodeToPNG()); }
                finally { if (texture != null) Object.DestroyImmediate(texture); }
            }
        }

        private static void TitleViews(string dir)
        {
            Language previous = Localization.Current;
            try
            {
                EditorSceneManager.OpenScene(Scenes[0], OpenSceneMode.Single);
                var camera = Camera.main;
                var title = Object.FindAnyObjectByType<TitleMenu>();
                if (camera == null || title == null) throw new InvalidOperationException("Missing title snapshot context.");
                foreach (Language language in new[] { Language.English, Language.Korean })
                {
                    Localization.SetLanguage(language, false);
                    title.RefreshPresentation();
                    title.MenuCanvas.GetComponent<CanvasGroup>().alpha = 1f;
                    string name = language == Language.English ? "Title.png" : "Title_ko.png";
                    Canvas.ForceUpdateCanvases();
                    VerifyStoryText(camera, name);
                    Texture2D texture = null;
                    try { texture = Capture(camera); File.WriteAllBytes(Path.Combine(dir, name), texture.EncodeToPNG()); }
                    finally { if (texture != null) Object.DestroyImmediate(texture); }
                }
            }
            finally { Localization.SetLanguage(previous, false); }
        }

        private static void ShoreViews(string dir)
        {
            EditorSceneManager.OpenScene(Scenes[0], OpenSceneMode.Single);
            var camera = Camera.main;
            if (camera == null) throw new InvalidOperationException("S0 has no snapshot camera.");
            var title = Object.FindAnyObjectByType<TitleMenu>();
            if (title != null && title.MenuCanvas != null) title.MenuCanvas.gameObject.SetActive(false);
            var subtitle = Object.FindAnyObjectByType<Subtitle>();
            if (subtitle != null) subtitle.Clear();
            Vector3 position = camera.transform.position;
            Quaternion rotation = camera.transform.rotation;
            float fov = camera.fieldOfView;
            try
            {
                Save("S0_quest.png", new Vector3(3.5f, 4.8f, -4.5f), new Vector3(1.3f, 0.6f, 4.2f), 65f);
                Save("S0_overview.png", new Vector3(-5f, 22f, -12f), new Vector3(-5f, 0, 2f), 60f);
                Save("S0_inland.png", new Vector3(-6f, 2.1f, 3f), new Vector3(-52f, 6f, -17f), 70f);
                var gardenTerrain = Object.FindAnyObjectByType<Terrain>();
                Vector3 garden = new Vector3(-38, 0, -18);
                garden.y = gardenTerrain.SampleHeight(garden) + gardenTerrain.transform.position.y + 1.7f;
                Save("S0_garden.png", garden, new Vector3(-5, 1.7f, 3), 70f);
                Save("S0_bay.png", new Vector3(32f, 62f, -56f), new Vector3(-28f, 1f, 38f), 70f);
                // Departure endpoint from ShoreSceneController.Sunset; the PlayMode regression
                // exercises that coroutine. Clone sky materials so captures never alter assets.
                var shore = Object.FindAnyObjectByType<ShoreSceneController>();
                Color dayLight = shore.sun.color, dayAmbient = RenderSettings.ambientLight;
                Quaternion dayAngle = shore.sun.transform.rotation;
                var daySky = RenderSettings.skybox;
                var fallback = Object.FindObjectsByType<Renderer>().FirstOrDefault(r => r.name.StartsWith("360 Sky"));
                var dayFallback = fallback != null ? fallback.sharedMaterial : null;
                var sunsetSky = daySky != null ? new Material(daySky) : dayFallback != null ? new Material(dayFallback) : null;
                try
                {
                    shore.sun.color = new Color(1f, 0.64f, 0.36f);
                    shore.sun.transform.rotation = Quaternion.Euler(12f, -35f, 0);
                    RenderSettings.ambientLight = new Color(0.57f, 0.40f, 0.37f);
                    if (daySky != null)
                    {
                        RenderSettings.skybox = sunsetSky;
                        sunsetSky.SetColor("_Tint", new Color(0.62f, 0.34f, 0.24f));
                    }
                    else if (dayFallback != null)
                    {
                        fallback.sharedMaterial = sunsetSky;
                        sunsetSky.SetColor("_BaseColor", new Color(1f, 0.65f, 0.48f));
                    }
                    Save("S0_inland_sunset.png", new Vector3(-6f, 2.1f, 3f), new Vector3(-52f, 6f, -17f), 70f);
                    Save("S0_sunset.png", position, position + rotation * Vector3.forward * 20f, fov);
                }
                finally
                {
                    shore.sun.color = dayLight;
                    shore.sun.transform.rotation = dayAngle;
                    RenderSettings.ambientLight = dayAmbient;
                    RenderSettings.skybox = daySky;
                    if (fallback != null) fallback.sharedMaterial = dayFallback;
                    if (sunsetSky != null) Object.DestroyImmediate(sunsetSky);
                }
            }
            finally { camera.transform.SetPositionAndRotation(position, rotation); camera.fieldOfView = fov; }

            void Save(string name, Vector3 from, Vector3 target, float fieldOfView)
            {
                camera.transform.position = from;
                camera.transform.LookAt(target);
                camera.fieldOfView = fieldOfView;
                Texture2D texture = null;
                try { texture = Capture(camera); File.WriteAllBytes(Path.Combine(dir, name), texture.EncodeToPNG()); }
                finally { if (texture != null) Object.DestroyImmediate(texture); }
            }
        }

        private static void StoryViews(string dir)
        {
            Language previousLanguage = Localization.Current;
            try
            {
                Localization.SetLanguage(Language.English, false);
                EditorSceneManager.OpenScene(Scenes[0], OpenSceneMode.Single);
                var camera = Camera.main;
                if (camera == null) throw new InvalidOperationException("S0 has no player camera.");
                Object.FindAnyObjectByType<TitleMenu>().Begin();
                var story = Object.FindAnyObjectByType<ShoreSceneController>().Story;
                story.Dialogue.Advance(); // Reveal the first complete S0_01 Scripture page.
                story.Dialogue.RefreshPresentation();
                story.Quests.PrepareForCapture(camera);
                Save("S0_dialogue.png", camera);
                Localization.SetLanguage(Language.Korean, false);
                story.Dialogue.RefreshPresentation();
                story.Quests.PrepareForCapture(camera);
                Save("S0_dialogue_ko.png", camera);
                Localization.SetLanguage(Language.English, false);

                EditorSceneManager.OpenScene(Scenes[1], OpenSceneMode.Single);
                camera = Camera.main;
                story = StoryDirector.Instance;
                story.LoadScene("S1", camera.transform);
                story.PlaySequence(new[] { "S1_01", "S1_02", "S1_03", "S1_04", "S1_05", "S1_06" });
                story.Dialogue.Advance();
                story.Dialogue.RefreshPresentation();
                Save("S1_dialogue.png", camera);

                // Exercise the light-reveal dialogue and the simultaneous T3/bark view too.
                var light = camera.gameObject.scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                    .Single(t => t.name == "Jesus Light Target");
                light.gameObject.SetActive(true);
                light.GetComponent<Boat.BoatLightReveal>()?.Apply(1f, 1f);
                // Frame the arrived light relative to the boat's saved start, not world zero.
                var boat = Object.FindAnyObjectByType<Boat.BoatTravel>();
                if (boat != null) light.position = boat.transform.position + Vector3.up * 1.7f
                    + Quaternion.AngleAxis(Boat.LightRevealModel.BearingDegrees, Vector3.up) * boat.StartForward * Boat.LightRevealModel.StopDistance;
                story.PlaySequence(new[] { "S1_33" });
                story.Dialogue.Advance();
                story.Dialogue.RefreshPresentation();
                Save("S1_light_dialogue.png", camera);
                light.position = camera.transform.position
                    + Quaternion.AngleAxis(Boat.LightRevealModel.BearingDegrees, Vector3.up) * Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up).normalized * Boat.LightRevealModel.StopDistance;
                story.Dialogue.Cancel();
                story.Hints.ShowOnce("T3");
                story.Hints.RefreshPresentation();
                story.Bark("S1_36");
                story.Barks.RefreshPresentation();
                Save("S1_light_hint.png", camera);

                EditorSceneManager.OpenScene(Scenes[2], OpenSceneMode.Single);
                camera = Camera.main;
                story = StoryDirector.Instance;
                story.LoadScene("S2", camera.transform);
                story.Hints.ShowOnce("T4");
                story.Hints.RefreshPresentation();
                story.Bark("S2_10");
                story.Barks.RefreshPresentation();
                Save("S2_hint.png", camera);
                Localization.SetLanguage(Language.Korean, false);
                story.Hints.RefreshPresentation();
                story.Barks.RefreshPresentation();
                Save("S2_hint_ko.png", camera);
            }
            finally { Localization.SetLanguage(previousLanguage, false); }

            void Save(string name, Camera playerCamera)
            {
                Canvas.ForceUpdateCanvases();
                Texture2D texture = null;
                try { texture = Capture(playerCamera, name); File.WriteAllBytes(Path.Combine(dir, name), texture.EncodeToPNG()); }
                finally { if (texture != null) Object.DestroyImmediate(texture); }
            }
        }

        // Measure the actual Noto cap glyph, with atlas density removed, in the 1280x720 camera.
        // This also rejects clipping instead of allowing long translations to shrink silently.
        public static void VerifyStoryText(Camera camera, string snapshot)
        {
            float aspect = camera.aspect;
            try
            {
                camera.aspect = Width / (float)Height;
                VerifyStoryLayout(camera, snapshot);
                foreach (Text text in camera.gameObject.scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<Text>()))
                {
                    var canvas = text.canvas;
                    if (canvas == null || canvas.renderMode != RenderMode.WorldSpace || string.IsNullOrEmpty(text.text)) continue;
                    float density = text.pixelsPerUnit;
                    int rasterSize = Mathf.RoundToInt(text.fontSize * density);
                    text.font.RequestCharactersInTexture("H", rasterSize, text.fontStyle);
                    if (!text.font.GetCharacterInfo('H', out CharacterInfo glyph, rasterSize, text.fontStyle))
                        throw new InvalidOperationException("Missing cap glyph in " + text.name);
                    Vector3 a = camera.WorldToViewportPoint(text.transform.position);
                    Vector3 b = camera.WorldToViewportPoint(text.transform.TransformPoint(Vector3.up * (glyph.glyphHeight / density)));
                    float pixels = Mathf.Abs(b.y - a.y) * Height;
                    float minimum = canvas.name == "Title Menu" && text.name == "Title" ? 60f
                        : canvas.name == "Title Menu" && text.name == "Label" ? 40f
                        : text.name == "Speaker" ? 14f : text.name == "Hint" ? 15f : 16f;
                    Debug.Log($"SNAPSHOT_TEXT {snapshot} {canvas.name}/{text.name}: cap={pixels:F1}px, font={text.fontSize}, density={density:F1}, preferredHeight={text.preferredHeight:F1}, height={text.rectTransform.rect.height:F1}");
                    if (pixels < minimum || text.resizeTextForBestFit)
                        throw new InvalidOperationException("World-space text is too small: " + canvas.name + "/" + text.name);
                    if (text.preferredHeight > text.rectTransform.rect.height + 1f)
                        throw new InvalidOperationException("World-space text is clipped: " + canvas.name + "/" + text.name);
                }
            }
            finally { camera.aspect = aspect; }
        }

        // Project actual world corners, including panel tilt. The target viewport point must
        // stay outside EVERY visible story rect, regardless of which pair of views is active.
        public static void VerifyStoryLayout(Camera camera, string snapshot)
        {
            var roots = camera.gameObject.scene.GetRootGameObjects();
            var faith = roots.SelectMany(root => root.GetComponentsInChildren<FaithGaugeHud>()).FirstOrDefault();
            var target = roots.SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .FirstOrDefault(t => t.name == "Jesus Light Target");
            Vector3 point = target != null ? camera.WorldToViewportPoint(target.position) : Vector3.zero;
            foreach (var canvas in roots.SelectMany(root => root.GetComponentsInChildren<Canvas>()))
            {
                if (canvas.name != "Dialogue" && canvas.name != "Bark" && canvas.name != "Hint Card"
                    && canvas.name != "Wrist Quests" && canvas.name != "Desktop Quests") continue;
                var group = canvas.GetComponent<CanvasGroup>();
                if (group != null && group.alpha <= 0f) continue;
                var panel = canvas.name == "Desktop Quests" ? canvas.transform.Find("Quest Panel") : canvas.transform;
                var rect = StoryViewportRect(camera, (RectTransform)panel);
                if (target != null && target.gameObject.activeInHierarchy && point.z > 0f
                    && rect.Contains(new Vector2(point.x, point.y)))
                    throw new InvalidOperationException("Story panel covers the light target: " + snapshot + "/" + canvas.name);
                if (canvas.name == "Wrist Quests" || canvas.name == "Desktop Quests") continue;
                float maxWidth = canvas.name == "Hint Card" ? 640f : canvas.name == "Bark" ? 700f : 760f;
                if (canvas.name == "Hint Card" && faith != null)
                {
                    maxWidth = Width * 0.83f; // S2 can reflow above the faith HUD without shrinking text.
                    if (faith.IsVisible && rect.yMin <= faith.ViewportBounds(camera).yMax)
                        throw new InvalidOperationException("S2 hint must be above the faith gauge: " + snapshot);
                    Debug.Log($"SNAPSHOT_HINT_LAYOUT {snapshot} mode={faith.HudCanvas.renderMode} gaugeTop={faith.ViewportBounds(camera).yMax:F6} bottom={rect.yMin:F6} height={rect.height:F6} width={rect.width:F6}");
                }
                float maxHeight = canvas.name == "Bark" ? 90f : 200f;
                if (rect.width * Width > maxWidth || rect.height * Height > maxHeight)
                    throw new InvalidOperationException("Story panel exceeds compact bounds: " + snapshot + "/" + canvas.name);
                if (rect.xMin < 0f || rect.xMax > 1f || rect.yMin < 0f || rect.yMax > 1f)
                    throw new InvalidOperationException("Story panel leaves the player view: " + snapshot + "/" + canvas.name);
                if (canvas.name == "Dialogue" && (rect.xMin * Width < 24f || (1f - rect.xMax) * Width < 24f
                    || rect.yMin * Height < 24f || (1f - rect.yMax) * Height < 24f))
                    throw new InvalidOperationException("Dialogue must have a 24 px viewport margin: " + snapshot);
                float bottom = ViewportElevation(camera, rect.yMin);
                float top = ViewportElevation(camera, rect.yMax);
                if (canvas.name == "Hint Card" && faith == null && bottom < 13.9f)
                    throw new InvalidOperationException("Hint bottom is below +14 degrees: " + snapshot);
                if (canvas.name == "Bark" && top > -17.9f)
                    throw new InvalidOperationException("Bark top is above -18 degrees: " + snapshot);
                float centre = ViewportElevation(camera, camera.WorldToViewportPoint(canvas.transform.position).y);
                if (canvas.name == "Dialogue" && (centre > -19.9f || centre < -20.1f))
                    throw new InvalidOperationException("Dialogue centre must be 20 degrees below the eye line: " + snapshot);
                Debug.Log($"SNAPSHOT_PANEL {snapshot} {canvas.name}: {rect.width * Width:F1}x{rect.height * Height:F1}px, elevation={bottom:F1}..{top:F1}");
            }
        }

        public static Rect StoryViewportRect(Camera camera, RectTransform panel)
        {
            var corners = new Vector3[4];
            panel.GetWorldCorners(corners);
            Vector2 min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            Vector2 max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            var canvas = panel.GetComponentInParent<Canvas>();
            foreach (var corner in corners)
            {
                Vector3 point = canvas != null && canvas.renderMode == RenderMode.ScreenSpaceOverlay
                    ? new Vector3(corner.x / Screen.width, corner.y / Screen.height, 1f)
                    : camera.WorldToViewportPoint(corner);
                if (point.z <= 0f) throw new InvalidOperationException("Story panel is behind the player camera.");
                min = Vector2.Min(min, new Vector2(point.x, point.y));
                max = Vector2.Max(max, new Vector2(point.x, point.y));
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private static float ViewportElevation(Camera camera, float y) =>
            Mathf.Atan((y * 2f - 1f) * Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad)) * Mathf.Rad2Deg;

        // Shared by the actual capture and EditMode regression tests. Neither Update nor LateUpdate
        // runs when opening a saved scene in batch EditMode.
        public static StormLightning PrepareForCapture(Camera camera)
        {
            var roots = camera.gameObject.scene.GetRootGameObjects();
            foreach (var billboard in roots.SelectMany(root => root.GetComponentsInChildren<Billboard>()))
                billboard.FaceCamera(camera);
            foreach (var beacon in roots.SelectMany(root => root.GetComponentsInChildren<BeaconFade>()))
                beacon.ApplyForCamera(camera);
            foreach (var splash in roots.SelectMany(root => root.GetComponentsInChildren<SplashBurst>()))
                splash.ShowPeak();
            foreach (var wave in roots.SelectMany(root => root.GetComponentsInChildren<EyesOnTheLight.Scenery.StormWave>()))
                wave.ApplySurface();
            var lightning = roots.SelectMany(root => root.GetComponentsInChildren<StormLightning>()).FirstOrDefault();
            if (lightning != null)
            {
                var story = roots.SelectMany(root => root.GetComponentsInChildren<StoryDirector>()).FirstOrDefault();
                lightning.dialogue = story != null ? story.Dialogue : null;
                lightning.ShowFlash();
            }
            return lightning;
        }

        // The caller owns the returned texture. Restore the camera and flash even if rendering fails.
        public static Texture2D Capture(Camera camera, string storySnapshot = null)
        {
            var rt = new RenderTexture(Width, Height, 24);
            Texture2D tex = null;
            RenderTexture previous = RenderTexture.active;
            RenderTexture previousTarget = camera.targetTexture;
            float previousAspect = camera.aspect;
            StormLightning lightning = null;
            var faith = camera.gameObject.scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<FaithGaugeHud>())
                .Select(hud => (hud, mode: hud.HudCanvas.renderMode, eye: hud.HudCanvas.worldCamera,
                    distance: hud.HudCanvas.planeDistance)).ToArray();
            try
            {
                camera.targetTexture = rt;
                camera.aspect = Width / (float)Height;
                lightning = PrepareForCapture(camera);
                // LateUpdate does not run in EditMode: keep the sea out of the hull as it is in play.
                foreach (var mask in camera.gameObject.scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<Boat.HullWaterMask>())) mask.Apply();
                foreach (var state in faith) state.hud.PrepareForCapture(camera);
                Canvas.ForceUpdateCanvases();
                foreach (var hint in camera.gameObject.scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<HintCard>()))
                    if (hint.IsShowing) hint.RefreshPresentation();
                Canvas.ForceUpdateCanvases();
                if (storySnapshot != null) VerifyStoryText(camera, storySnapshot);
                camera.Render(); // warm up post-processing history
                camera.Render();
                RenderTexture.active = rt;
                tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                tex.Apply();
                return tex;
            }
            catch
            {
                if (tex != null) Object.DestroyImmediate(tex);
                throw;
            }
            finally
            {
                foreach (var state in faith)
                {
                    state.hud.SetPresentationMode(state.mode != RenderMode.WorldSpace, true);
                    state.hud.HudCanvas.renderMode = state.mode;
                    state.hud.HudCanvas.worldCamera = state.eye;
                    state.hud.HudCanvas.planeDistance = state.distance;
                }
                camera.targetTexture = previousTarget;
                camera.aspect = previousAspect;
                Canvas.ForceUpdateCanvases();
                RenderTexture.active = previous;
                rt.Release();
                Object.DestroyImmediate(rt);
                if (lightning != null) lightning.ClearFlash();
                foreach (var splash in camera.gameObject.scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<SplashBurst>())) splash.Restore();
                foreach (var beacon in camera.gameObject.scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<BeaconFade>())) beacon.Restore();
            }
        }

        // Validate the rendered start view, including fog, depth and bloom. Compare against the same
        // view with the glow hidden, then isolate the beam and reflection so neither the halo
        // nor its bloom can mask a missing effect. The column sample must be ABOVE the halo.
        public static void VerifyWalkingGlow(Camera camera, Texture2D snapshot)
        {
            var target = camera.gameObject.scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>())
                .Single(t => t.name == "Jesus Light Target");
            var halo = target.Find("Soft Cream Halo").GetComponent<Renderer>();
            var column = target.Find("Cream Light Column").GetComponent<Renderer>();
            var core = target.Find("Bright Cream Core").GetComponent<Renderer>();
            var reflection = target.Find("Cream Water Reflection").GetComponent<Renderer>();
            var renderers = new[] { halo, column, core, reflection };
            var enabled = renderers.Select(renderer => renderer.enabled).ToArray();
            Texture2D baseline = null, columnOnly = null, reflectionOnly = null;
            float previousAspect = camera.aspect;
            try
            {
                camera.aspect = Width / (float)Height;
                foreach (var renderer in renderers) renderer.enabled = false;
                baseline = Capture(camera);
                column.enabled = true;
                columnOnly = Capture(camera);
                column.enabled = false;
                reflection.enabled = true;
                reflectionOnly = Capture(camera);
                Vector3 haloSample = camera.WorldToViewportPoint(halo.transform.TransformPoint(new Vector3(0.3f, 0f, 0f)));
                // Two halo radii above the head (~9.08 m world Y), clear of the halo's upper edge.
                Vector3 columnSample = camera.WorldToViewportPoint(new Vector3(column.transform.position.x,
                    target.position.y + halo.transform.localScale.y, column.transform.position.z));
                Vector3 reflectionSample = camera.WorldToViewportPoint(reflection.transform.TransformPoint(new Vector3(0f, 0.1f, 0f)));
                float discGain = PatchBrightness(snapshot, haloSample) - PatchBrightness(baseline, haloSample);
                float columnGain = PatchBrightness(snapshot, columnSample) - PatchBrightness(baseline, columnSample);
                float reflectionGain = PatchBrightness(snapshot, reflectionSample) - PatchBrightness(baseline, reflectionSample);
                float isolatedColumnGain = PatchBrightness(columnOnly, columnSample) - PatchBrightness(baseline, columnSample);
                float isolatedReflectionGain = PatchBrightness(reflectionOnly, reflectionSample) - PatchBrightness(baseline, reflectionSample);
                string gains = $"halo gain {discGain:F3}, column above halo gain {columnGain:F3}, water reflection gain {reflectionGain:F3}, "
                    + $"isolated column gain {isolatedColumnGain:F3}, isolated reflection gain {isolatedReflectionGain:F3}";
                Debug.Log("SNAPSHOT_S2_GLOW " + gains);
                if (discGain < 0.12f || columnGain < 0.10f || reflectionGain < 0.06f
                    || isolatedColumnGain < 0.10f || isolatedReflectionGain < 0.06f)
                    throw new InvalidOperationException("S2 glow is not readable in the snapshot: " + gains);
            }
            finally
            {
                for (int i = 0; i < renderers.Length; i++) renderers[i].enabled = enabled[i];
                camera.aspect = previousAspect;
                if (baseline != null) Object.DestroyImmediate(baseline);
                if (columnOnly != null) Object.DestroyImmediate(columnOnly);
                if (reflectionOnly != null) Object.DestroyImmediate(reflectionOnly);
            }
        }

        private static float PatchBrightness(Texture2D texture, Vector3 viewport)
        {
            if (viewport.z <= 0f || viewport.x <= 0f || viewport.x >= 1f || viewport.y <= 0f || viewport.y >= 1f)
                throw new InvalidOperationException("S2 glow sample is outside the snapshot camera viewport.");
            int x = Mathf.Clamp(Mathf.RoundToInt(viewport.x * (texture.width - 1)), 2, texture.width - 3);
            int y = Mathf.Clamp(Mathf.RoundToInt(viewport.y * (texture.height - 1)), 2, texture.height - 3);
            float sum = 0f;
            for (int dy = -2; dy <= 2; dy++)
                for (int dx = -2; dx <= 2; dx++) sum += texture.GetPixel(x + dx, y + dy).grayscale;
            return sum / 25f;
        }

        // Obstacles exist only at runtime: spawn one of each in S2 (not saved) and render them from the player.
        static void ObstacleLineup(string dir)
        {
            EditorSceneManager.OpenScene(Scenes[2], OpenSceneMode.Single);
            var spawner = Object.FindAnyObjectByType<ObstacleSpawner>();
            Camera cam = Camera.main;
            if (spawner == null || cam == null) { Debug.LogWarning("SNAPSHOT_NO_OBSTACLE_CONTEXT"); return; }
            var ctx = spawner.player;
            (ObstacleType type, ObstacleSide side, Vector3 position)[] lineup =
            {
                (ObstacleType.WaveWall, ObstacleSide.Front, new Vector3(2f, 0f, 18f)),
                (ObstacleType.FloatingDebris, ObstacleSide.Front, new Vector3(-2.2f, 0f, 9f)),
                (ObstacleType.SideWave, ObstacleSide.Left, new Vector3(-3f, 0f, 10f)),
                (ObstacleType.Lightning, ObstacleSide.Front, new Vector3(3.2f, 0.03f, 11f)),
                (ObstacleType.FlyingDebris, ObstacleSide.Right, new Vector3(1.6f, 1.9f, 4.5f)),
            };
            foreach (var (type, side, position) in lineup)
            {
                var obstacle = ObstacleFactory.Create(type, ctx, side, new ObstacleParameters { spawnDistance = 8f });
                obstacle.transform.position = position;
                if (obstacle.visualCue != null) obstacle.visualCue.SetActive(type == ObstacleType.Lightning);
                if (obstacle.activeVisual != null) obstacle.activeVisual.SetActive(true);
            }
            // An oblique review angle shows the curl profile as well as the duck opening.
            cam.transform.position = new Vector3(8f, 3.2f, -3f);
            cam.transform.LookAt(new Vector3(0f, 1.5f, 13f));
            Texture2D tex = null;
            try { tex = Capture(cam); File.WriteAllBytes(Path.Combine(dir, "S2_obstacles.png"), tex.EncodeToPNG()); }
            finally { if (tex != null) Object.DestroyImmediate(tex); }
            Review("S2_wave-wall-profile.png", new Vector3(13f, 3.8f, 11f), new Vector3(2f,2f,19f));
            Review("S2_side-wave-profile.png", new Vector3(1f, 2.8f, 5f), new Vector3(-3f,1f,10f));

            void Review(string name, Vector3 from, Vector3 target)
            {
                cam.transform.position=from;
                cam.transform.LookAt(target);
                Texture2D review=null;
                try { review=Capture(cam); File.WriteAllBytes(Path.Combine(dir,name),review.EncodeToPNG()); }
                finally { if(review!=null) Object.DestroyImmediate(review); }
            }
        }

        static void CloseUp(string dir)
        {
            EditorSceneManager.OpenScene(Scenes[2], OpenSceneMode.Single);
            var target = GameObject.Find("Jesus Light Target");
            if (target == null) return;
            var go = new GameObject("SnapCam");
            var cam = go.AddComponent<Camera>();
            go.transform.position = target.transform.position + new Vector3(0, 0, -6);
            go.transform.LookAt(target.transform);
            Texture2D tex = null;
            try { tex = Capture(cam); File.WriteAllBytes(Path.Combine(dir, "S2_closeup.png"), tex.EncodeToPNG()); }
            finally
            {
                if (tex != null) Object.DestroyImmediate(tex);
                Object.DestroyImmediate(go);
            }
        }
    }
}
