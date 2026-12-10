using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace EyesOnTheLight.Flow
{
    /// <summary>Code-created uGUI shared by the title, subtitles and results. Supply a Korean font in Configure.</summary>
    public static class WorldSpaceUI
    {
        public static Canvas CreateCanvas(string name, Transform parent, Vector2 size, Camera camera,
            bool interactive = false)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(Canvas));
            root.transform.SetParent(parent, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = camera;
            root.GetComponent<RectTransform>().sizeDelta = size;
            root.transform.localScale = Vector3.one * 0.002f;
            root.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 2f;
            if (interactive)
            {
                root.AddComponent<TrackedDeviceGraphicRaycaster>();
                EnsureEventSystem();
            }
            return canvas;
        }

        public static void EnsureEventSystem()
        {
            EventSystem system = Object.FindAnyObjectByType<EventSystem>();
            if (system == null)
                system = new GameObject("XR UI Event System", typeof(EventSystem)).GetComponent<EventSystem>();
            foreach (BaseInputModule module in system.GetComponents<BaseInputModule>())
                if (!(module is XRUIInputModule)) module.enabled = false;
            XRUIInputModule xrModule = system.GetComponent<XRUIInputModule>();
            if (xrModule == null) xrModule = system.gameObject.AddComponent<XRUIInputModule>();
            xrModule.enabled = true;
        }

        public static Text CreateText(Transform parent, string name, string value, Vector2 position,
            Vector2 size, int fontSize, Font font = null)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            root.transform.SetParent(parent, false);
            var rect = root.GetComponent<RectTransform>();
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            var text = root.GetComponent<Text>();
            text.font = font != null ? font : DefaultFont();
            text.fontSize = fontSize;
            text.resizeTextForBestFit = false;
            text.lineSpacing = 1.08f;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.text = value;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.raycastTarget = false;
            return text;
        }

        public static Button CreateButton(Transform parent, string label, Vector2 position,
            UnityAction onClick, Font font = null)
        {
            var root = new GameObject(label + " Button", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            root.transform.SetParent(parent, false);
            var rect = root.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(360f, 110f);
            rect.anchoredPosition = position;
            var image = root.GetComponent<Image>();
            image.color = new Color(0.08f, 0.18f, 0.28f, 0.95f);
            var button = root.GetComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(onClick);
            Text text = CreateText(root.transform, "Label", "", Vector2.zero, rect.sizeDelta, 44, font);
            text.gameObject.AddComponent<LocalizedLabel>().Bind(label);
            return button;
        }

        public static void PlaceInFront(Transform panel, Transform head, float distance = 2f)
        {
            if (head == null) return;
            Vector3 forward = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
            panel.position = head.position + forward * distance;
            panel.rotation = Quaternion.LookRotation(forward, Vector3.up);
        }
    
        public static Font DefaultFont() => UiFont.Default;
    }
}
