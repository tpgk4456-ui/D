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
        public bool HasBeenPickedUp { get; private set; }
        public bool IsHeld => DesktopHeld || isSelected;
        public bool CanPickUp => isActiveAndEnabled && !Locked && !IsHeld && shore != null && shore.CanExplore;
        private Vector3 home;
        private Quaternion homeRotation;
        private Rigidbody body;
        private RigidbodyConstraints originalConstraints;

        protected override void Awake()
        {
            base.Awake();
            body = GetComponent<Rigidbody>();
            originalConstraints = body.constraints;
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
            if (!(args.interactorObject is XRSocketInteractor))
            {
                body.constraints = originalConstraints;
                HasBeenPickedUp = true;
                shore.ItemPickedUp(this);
            }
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
            HasBeenPickedUp = true;
            DesktopHeld = true;
            body.constraints = originalConstraints;
            SetResting();
            shore.ItemPickedUp(this);
            return kind != ShoreItemKind.Net;
        }

        public bool DropDesktop()
        {
            if (Locked) { DesktopHeld = false; return false; }
            if (shore == null || shore.walkArea == null || shore.head == null) return false;
            Vector3 forward = Vector3.ProjectOnPlane(shore.head.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < 0.001f) forward = Vector3.ProjectOnPlane(shore.origin.forward, Vector3.up).normalized;
            Vector3 target = shore.head.position + forward * 1.1f;
            if (!TrySandPose(target, 0.55f, out var position)) return false;
            transform.position = position;
            body.position = position;
            DesktopHeld = false;
            EnableDropPhysics();
            // Fall and settle on real sand, without rolling or sliding back over its edge.
            body.constraints = originalConstraints | RigidbodyConstraints.FreezeRotation |
                RigidbodyConstraints.FreezePositionX | RigidbodyConstraints.FreezePositionZ;
            return true;
        }

        internal bool TrySandPose(Vector3 target, float clearance, out Vector3 position)
        {
            Physics.SyncTransforms();
            position = transform.position;
            Bounds bounds = new Bounds(transform.position, Vector3.zero);
            bool found = false;
            foreach (var collider in colliders)
            {
                if (collider == null || !collider.enabled || collider.isTrigger) continue;
                if (!found) { bounds = collider.bounds; found = true; }
                else bounds.Encapsulate(collider.bounds);
            }
            if (!found || !shore.walkArea.TryDropGround(target, bounds.extents, out var ground)) return false;
            position += ground - bounds.center + Vector3.up * (bounds.extents.y + clearance);
            return true;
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
            // The lake surface is y=0: recover as soon as a loose prop enters it, rather
            // than waiting for it to sink below -0.8 (or travel thirty metres).
            bool inWater = !shore.walkArea.TryGround(transform.position, out _) && transform.position.y <= 0.05f;
            if (inWater || transform.position.y < -0.8f ||
                (transform.position - home).sqrMagnitude > 900f)
            {
                SetResting();
                transform.rotation = homeRotation;
                if (TrySandPose(home, 0.03f, out var safe))
                {
                    transform.position = safe;
                    body.position = safe;
                }
                else RestAtHome();
            }
        }
    }
}
