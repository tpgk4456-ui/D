using UnityEngine;

namespace EyesOnTheLight.Shore
{
    public sealed class ShoreDisciple : MonoBehaviour
    {
        public Transform head;
        private void Update()
        {
            if (head == null) return;
            Vector3 away = transform.position - head.position; // Models face local -Z.
            away.y = 0;
            if (away.sqrMagnitude < 0.01f || away.sqrMagnitude > 25f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation,
                Quaternion.LookRotation(away), 35f * Time.deltaTime);
        }
    }
}
