using EyesOnTheLight.Flow;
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
        private XRBaseInputInteractor inputInteractor;
        private CapsuleCollider ropeGrip;
        private Vector3 gripKnotEnd, gripBowEnd, gripParentScale;
        private Quaternion gripParentRotation;
        private bool gripFitted;
        private Vector3 handStart, rest, scale;
        private Quaternion rotation;
        private bool allowed, initialized;
        private Vector3 returnVelocity;

        protected override void Awake()
        {
            // Preserve the knot collider when XRI would otherwise auto-discover it in base.Awake.
            if (colliders.Count == 0)
            {
                GetComponentsInChildren(colliders);
                colliders.RemoveAll(collider => collider.isTrigger);
            }
            var grip = new GameObject("Rope Grip") { layer = 0 };
            grip.transform.SetParent(transform, false);
            ropeGrip = grip.AddComponent<CapsuleCollider>();
            ropeGrip.isTrigger = false;
            ropeGrip.direction = 2;
            ropeGrip.radius = 0.07f;
            ropeGrip.enabled = false; // Fit before exposing it to the near caster.
            colliders.Add(ropeGrip);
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
            inputInteractor = args.interactorObject as XRBaseInputInteractor;
            BeginPull(hand.position);
        }

        protected override void OnSelectExited(SelectExitEventArgs args)
        {
            base.OnSelectExited(args);
            hand = null;
            inputInteractor = null;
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

        public static float CalculatePullDistance(Vector3 displacement, Vector3 outward, bool desktopHeld)
        {
            // A real arm can travel past the knot's 0.5 m visual limit. Measure all of it, so backing
            // off re-arms the next pull straight away instead of first using up the hidden excess.
            return desktopHeld ? Mathf.Max(0, Vector3.Dot(Vector3.ClampMagnitude(displacement, 0.5f), outward))
                : displacement.magnitude;
        }

        public void FitRopeGrip(Vector3 knotEnd, Vector3 bowEnd)
        {
            if (ropeGrip == null) return;
            SetRopeGripEnabled();
            Vector3 parentScale = transform.lossyScale;
            Quaternion parentRotation = transform.rotation;
            // Also compensate when the knot's loosening animation changes its scale or rotation.
            if (gripFitted && knotEnd.Equals(gripKnotEnd) && bowEnd.Equals(gripBowEnd)
                && parentScale.Equals(gripParentScale) && parentRotation.Equals(gripParentRotation)) return;
            gripKnotEnd = knotEnd;
            gripBowEnd = bowEnd;
            gripParentScale = parentScale;
            gripParentRotation = parentRotation;
            gripFitted = true;
            Transform grip = ropeGrip.transform;
            Vector3 span = bowEnd - knotEnd;
            grip.SetPositionAndRotation((knotEnd + bowEnd) * 0.5f,
                span.sqrMagnitude > 0.000001f ? Quaternion.LookRotation(span) : Quaternion.identity);
            // Measure in the fitted orientation so non-uniform knot scaling is compensated too.
            grip.localScale = Vector3.one;
            Vector3 worldScale = grip.lossyScale;
            grip.localScale = new Vector3(1f / Mathf.Max(Mathf.Abs(worldScale.x), 0.0001f),
                1f / Mathf.Max(Mathf.Abs(worldScale.y), 0.0001f),
                1f / Mathf.Max(Mathf.Abs(worldScale.z), 0.0001f));
            ropeGrip.height = Mathf.Max(span.magnitude, ropeGrip.radius * 2f);
        }

        private void SetRopeGripEnabled()
        {
            if (ropeGrip != null)
                ropeGrip.enabled = !DesktopMode.IsActive && shore != null && !shore.State.RopeDone;
        }

        private void LateUpdate()
        {
            SetRopeGripEnabled();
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
            float distance = CalculatePullDistance(delta, Outward, DesktopHeld);
            transform.position = rest + Vector3.ClampMagnitude(delta, 0.5f);
            if (shore.PullKnot(distance) && !DesktopHeld && inputInteractor != null)
                inputInteractor.SendHapticImpulse(0.6f, 0.12f);
            float loosen = shore.State.KnotPulls;
            transform.rotation = Quaternion.RotateTowards(transform.rotation,
                rotation * Quaternion.Euler(loosen * 12f, 0f, loosen * -18f), 180f * Time.deltaTime);
            transform.localScale = Vector3.Lerp(transform.localScale, scale * (1f + loosen * 0.06f), 12f * Time.deltaTime);
            if (!shore.State.RopeDone) return;
            SetRopeGripEnabled();
            DesktopHeld = false;
            hand = null;
            enabled = false;
            transform.position = rest + new Vector3(0.16f, -0.35f, -0.1f);
        }
    }
}
