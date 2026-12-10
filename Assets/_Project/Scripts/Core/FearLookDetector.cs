using System.Collections.Generic;
using UnityEngine;

namespace EyesOnTheLight
{
    public sealed class FearLookDetector : MonoBehaviour
    {
        public Transform head;
        private readonly HashSet<Transform> threats = new HashSet<Transform>();
        public event System.Action OnFearLook;
        private bool wasFearLook;
        public void Sample()
        {
            bool fear = IsFearLook;
            if (fear && !wasFearLook) OnFearLook?.Invoke();
            wasFearLook = fear;
        }

        public bool IsFearLook
        {
            get
            {
                if (head == null) return false;
                // Using forward instead of Euler angles also handles head roll and angle wrapping.
                float down = Vector3.Dot(head.forward, Vector3.down);
                float threshold = Mathf.Sin(45f * Mathf.Deg2Rad);
                if (down > threshold && !Mathf.Approximately(down, threshold)) return true;
                foreach (Transform threat in threats)
                {
                    if (threat == null || !threat.gameObject.activeInHierarchy) continue;
                    Vector3 direction = threat.position - head.position;
                    if (direction.sqrMagnitude > 0f && Vector3.Angle(head.forward, direction) < 25f) return true;
                }
                return false;
            }
        }

        public void RegisterThreat(Transform threat)
        {
            if (threat != null) threats.Add(threat);
        }

        public void UnregisterThreat(Transform threat)
        {
            if (!ReferenceEquals(threat, null)) threats.Remove(threat);
        }
    }
}
