using UnityEngine;

namespace EyesOnTheLight.Flow
{
    /// <summary>Small local-space bob/rock/pulse, independent of physics and obstacle gameplay.</summary>
    public sealed class DecorativeMotion : MonoBehaviour
    {
        public float period = 2.4f;
        public float height = 0.06f;
        public float scalePulse;
        public Vector3 rotation = new Vector3(2f, 0f, 3f);
        public float phase;
        private Vector3 restPosition, restScale;
        private Quaternion restRotation;

        private void OnEnable()
        {
            restPosition = transform.localPosition;
            restScale = transform.localScale;
            restRotation = transform.localRotation;
        }

        private void Update()
        {
            float wave = Mathf.Sin(Time.time * (2f * Mathf.PI / Mathf.Max(0.1f, period)) + phase);
            transform.localPosition = restPosition + Vector3.up * (height * wave);
            transform.localScale = restScale * (1f + scalePulse * wave);
            transform.localRotation = restRotation * Quaternion.Euler(rotation * wave);
        }

        private void OnDisable()
        {
            transform.localPosition = restPosition;
            transform.localScale = restScale;
            transform.localRotation = restRotation;
        }
    }
}
