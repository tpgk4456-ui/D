using UnityEngine;

namespace EyesOnTheLight.Obstacles
{
    [RequireComponent(typeof(SphereCollider), typeof(Rigidbody))]
    public sealed class HandDeflector : MonoBehaviour
    {
        public Vector3 Velocity { get; private set; }
        public float Speed => Velocity.magnitude;
        private Transform trackingSpace;
        private Vector3 previous;
        private bool sampled;

        public void Configure(Transform space)
        {
            trackingSpace = space;
            sampled = false;
            Velocity = Vector3.zero;
            var sphere = GetComponent<SphereCollider>();
            sphere.isTrigger = true;
            sphere.radius = 0.15f;
            var body = GetComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        }

        private void FixedUpdate() => Sample(Time.fixedDeltaTime);

        public void Sample(float dt)
        {
            if (dt <= 0f) return;
            Vector3 position = trackingSpace != null
                ? trackingSpace.InverseTransformPoint(transform.position) : transform.position;
            Vector3 delta = sampled ? position - previous : Vector3.zero;
            Velocity = (trackingSpace != null ? trackingSpace.TransformVector(delta) : delta) / dt;
            previous = position;
            sampled = true;
        }

        private void OnEnable() { sampled = false; Velocity = Vector3.zero; }
        private void OnTriggerEnter(Collider other) => HandleTrigger(other);
        private void OnTriggerStay(Collider other) => HandleTrigger(other);

        public void HandleTrigger(Collider other)
        {
            if (other == null) return;
            FlyingDebris debris = other.GetComponentInParent<FlyingDebris>();
            if (debris != null) debris.TryDeflect(Velocity, transform.position);
        }
    }
}
