using UnityEngine;

namespace EyesOnTheLight.Flow
{
    /// <summary>A short hand-of-light cue placed relative to the current head after each rescue.</summary>
    public sealed class RescueHandEffect : MonoBehaviour
    {
        public Transform head;
        public GameObject handVisual;
        public float duration = 1.5f;
        private float remaining;

        public void Show()
        {
            if (handVisual == null || head == null) return;
            Vector3 forward = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
            transform.SetPositionAndRotation(head.position + forward * 0.7f - Vector3.up * 0.3f,
                Quaternion.LookRotation(forward));
            remaining = duration;
            handVisual.SetActive(true);
        }

        private void Update()
        {
            if (remaining <= 0f) return;
            remaining -= Time.deltaTime;
            if (remaining <= 0f && handVisual != null) handVisual.SetActive(false);
        }
    }
}
