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
                RoundedPanel.Create(MenuCanvas.transform, "Ivory Panel", Vector2.zero, new Vector2(1700, 1020), IdyllicTitleStyle.Ivory);
                // Hollow rings leave the ivory genuinely translucent over the scenery.
                RoundedPanel.Create(MenuCanvas.transform, "Leaf Border", Vector2.zero, new Vector2(1700, 1020),
                    IdyllicTitleStyle.Border, 48f, 6f);
                RoundedPanel.Create(MenuCanvas.transform, "Inner Highlight", Vector2.zero, new Vector2(1684, 1004),
                    IdyllicTitleStyle.InnerHighlight, 40f, 2f);
                CreateDecorations();
                var title = WorldSpaceUI.CreateText(MenuCanvas.transform, "Title", "Eyes on the Light",
                    new Vector2(0, 325), new Vector2(1620, 240), 144, font);
                title.color = IdyllicTitleStyle.Forest;
                var glow = title.gameObject.AddComponent<Shadow>();
                glow.effectColor = IdyllicTitleStyle.TitleGlow;
                glow.effectDistance = new Vector2(2f, -3f);
                koreanTitle = WorldSpaceUI.CreateText(MenuCanvas.transform, "Korean Title", "",
                    new Vector2(0, 155), new Vector2(1520, 104), 64, font);
                koreanTitle.color = IdyllicTitleStyle.Moss;
                reference = WorldSpaceUI.CreateText(MenuCanvas.transform, "Scripture", "",
                    new Vector2(0, 60), new Vector2(1520, 88), 52, font);
                reference.color = IdyllicTitleStyle.Moss;
                EnglishButton = CreateButton("English", new Vector2(-290, -105), new Vector2(540, 176), font);
                KoreanButton = CreateButton("한국어", new Vector2(290, -105), new Vector2(540, 176), font);
                StartButton = CreateButton("", new Vector2(0, -310), new Vector2(1120, 176), font);
                controls = WorldSpaceUI.CreateText(MenuCanvas.transform, "Controls", "",
                    new Vector2(0, -450), new Vector2(1520, 76), 44, font);
                controls.color = IdyllicTitleStyle.Hint;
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
            var graphic = RoundedPanel.Create(MenuCanvas.transform, label + " Button", position, size, Color.white, size.y * 0.5f);
            graphic.raycastTarget = true;
            var button = graphic.gameObject.AddComponent<Button>();
            button.targetGraphic = graphic;
            var shadow = graphic.gameObject.AddComponent<Shadow>();
            shadow.effectColor = IdyllicTitleStyle.ButtonShadow;
            shadow.effectDistance = new Vector2(0f, -5f);
            RoundedPanel.Create(button.transform, "Pill Border", Vector2.zero, size, IdyllicTitleStyle.Border, size.y * 0.5f, 3f);
            WorldSpaceUI.CreateText(button.transform, "Label", label, Vector2.zero, size - new Vector2(32, 16), 96, font);
            return button;
        }

        private void CreateDecorations()
        {
            var art = Resources.Load<IdyllicTitleArtwork>("IdyllicTitleArtwork");
            if (art == null) return;
            // The full title rect reaches y=445 and x=+/-810. Keep the top cluster
            // above it and the sprigs in the 40-unit side margins, including rotation.
            CreateDecoration("Top Left Leaf 1", art.LeafOne, new Vector2(-776, 476), new Vector2(86, 28), 12, IdyllicTitleStyle.Leaf);
            CreateDecoration("Top Left Leaf 2", art.LeafTwo, new Vector2(-816, 469), new Vector2(25, 34), -20, IdyllicTitleStyle.Forest);
            CreateDecoration("Top Left Leaf 3", art.LeafThree, new Vector2(-735, 480), new Vector2(46, 26), -12, IdyllicTitleStyle.LightLeaf);
            CreateDecoration("Top Left Blossom", art.Blossom, new Vector2(-721, 463), new Vector2(20, 20), 10, IdyllicTitleStyle.Blossom);
            // Controls end at x=760. Even the rotated lower leaves stay to their right.
            CreateDecoration("Bottom Right Leaf 1", art.LeafOne, new Vector2(803, -460), new Vector2(54, 62), -20, IdyllicTitleStyle.Leaf);
            CreateDecoration("Bottom Right Leaf 2", art.LeafTwo, new Vector2(792, -418), new Vector2(34, 54), 16, IdyllicTitleStyle.Forest);
            CreateDecoration("Bottom Right Leaf 3", art.LeafThree, new Vector2(806, -382), new Vector2(42, 38), -15, IdyllicTitleStyle.LightLeaf);
            CreateDecoration("Bottom Right Blossom", art.Blossom, new Vector2(816, -483), new Vector2(20, 20), -10, IdyllicTitleStyle.Blossom);
            for (int side = -1; side <= 1; side += 2)
            {
                string name = side < 0 ? "Left Title Sprig" : "Right Title Sprig";
                CreateDecoration(name + " Leaf 1", art.LeafTwo, new Vector2(side * 826, 310), new Vector2(16, 34), side * 10, IdyllicTitleStyle.Leaf);
                CreateDecoration(name + " Leaf 2", art.LeafOne, new Vector2(side * 826, 345), new Vector2(16, 34), -side * 10, IdyllicTitleStyle.LightLeaf);
                CreateDecoration(name + " Blossom", art.Blossom, new Vector2(side * 827, 330), new Vector2(12, 12), 0, IdyllicTitleStyle.Blossom);
            }
        }

        private void CreateDecoration(string name, Texture texture, Vector2 position, Vector2 size, float angle, Color tint)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(RawImage));
            root.transform.SetParent(MenuCanvas.transform, false);
            var image = root.GetComponent<RawImage>();
            image.rectTransform.anchoredPosition = position;
            image.rectTransform.sizeDelta = size;
            image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
            image.texture = texture; // Persistent asset reference; no generated sprites or textures.
            image.color = tint;
            image.raycastTarget = false;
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
            Style(StartButton, false, true);
        }
        private static void Style(Button button, bool selected, bool start = false)
        {
            var colors = button.colors;
            colors.normalColor = start ? IdyllicTitleStyle.SunGold : selected ? IdyllicTitleStyle.Chosen : IdyllicTitleStyle.Unchosen;
            colors.highlightedColor = start ? IdyllicTitleStyle.SunHover : selected ? IdyllicTitleStyle.ChosenHover : IdyllicTitleStyle.UnchosenHover;
            colors.selectedColor = start ? IdyllicTitleStyle.SunFocus : selected ? IdyllicTitleStyle.ChosenFocus : IdyllicTitleStyle.UnchosenFocus;
            colors.pressedColor = start ? IdyllicTitleStyle.SunPressed : selected ? IdyllicTitleStyle.ChosenPressed : IdyllicTitleStyle.UnchosenPressed;
            colors.disabledColor = selected ? IdyllicTitleStyle.ChosenPressed : IdyllicTitleStyle.Disabled;
            colors.fadeDuration = 0.15f;
            button.colors = colors;
            // Persistent outline distinguishes the chosen language from keyboard/ray hover.
            var outline = button.GetComponent<Outline>();
            if (outline == null) outline = button.gameObject.AddComponent<Outline>();
            outline.effectColor = IdyllicTitleStyle.SelectionOutline;
            outline.effectDistance = new Vector2(3, -3);
            outline.enabled = selected && !start;
            button.GetComponentInChildren<Text>().color = selected && !start ? Color.white : IdyllicTitleStyle.Forest;
            if (start)
            {
                var shadow = button.GetComponent<Shadow>();
                shadow.effectColor = IdyllicTitleStyle.StartShadow;
                shadow.effectDistance = new Vector2(0f, -10f);
            }
        }

        public void RefreshPlacement()
        {
            if (MenuCanvas == null || head == null) return;
            const float distance = 2.1f;
            var camera = head.GetComponent<Camera>();
            if (!DesktopMode.IsActive || camera == null)
            {
                WorldSpaceUI.PlaceInFront(MenuCanvas.transform, head, HeadsetUiMaterial.IsHeadset ? 1.6f : distance);
                if (HeadsetUiMaterial.IsHeadset)
                {
                    MenuCanvas.transform.localScale = Vector3.one * HeadsetScale;
                    HeadsetUiMaterial.Apply(MenuCanvas);
                    MenuCanvas.transform.position = AboveGround(MenuCanvas.transform.position);
                }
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

        // Headset: 1700 x 1020 units occupy about 1.6 x 1.0 metres at 1.6 metres.
        private const float HeadsetScale = 0.00095f;
        private bool following;

        private Vector3 AboveGround(Vector3 position)
        {
            float ground = head.root.position.y;
            if (shore != null && shore.walkArea != null && shore.walkArea.TryGround(position, out var sand))
                ground = Mathf.Max(ground, sand.y);
            float halfHeight = ((RectTransform)MenuCanvas.transform).rect.height * 0.5f * MenuCanvas.transform.lossyScale.y;
            position.y = Mathf.Max(position.y, ground + halfHeight + 0.15f);
            return position;
        }

        // The scene starts while the headset is still being picked up, so one early placement can leave
        // the menu at desk height. Stay put while the player aims; glide back once it is well out of place.
        private void FollowHeadset()
        {
            if (head == null || starting) return;
            Transform panel = MenuCanvas.transform;
            Vector3 position = panel.position;
            Quaternion rotation = panel.rotation;
            RefreshPlacement();
            Vector3 targetPosition = panel.position;
            Quaternion targetRotation = panel.rotation;
            float distance = Vector3.Distance(position, targetPosition);
            float angle = Vector3.Angle(position - head.position, targetPosition - head.position);
            if (angle > 40f || Mathf.Abs(position.y - targetPosition.y) > 0.25f || (angle < 10f && distance > 0.6f)) following = true;
            if (distance < 0.03f) following = false;
            float blend = following ? 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime) : 0f;
            panel.SetPositionAndRotation(Vector3.Lerp(position, targetPosition, blend),
                Quaternion.Slerp(rotation, targetRotation, blend));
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
            else if (DesktopMode.HeadsetAvailable() && !DesktopMode.IsActive) FollowHeadset();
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
