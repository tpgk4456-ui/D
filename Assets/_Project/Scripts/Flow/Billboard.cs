using UnityEngine;

namespace EyesOnTheLight.Flow
{
    /// <summary>Keeps a quad (e.g. the halo behind Jesus) facing the main camera.</summary>
    public sealed class Billboard : MonoBehaviour
    {
        public bool yAxisOnly;
        private Camera cached;

        private void LateUpdate()
        {
            if (cached == null || !cached.isActiveAndEnabled) cached = Camera.main;
            FaceCamera(cached);
        }

        // Snapshot renders in EditMode, where LateUpdate never runs.
        public void FaceCamera(Camera camera)
        {
            if (camera == null) return;
            Vector3 away = transform.position - camera.transform.position;
            if (yAxisOnly) away.y = 0f;
            if (away.sqrMagnitude > 1e-6f) transform.rotation = Quaternion.LookRotation(away, Vector3.up);
        }
    }
}
