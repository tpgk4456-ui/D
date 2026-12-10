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
        private Transform hand;
        private Vector3 handStart, rest, scale;
        private Quaternion rotation;
        private bool allowed;

        protected override void Awake()
        {
            base.Awake();
            trackPosition = trackRotation = false;
            rest = transform.position;
            rotation = transform.rotation;
            scale = transform.localScale;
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
            if (!shore.State.RopeDone) transform.position = rest;
        }

        private void LateUpdate()
        {
            if (shore == null || !shore.CanExplore || !IsHeld || !allowed || shore.State.RopeDone) return;
            Vector3 delta = (DesktopHeld ? shore.DesktopGripPosition : hand.position) - handStart;
            Vector3 outward = Vector3.ProjectOnPlane(rest - stake.position, Vector3.up).normalized;
            float distance = Mathf.Max(0, Vector3.Dot(delta, outward));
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
