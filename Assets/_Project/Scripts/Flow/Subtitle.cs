using UnityEngine;
using UnityEngine.UI;

namespace EyesOnTheLight.Flow
{
    public sealed class Subtitle : MonoBehaviour
    {
        public Transform head;
        [Min(0.1f)] public float distance = 2f;
        [Min(0f)] public float followSpeed = 5f;
        public float verticalOffset = -0.35f;
        public string CurrentText => label != null ? label.text : string.Empty;
        [SerializeField] private Canvas canvas;
        [SerializeField] private Text label;
        private bool placed;
        private float remaining;
        private string localizedKey;

        private void OnEnable() { UiFont.Apply(canvas); Localization.Changed -= RefreshLanguage; Localization.Changed += RefreshLanguage; }
        private void OnDisable() => Localization.Changed -= RefreshLanguage;
        private void RefreshLanguage() { if (this == null) { Localization.Changed -= RefreshLanguage; return; } if (label != null && localizedKey != null) label.text = Localization.Text(localizedKey); }

        public void Configure(Transform cameraHead, Font font = null)
        {
            Localization.Changed -= RefreshLanguage;
            Localization.Changed += RefreshLanguage;
            head = cameraHead;
            if (canvas == null)
            {
                canvas = WorldSpaceUI.CreateCanvas("Subtitles", transform, new Vector2(1200f, 300f),
                    head != null ? head.GetComponent<Camera>() : null);
                label = WorldSpaceUI.CreateText(canvas.transform, "Subtitle", string.Empty, Vector2.zero,
                    new Vector2(1200f, 300f), 56, font);
            }
            UiFont.Apply(canvas, font);
            placed = false;
            Follow(0f);
        }
        private void OnDestroy() => Localization.Changed -= RefreshLanguage;

        public void Show(string text, float duration = 0f)
        {
            localizedKey = null;
            if (canvas == null) Configure(head != null ? head : Camera.main != null ? Camera.main.transform : null);
            label.text = text ?? string.Empty;
            remaining = Mathf.Max(0f, duration);
        }
        public void ShowKey(string key, float duration = 0f)
        {
            Show(Localization.Text(key), duration);
            localizedKey = key;
        }

        public void Clear() { localizedKey = null; if (label != null) label.text = string.Empty; remaining = 0f; }

        private void LateUpdate()
        {
            Follow(Time.unscaledDeltaTime);
            if (remaining <= 0f) return;
            remaining = Mathf.Max(0f, remaining - Time.unscaledDeltaTime);
            if (remaining == 0f) Clear();
        }

        public void Follow(float dt)
        {
            if (head == null && Camera.main != null) head = Camera.main.transform;
            if (head == null || canvas == null) return;
            Quaternion target = head.rotation;
            Quaternion rotation = placed
                ? Quaternion.Slerp(canvas.transform.rotation, target, 1f - Mathf.Exp(-followSpeed * Mathf.Max(0f, dt)))
                : target;
            canvas.transform.rotation = rotation;
            Vector3 position = head.position + rotation * (Vector3.forward * distance + Vector3.up * verticalOffset);
            canvas.transform.position = placed
                ? Vector3.Lerp(canvas.transform.position, position, 1f - Mathf.Exp(-followSpeed * Mathf.Max(0f, dt)))
                : position;
            canvas.worldCamera = head.GetComponent<Camera>();
            placed = true;
        }
    }
}
