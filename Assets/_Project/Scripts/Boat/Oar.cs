using UnityEngine;
using EyesOnTheLight.Flow;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace EyesOnTheLight.Boat
{
    [RequireComponent(typeof(BoxCollider), typeof(XRGrabInteractable))]
    public sealed class Oar : MonoBehaviour
    {
        public BoatProgress boatProgress;
        public Transform boat;
        public Transform trackingSpace;
        private XRGrabInteractable grab;
        private Transform sampledHand;
        private Vector3 previous;
        private float audioCooldown;

        private void Awake() => ConfigureGrab();
        private void ConfigureGrab()
        {
            grab = GetComponent<XRGrabInteractable>();
            grab.throwOnDetach = false;
            Rigidbody body = GetComponent<Rigidbody>();
            body.useGravity = false;
            body.isKinematic = true;
        }

        public void Configure(BoatProgress progress, Transform boatTransform, Transform space = null)
        {
            boatProgress = progress;
            boat = boatTransform;
            trackingSpace = space != null ? space : boatTransform;
            sampledHand = null;
            ConfigureGrab();
        }

        private void Update() => Step(Time.deltaTime);
        public void Step(float dt)
        {
            audioCooldown = Mathf.Max(0f, audioCooldown - dt);
            if (grab == null) ConfigureGrab();
            if (!grab.isSelected || grab.interactorsSelecting.Count == 0 || dt <= 0f)
            { sampledHand = null; return; }
            // Use the controller/interactor, not its attach point, which can follow the oar itself.
            Transform hand = grab.interactorsSelecting[0].transform;
            Vector3 point = trackingSpace != null ? trackingSpace.InverseTransformPoint(hand.position) : hand.position;
            if (sampledHand == hand)
            {
                Vector3 delta = point - previous;
                Vector3 velocity = (trackingSpace != null ? trackingSpace.TransformVector(delta) : delta) / dt;
                ApplyHandVelocity(velocity, dt);
            }
            sampledHand = hand;
            previous = point;
        }

        public void ApplyHandVelocity(Vector3 velocity, float dt)
        {
            if (boatProgress == null || boat == null) return;
            float pullSpeed = Mathf.Max(0f, Vector3.Dot(velocity, -boat.forward));
            boatProgress.Model.AddPull(pullSpeed, dt);
            if (!boatProgress.Model.Paused && pullSpeed > 0.25f && audioCooldown <= 0f)
            { GameAudio.Play("oar_stroke", transform.position); audioCooldown = 0.75f; }
        }

        private void OnDisable() => sampledHand = null;
    }
}
