using System.Collections.Generic;
using EyesOnTheLight.Flow;
using UnityEngine;
using UnityEngine.UI;

namespace EyesOnTheLight.Story
{
    public sealed class QuestLog : MonoBehaviour
    {
        public QuestLogModel Model { get; } = new QuestLogModel();
        public Transform head;
        public Transform leftWrist;
        public Vector3 localPalmNormal = Vector3.up;
        public bool IsVisible { get; private set; }
        private Canvas wristCanvas, desktopCanvas;
        private readonly List<Text> wristRows = new List<Text>(), desktopRows = new List<Text>();
        private float updateVisibility;
        private bool dirty = true;
        private EyesOnTheLight.Core.WristReadModel wristRead;
        private DialogueBox dialogue;

        private void Awake() => Model.OnChanged += Changed;
        private void OnEnable() { Localization.Changed -= Refresh; Localization.Changed += Refresh; }
        private void OnDestroy()
        {
            Localization.Changed -= Refresh;
            Model.OnChanged -= Changed;
            // The wrist canvas is reparented to the controller, outside this component's hierarchy.
            if (wristCanvas == null) return;
            if (Application.isPlaying) Destroy(wristCanvas.gameObject);
            else DestroyImmediate(wristCanvas.gameObject);
        }
        private void Changed(Quest quest)
        {
            updateVisibility = 3f; dirty = true;
            if (quest.State == QuestState.Done) GameAudio.Ui("quest_done");
        }
        public void Configure(Transform cameraHead, Transform wrist = null)
        {
            Localization.Changed -= Refresh;
            Localization.Changed += Refresh;
            head = cameraHead;
            leftWrist = wrist;
            dirty = true;
        }
        public static bool IsPalmFacingHead(Vector3 palmNormal, Vector3 directionToHead) =>
            palmNormal.sqrMagnitude > 0 && directionToHead.sqrMagnitude > 0 &&
            Vector3.Dot(palmNormal.normalized, directionToHead.normalized) > 0.6f;

        private void LateUpdate()
        {
            bool headset = HeadsetUiMaterial.IsHeadset;
            if (headset && dialogue == null) dialogue = FindAnyObjectByType<DialogueBox>();
            bool dialogueOpen = headset && dialogue != null && dialogue.IsOpen;
            if (!dialogueOpen) updateVisibility = Mathf.Max(0, updateVisibility - Time.unscaledDeltaTime);
            if (head == null && Camera.main != null) head = Camera.main.transform;
            if (leftWrist == null && head != null)
                foreach (Transform child in head.root.GetComponentsInChildren<Transform>(true))
                    if (child.name == "Left Controller") { leftWrist = child; break; }
            if (dirty || (DesktopMode.IsActive && desktopCanvas == null)) Refresh();
            bool hasQuests = Model.Quests.Count > 0;
            bool desktop = DesktopMode.IsActive;
            bool wrist = !desktop && hasQuests && leftWrist != null && head != null &&
                (updateVisibility > 0 || IsPalmFacingHead(leftWrist.TransformDirection(localPalmNormal), head.position - leftWrist.position));
            if (headset)
            {
                bool readable = false;
                if (leftWrist != null && head != null)
                {
                    Vector3 toWrist = leftWrist.position - head.position;
                    readable = wristRead.Step(IsPalmFacingHead(leftWrist.TransformDirection(localPalmNormal), -toWrist),
                        toWrist.magnitude, -toWrist.y, Vector3.Angle(head.forward, toWrist), dialogueOpen, Time.unscaledDeltaTime);
                }
                else wristRead = default;
                wrist = hasQuests && head != null && leftWrist != null && !dialogueOpen && (readable || updateVisibility > 0f);
                HeadsetUiMaterial.Apply(wristCanvas);
            }
            if (desktopCanvas != null) desktopCanvas.gameObject.SetActive(desktop && hasQuests);
            if (wristCanvas != null)
            {
                wristCanvas.gameObject.SetActive(wrist);
                if (leftWrist != null)
                {
                    wristCanvas.transform.SetParent(leftWrist, false);
                    wristCanvas.transform.localPosition = new Vector3(0, 0.08f, 0.02f);
                    wristCanvas.transform.localRotation = Quaternion.Euler(90, 0, 0);
                    // Updates stay readable for three seconds even if the palm is currently turned away.
                    if (updateVisibility > 0 && head != null)
                        wristCanvas.transform.rotation = Quaternion.LookRotation(wristCanvas.transform.position - head.position, head.up);
                    wristCanvas.worldCamera = head != null ? head.GetComponent<Camera>() : null;
                }
            }
            IsVisible = desktop ? hasQuests : wrist;
        }
        private void Refresh()
        {
            if (this == null) { Localization.Changed -= Refresh; return; }
            dirty = false;
            if (wristCanvas == null)
            {
                wristCanvas = CreateView("Wrist Quests", false);
                wristCanvas.transform.localScale = Vector3.one * 0.00045f;
            }
            // A screen-space canvas is created only when actually using desktop mode.
            if (DesktopMode.IsActive && desktopCanvas == null) desktopCanvas = CreateView("Desktop Quests", true);
            FillRows(wristCanvas, wristRows, 48);
            if (desktopCanvas != null) FillRows(desktopCanvas, desktopRows, 24);
        }
        // Camera.Render excludes overlay canvases. Snapshots use the same desktop quest view on the player camera.
        public void PrepareForCapture(Camera camera)
        {
            Refresh();
            if (desktopCanvas == null) desktopCanvas = CreateView("Desktop Quests", true);
            FillRows(desktopCanvas, desktopRows, 24);
            if (wristCanvas != null) wristCanvas.gameObject.SetActive(false);
            desktopCanvas.renderMode = RenderMode.ScreenSpaceCamera;
            desktopCanvas.worldCamera = camera;
            desktopCanvas.planeDistance = camera.nearClipPlane + 0.05f;
            desktopCanvas.gameObject.SetActive(Model.Quests.Count > 0);
            IsVisible = Model.Quests.Count > 0;
        }
        private Canvas CreateView(string name, bool desktop)
        {
            Vector2 size = desktop ? new Vector2(560, 90 + Model.Quests.Count * 64) : new Vector2(1000, 120 + Model.Quests.Count * 100);
            Canvas canvas = WorldSpaceUI.CreateCanvas(name, transform, size, null);
            var group = canvas.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            Transform panel = canvas.transform;
            if (desktop)
            {
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 20;
                canvas.transform.localScale = Vector3.one;
                var scaler = canvas.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.matchWidthOrHeight = 0.5f;
                var root = new GameObject("Quest Panel", typeof(RectTransform));
                root.transform.SetParent(canvas.transform, false);
                var rect = root.GetComponent<RectTransform>();
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
                rect.anchoredPosition = new Vector2(24, -24);
                rect.sizeDelta = size;
                panel = rect;
            }
            StoryPanel.Image(panel, "Backdrop", Vector2.zero, size, StoryPanel.Backdrop);
            Text title = WorldSpaceUI.CreateText(panel, "Quest Heading", Localization.Text("quests"),
                new Vector2(0, size.y / 2 - (desktop ? 36 : 50)), new Vector2(size.x - 48, desktop ? 40 : 80), desktop ? 30 : 48);
            title.alignment = TextAnchor.MiddleLeft;
            title.color = StoryPanel.Warm;
            // Top-left desktop panel's children use a centred coordinate system within the panel.
            if (desktop)
            {
                var rect = (RectTransform)panel;
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = new Vector2(24 + size.x / 2, -24 - size.y / 2);
            }
            canvas.gameObject.SetActive(false);
            return canvas;
        }
        private void FillRows(Canvas canvas, List<Text> rows, int fontSize)
        {
            Transform panel = canvas.renderMode == RenderMode.WorldSpace ? canvas.transform : canvas.transform.Find("Quest Panel");
            bool wrist = canvas.renderMode == RenderMode.WorldSpace;
            Vector2 size = wrist ? new Vector2(1000, 120 + Model.Quests.Count * 100) : new Vector2(560, 90 + Model.Quests.Count * 64);
            ((RectTransform)panel).sizeDelta = size;
            if (canvas.renderMode != RenderMode.WorldSpace)
                ((RectTransform)panel).anchoredPosition = new Vector2(24 + size.x / 2, -24 - size.y / 2);
            ((RectTransform)panel.Find("Backdrop")).sizeDelta = size;
            var heading = panel.Find("Quest Heading").GetComponent<Text>();
            heading.text = Localization.Text("quests");
            heading.rectTransform.anchoredPosition = new Vector2(0, size.y / 2 - (wrist ? 50 : 36));
            while (rows.Count < Model.Quests.Count)
                rows.Add(WorldSpaceUI.CreateText(panel, "Quest " + rows.Count, "", Vector2.zero, new Vector2(size.x - 48, wrist ? 92 : 56), fontSize));
            for (int i = 0; i < rows.Count; i++)
            {
                Quest quest = Model.Quests[i];
                Text text = rows[i];
                text.rectTransform.anchoredPosition = new Vector2(0, size.y / 2 - (wrist ? 160 : 92) - i * (wrist ? 100 : 64));
                text.alignment = TextAnchor.MiddleLeft;
                text.supportRichText = false;
                text.text = Localization.Format("quest_progress", quest.State == QuestState.Done ? "✓" : "·",
                    Localization.Resolve(quest.Title), quest.Progress, quest.Target,
                    quest.Optional ? Localization.Text("quest_optional") : "",
                    quest.State == QuestState.Locked ? Localization.Text("quest_locked") : "");
                text.color = quest.State == QuestState.Done ? StoryPanel.Done :
                    quest.State == QuestState.Locked ? StoryPanel.Muted : Color.white;
            }
        }
        private void OnDisable()
        {
            Localization.Changed -= Refresh;
            if (wristCanvas != null) wristCanvas.gameObject.SetActive(false);
            if (desktopCanvas != null) desktopCanvas.gameObject.SetActive(false);
            IsVisible = false;
        }
    }
}
