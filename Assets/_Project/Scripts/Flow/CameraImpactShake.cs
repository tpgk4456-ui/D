using EyesOnTheLight.Obstacles;
using UnityEngine;

namespace EyesOnTheLight.Flow
{
    /// <summary>Short, millimetre-scale impulse on Camera Offset; tracked head pose remains owned by XR.</summary>
    [DefaultExecutionOrder(-150)]
    public sealed class CameraImpactShake : MonoBehaviour
    {
        private Vector3 applied;
        private float remaining, amplitude;
        private void OnEnable() => ObstacleEvents.OnCameraShake += Shake;
        private void Shake(float strength) { amplitude = Mathf.Min(0.012f, strength * 0.05f); remaining = 0.18f; }
        private void Update() { transform.localPosition -= applied; applied = Vector3.zero; }
        private void LateUpdate()
        {
            if (remaining <= 0f) return;
            remaining = Mathf.Max(0f, remaining - Time.deltaTime);
            applied = new Vector3(Mathf.Sin(remaining * 160f), Mathf.Sin(remaining * 110f), 0f)
                * (amplitude * remaining / 0.18f);
            transform.localPosition += applied;
        }
        private void OnDisable()
        {
            ObstacleEvents.OnCameraShake -= Shake;
            transform.localPosition -= applied; applied = Vector3.zero; remaining = 0f;
        }
    }
}
