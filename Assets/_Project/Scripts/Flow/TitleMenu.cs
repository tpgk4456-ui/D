using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using EyesOnTheLight.Shore;

namespace EyesOnTheLight.Flow
{
    public sealed class TitleMenu : MonoBehaviour
    {
        public static string NarrationText => Localization.Text("title_narration");
        public bool allowKeyboardDebug = true;
        [field: SerializeField] public Canvas MenuCanvas { get; private set; }
        [field: SerializeField] public Button StartButton { get; private set; }
        [field: SerializeField] public Button EnglishButton { get; private set; }
        [field: SerializeField] public Button KoreanButton { get; private set; }
        public bool IsShowing => MenuCanvas != null && MenuCanvas.gameObject.activeInHierarchy;
        public ShoreSceneController shore;
        [SerializeField] private Subtitle subtitle;
        [SerializeField] private AudioSource narration;
        [SerializeField] private Transform head;
        [SerializeField] private Text koreanTitle, reference, controls;
        [SerializeField] private CanvasGroup group;
        private bool starting;
        private float settleTime;

        public void PrepareForSceneLoad()
        {
            if (shore != null && shore.HasBegun) return;
            if (MenuCanvas == null)
                Configure(null, head != null ? head : Camera.main != null ? Camera.main.transform : null, subtitle, narration);
            // Title visibility is scene state, never a saved preference or the previous run's UI state.
            MenuCanvas.gameObject.SetActive(true);
            starting = false;
            settleTime = 0f;
            if (group != null)
            {
                group.alpha = 0f;
                group.interactable = group.blocksRaycasts = false;
            }
            RefreshPlacement();
            RefreshPresentation();
            if (DesktopMode.IsActive) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        }

        public void Configure(SceneFlow sceneFlow, Transform cameraHead, Subtitle subtitles = null,
            AudioSource narrationSource = null, Font font = null)
        {
            head = cameraHead;
            subtitle = subtitles;
            narration = narrationSource;
            if (MenuCanvas == null)
            {
                MenuCanvas = WorldSpaceUI.CreateCanvas("Title Menu", transform, new Vector2(1700, 1020),
                    head != null ? head.GetComponent<Camera>() : null, true);
                // At 2.1 m / 60 degree FOV the title/buttons have >60/40 px capitals at 720p.
                // Match the story UI's density, including before the first rendered frame.
                MenuCanvas.scaleFactor = MenuCanvas.GetComponent<CanvasScaler>().dynamicPixelsPerUnit;
                group = MenuCanvas.gameObject.AddComponent<CanvasGroup>();
                // XRI's tracked raycaster handles controllers; this handles free mouse clicks.
                MenuCanvas.gameObject.AddComponent<GraphicRaycaster>();
                WarmPanel.Create(MenuCanvas.transform, "Gold Edge", Vector2.zero, new Vector2(1700, 1020), WarmPanel.Gold);
                WarmPanel.Create(MenuCanvas.transform, "Translucent Inset", Vector2.zero, new Vector2(1696, 1016), WarmPanel.Dark);
                var title = WorldSpaceUI.CreateText(MenuCanvas.transform, "Title", "Eyes on the Light",
                    new Vector2(0, 325), new Vector2(1620, 240), 144, font);
                title.color = WarmPanel.Gold;
                koreanTitle = WorldSpaceUI.CreateText(MenuCanvas.transform, "Korean Title", "",
                    new Vector2(0, 155), new Vector2(1520, 104), 64, font);
                reference = WorldSpaceUI.CreateText(MenuCanvas.transform, "Scripture", "",
                    new Vector2(0, 60), new Vector2(1520, 88), 52, font);
                EnglishButton = CreateButton("English", new Vector2(-290, -105), new Vector2(540, 176), font);
                KoreanButton = CreateButton("한국어", new Vector2(290, -105), new Vector2(540, 176), font);
                StartButton = CreateButton("", new Vector2(0, -310), new Vector2(1120, 176), font);
                controls = WorldSpaceUI.CreateText(MenuCanvas.transform, "Controls", "",
                    new Vector2(0, -450), new Vector2(1520, 76), 44, font);
            }
            UiFont.Apply(MenuCanvas, font);
            if (MenuCanvas.GetComponent<GraphicRaycaster>() == null)
                MenuCanvas.gameObject.AddComponent<GraphicRaycaster>();
            RefreshPlacement();
            BindButtons();
            RefreshPresentation();
        }

        private Button CreateButton(string label, Vector2 position, Vector2 size, Font font)
        {
            var graphic = WarmPanel.Create(MenuCanvas.transform, label + " Button", position, size, Color.white);
            graphic.raycastTarget = true;
            var button = graphic.gameObject.AddComponent<Button>();
            button.targetGraphic = graphic;
            WorldSpaceUI.CreateText(button.transform, "Label", label, Vector2.zero, size - new Vector2(32, 16), 96, font);
            return button;
        }

        private void ChooseEnglish() => SelectLanguage(Language.English);
        private void ChooseKorean() => SelectLanguage(Language.Korean);
        public void SelectLanguage(Language language)
        {
            if (starting) return;
            Localization.SetLanguage(language);
            RefreshPresentation();
        }
        private void OnEnable()
        {
            Localization.Changed += RefreshPresentation;
            UiFont.Apply(MenuCanvas);
            BindButtons();
            RefreshPresentation();
            if (Application.isPlaying && group != null)
            {
                group.alpha = 0f;
                group.interactable = group.blocksRaycasts = false;
            }
        }
        private void OnDisable() => Localization.Changed -= RefreshPresentation;
        private void BindButtons()
        {
            if (StartButton == null) return;
            StartButton.onClick.RemoveListener(RequestBegin);
            StartButton.onClick.AddListener(RequestBegin);
            EnglishButton.onClick.RemoveListener(ChooseEnglish);
            EnglishButton.onClick.AddListener(ChooseEnglish);
            KoreanButton.onClick.RemoveListener(ChooseKorean);
            KoreanButton.onClick.AddListener(ChooseKorean);
        }
        public void RefreshPresentation()
        {
            if (MenuCanvas == null) return;
            koreanTitle.text = Localization.Current == Language.Korean ? Localization.Text("title_korean") : "";
            reference.text = Localization.Text("title_scripture");
            controls.text = Localization.Text(DesktopMode.IsActive ? "title_controls_desktop" : "title_controls_vr");
            StartButton.GetComponentInChildren<Text>().text = Localization.Text("start");
            Style(EnglishButton, Localization.Current == Language.English);
            Style(KoreanButton, Localization.Current == Language.Korean);
            Style(StartButton, true);
        }
        private static void Style(Button button, bool selected)
        {
            var colors = button.colors;
            colors.normalColor = selected ? WarmPanel.Gold : new Color(0.13f, 0.19f, 0.23f, 1f);
            colors.highlightedColor = new Color(1f, 0.88f, 0.62f);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = new Color(0.65f, 0.48f, 0.22f);
            colors.disabledColor = Color.gray;
            colors.fadeDuration = 0.15f;
            button.colors = colors;
            // Persistent outline distinguishes the chosen language from keyboard/ray hover.
            var outline = button.GetComponent<Outline>();
            if (outline == null) outline = button.gameObject.AddComponent<Outline>();
            outline.effectColor = WarmPanel.Gold;
            outline.effectDistance = new Vector2(3, -3);
            outline.enabled = selected;
            button.GetComponentInChildren<Text>().color = selected ? WarmPanel.Dark : Color.white;
        }

        public void RefreshPlacement()
        {
            if (MenuCanvas == null || head == null) return;
            const float distance = 2.1f;
            var camera = head.GetComponent<Camera>();
            if (!DesktopMode.IsActive || camera == null)
            {
                WorldSpaceUI.PlaceInFront(MenuCanvas.transform, head, distance);
                return;
            }
            // Fit the real mono frustum, rather than a reference resolution or a cached XR FOV.
            // Keep the authored size at ordinary landscape aspects; only shrink when necessary.
            var panel = (RectTransform)MenuCanvas.transform;
            Vector3 lower = camera.ViewportToWorldPoint(new Vector3(0f, 0f, distance));
            Vector3 upper = camera.ViewportToWorldPoint(new Vector3(1f, 1f, distance));
            Vector3 span = head.InverseTransformVector(upper - lower);
            float scale = Mathf.Min(0.002f, Mathf.Min(0.9f * Mathf.Abs(span.x) / panel.rect.width,
                0.9f * Mathf.Abs(span.y) / panel.rect.height));
            panel.localScale = Vector3.one * scale;
            panel.SetPositionAndRotation(camera.ViewportToWorldPoint(new Vector3(0.5f, 0.5f, distance)), head.rotation);
            MenuCanvas.worldCamera = camera;
        }

        private void LateUpdate()
        {
            // Start/sceneLoaded callbacks and window resizes can occur after initial placement.
            if (IsShowing && DesktopMode.IsActive) RefreshPlacement();
        }
        private void Start()
        {
            PrepareForSceneLoad();
            if (subtitle != null) subtitle.Clear();
            if (narration != null && narration.clip != null) narration.Play();
        }
        private void Update()
        {
            if (!IsShowing) return;
            if (settleTime < 1.5f && head != null)
            {
                settleTime += Time.unscaledDeltaTime;
                RefreshPlacement();
            }
            if (!starting && group != null)
            {
                group.alpha = Mathf.MoveTowards(group.alpha, 1f, Time.unscaledDeltaTime / 0.65f);
                // Ignore launch-time submit/click state until the menu is actually visible.
                group.interactable = group.blocksRaycasts = group.alpha >= 0.99f;
            }
            if (!allowKeyboardDebug || !DesktopMode.IsActive || Keyboard.current == null || starting) return;
            var keyboard = Keyboard.current;
            if (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.digit1Key.wasPressedThisFrame) ChooseEnglish();
            if (keyboard.rightArrowKey.wasPressedThisFrame || keyboard.digit2Key.wasPressedThisFrame) ChooseKorean();
            if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame)
                RequestBegin();
        }
        public void RequestBegin()
        {
            if (starting || !IsShowing) return;
            if (Application.isPlaying && group != null && group.alpha < 0.99f) return;
            starting = true;
            if (!Application.isPlaying) { Begin(); return; }
            StartCoroutine(FadeAndBegin());
        }
        private IEnumerator FadeAndBegin()
        {
            group.interactable = group.blocksRaycasts = false;
            while (group.alpha > 0f)
            {
                group.alpha = Mathf.MoveTowards(group.alpha, 0f, Time.unscaledDeltaTime / 0.3f);
                yield return null;
            }
            Begin();
        }
        // Immediate entry point retained for scene tooling, debug controls and existing flow tests.
        public void Begin()
        {
            if (shore == null) shore = FindAnyObjectByType<ShoreSceneController>();
            if (shore == null || !shore.BeginPreparation())
            {
                starting = false;
                if (group != null) { group.interactable = group.blocksRaycasts = true; group.alpha = 1f; }
                return;
            }
            if (MenuCanvas != null) MenuCanvas.gameObject.SetActive(false);
            if (subtitle != null) subtitle.Clear();
            if (narration != null) narration.Stop();
            if (DesktopMode.IsActive) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        }
    }
}
