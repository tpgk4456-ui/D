using UnityEngine;

namespace EyesOnTheLight.Boat
{
    /// <summary>Distance is the single source of truth; hull rocking never steers the route.</summary>
    // After all Update simulation, before head-relative panels' default-order LateUpdate.
    [DefaultExecutionOrder(-50)]
    public sealed class BoatTravel : MonoBehaviour
    {
        public BoatProgress progress;
        [SerializeField] private Vector3 startPosition;
        [SerializeField] private Vector3 startForward = Vector3.forward;
        [SerializeField] private bool configured;
        public Vector3 StartPosition => startPosition;
        public Vector3 StartForward => startForward;

        public void Configure(BoatProgress source)
        {
            progress = source;
            startPosition = transform.position;
            startForward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            if (startForward.sqrMagnitude < 0.001f) startForward = Vector3.forward;
            configured = true;
        }

        private void LateUpdate() => Apply();
        public void Apply()
        {
            if (!configured) Configure(progress != null ? progress : GetComponent<BoatProgress>());
            if (progress != null) transform.position = startPosition + startForward * progress.Distance;
        }
    }
}
