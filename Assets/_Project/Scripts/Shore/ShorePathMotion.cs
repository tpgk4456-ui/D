using UnityEngine;

namespace EyesOnTheLight.Shore
{
    public sealed class ShorePathMotion : MonoBehaviour
    {
        public ShoreSceneController shore;
        public Vector3[] path;
        public float speed = 0.12f;
        public bool loop;
        public Vector3 localForward = Vector3.forward;
        private int next = 1;
        private int direction = 1;

        private void Update()
        {
            if (shore == null || !shore.CanExplore || path == null || path.Length < 2 || next >= path.Length) return;
            Vector3 delta = path[next] - transform.position;
            transform.position = Vector3.MoveTowards(transform.position, path[next], speed * Time.deltaTime);
            delta.y = 0;
            if (delta.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.Slerp(transform.rotation,
                    Quaternion.LookRotation(delta) * Quaternion.Inverse(Quaternion.LookRotation(localForward)), Time.deltaTime);
            if ((transform.position - path[next]).sqrMagnitude > 0.001f) return;
            next += direction;
            if (!loop) return;
            if (next == path.Length) { direction = -1; next = path.Length - 2; }
            else if (next < 0) { direction = 1; next = 1; }
        }
    }
}
