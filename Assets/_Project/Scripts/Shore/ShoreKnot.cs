using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace EyesOnTheLight.Shore
{
    /// <summary>The loose end stays tethered to the stake; only hand displacement loosens it.</summary>
    public sealed class ShoreKnot : XRGrabInteractable
    {
        public ShoreSceneController shore;
        public Transform stake;
        public bool DesktopHeld { get; private set; }
        public bool IsHeld => DesktopHeld || hand != null;
        public Vector3 AttachPoint => transform.position;
        public float PullDistance { get { InitializePose(); return Vector3.Distance(transform.position, rest); } }
        public Vector3 Outward { get { InitializePose(); return Vector3.ProjectOnPlane(rest - stake.position, Vector3.up).normalized; } }
        private Transform hand;
        private Vector3 handStart, rest, scale;
        private Quaternion rotation;
        private bool allowed, initialized;
        private Vector3 returnVelocity;

        protected override void Awake()
        {
            base.Awake();
            trackPosition = trackRotation = false;
            InitializePose();
        }

        private void InitializePose()
        {
            if (initialized) return;
            rest = transform.position;
            rotation = transform.rotation;
            scale = transform.localScale;
            initialized = true;
        }

        public override bool IsSelectableBy(IXRSelectInteractor interactor) =>
            shore != null && shore.CanExplore && !shore.State.RopeDone && !DesktopHeld && base.IsSelectableBy(interactor);

        protected override void OnSelectEntered(SelectEnterEventArgs args)
        {
            base.OnSelectEntered(args);
            hand = args.interactorObject.GetAttachTransform(this);
            BeginPull(hand.position);
        }

        protected override void OnSelectExited(SelectExitEventArgs args)
        {
            base.OnSelectExited(args);
            hand = null;
            EndPull();
        }

        private void BeginPull(Vector3 position)
        {
            handStart = position;
            returnVelocity = Vector3.zero;
            allowed = shore.BeginKnotPull();
        }

        public bool BeginDesktopPull()
        {
            if (shore == null || !shore.CanExplore || shore.State.RopeDone || IsHeld) return false;
            BeginPull(shore.DesktopGripPosition);
            DesktopHeld = allowed;
            return DesktopHeld;
        }

        public void EndDesktopPull() { DesktopHeld = false; EndPull(); }
        private void EndPull()
        {
            if (shore == null) return;
            shore.State.ReleaseKnot();
        }

        private void LateUpdate()
        {
            if (shore == null || shore.State.RopeDone) return;
            if (!IsHeld)
            {
                // Underdamped return, rather than teleporting the knot/rope back on release.
                float remaining = Mathf.Min(Time.deltaTime, 0.1f);
                while (remaining > 0f)
                {
                    float step = Mathf.Min(remaining, 0.01f);
                    returnVelocity += ((rest - transform.position) * 180f - returnVelocity * 18f) * step;
                    transform.position += returnVelocity * step;
                    remaining -= step;
                }
                return;
            }
            if (!shore.CanExplore || !allowed) return;
            Vector3 delta = (DesktopHeld ? shore.DesktopGripPosition : hand.position) - handStart;
            float distance = Mathf.Max(0, Vector3.Dot(Vector3.ClampMagnitude(delta, 0.5f), Outward));
            transform.position = rest + Vector3.ClampMagnitude(delta, 0.5f);
            shore.PullKnot(distance);
            float loosen = shore.State.KnotPulls;
            transform.rotation = Quaternion.RotateTowards(transform.rotation,
                rotation * Quaternion.Euler(loosen * 12f, 0f, loosen * -18f), 180f * Time.deltaTime);
            transform.localScale = Vector3.Lerp(transform.localScale, scale * (1f + loosen * 0.06f), 12f * Time.deltaTime);
            if (!shore.State.RopeDone) return;
            DesktopHeld = false;
            hand = null;
            enabled = false;
            transform.position = rest + new Vector3(0.16f, -0.35f, -0.1f);
        }
    }
}
