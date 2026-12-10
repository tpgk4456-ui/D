using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace EyesOnTheLight.Shore
{
    public enum ShoreItemKind { Oar, Basket, Net }

    public sealed class ShoreItem : XRGrabInteractable
    {
        public ShoreSceneController shore;
        public ShoreItemKind kind;
        public int oarId;
        public bool Locked { get; private set; }
        public bool DesktopHeld { get; private set; }
        public bool IsHeld => DesktopHeld || isSelected;
        public bool CanPickUp => isActiveAndEnabled && !Locked && !IsHeld && shore != null && shore.CanExplore;
        private Vector3 home;
        private Quaternion homeRotation;
        private Rigidbody body;

        protected override void Awake()
        {
            base.Awake();
            body = GetComponent<Rigidbody>();
            home = transform.position;
            homeRotation = transform.rotation;
            // Repair already-built scenes as well as newly authored props.
            throwOnDetach = false;
            forceGravityOnDetach = true;
            movementType = MovementType.Kinematic;
            body.linearDamping = 0.6f;
            body.angularDamping = 1.5f;
            body.maxDepenetrationVelocity = 1f;
            RestAtHome();
        }

        public override bool IsSelectableBy(IXRSelectInteractor interactor) =>
            !Locked && !DesktopHeld && shore != null && shore.CanExplore && base.IsSelectableBy(interactor);

        protected override void OnSelectEntered(SelectEnterEventArgs args)
        {
            base.OnSelectEntered(args);
            if (!(args.interactorObject is XRSocketInteractor)) shore.ItemPickedUp(this);
        }

        protected override void SetupRigidbodyDrop(Rigidbody rigidbody)
        {
            // XRI restores the pre-grab kinematic/gravity values here, including on disable.
            base.SetupRigidbodyDrop(rigidbody);
            if (Locked) SetResting();
            else if (!isSelected) EnableDropPhysics();
        }

        private void EnableDropPhysics()
        {
            body.isKinematic = false;
            body.useGravity = true;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.linearDamping = 0.6f;
            body.angularDamping = 1.5f;
            body.WakeUp();
        }

        private void SetResting()
        {
            if (!body.isKinematic)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }
            body.isKinematic = true;
            body.useGravity = false;
        }

        private void RestAtHome()
        {
            SetResting();
            transform.SetPositionAndRotation(home, homeRotation);
        }

        public bool PickUpDesktop()
        {
            if (!CanPickUp) return false;
            DesktopHeld = true;
            SetResting();
            shore.ItemPickedUp(this);
            return kind != ShoreItemKind.Net;
        }

        public void DropDesktop()
        {
            DesktopHeld = false;
            if (Locked) return;
            EnableDropPhysics();
        }

        public void LockAt(Transform target)
        {
            Locked = true;
            DesktopHeld = false;
            // Disable outside XRI's selection event dispatch (the socket commits in LateUpdate).
            enabled = false;
            SetResting();
            if (target != null)
            {
                transform.SetParent(target, true);
                transform.SetPositionAndRotation(target.position, target.rotation);
            }
        }

        private void Update()
        {
            if (Locked || IsHeld || shore == null || shore.walkArea == null) return;
            if (transform.position.y < -0.8f ||
                (transform.position - home).sqrMagnitude > 900f)
            {
                RestAtHome();
            }
        }
    }
}
