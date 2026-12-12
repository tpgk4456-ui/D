using UnityEngine;

namespace EyesOnTheLight
{
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
    public sealed class HeadHitbox : MonoBehaviour
    {
        public Transform head;
        private Rigidbody body;

        private void Reset() => Configure();
        private void Awake() => Configure();

        public void Configure()
        {
            body = GetComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            CapsuleCollider capsule = GetComponent<CapsuleCollider>();
            capsule.isTrigger = true;
            capsule.radius = 0.2f;
            capsule.height = 0.5f;
            capsule.center = Vector3.zero;
            capsule.direction = 1;
        }

        private void OnEnable()
        {
            if (head != null) body.position = head.position;
        }

        private void FixedUpdate()
        {
            if (head != null) body.MovePosition(head.position);
        }

        private void OnTriggerEnter(Collider other) => HandleTriggerEnter(other);

        public void HandleTriggerEnter(Collider other)
        {
            IObstacle obstacle = other.GetComponentInParent<IObstacle>();
            obstacle?.OnHeadHit(this);
        }
    }
}
