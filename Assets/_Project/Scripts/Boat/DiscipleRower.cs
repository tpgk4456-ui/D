using UnityEngine;

namespace EyesOnTheLight.Boat
{
    public sealed class DiscipleRower : MonoBehaviour
    {
        public SwingRowing rowing;
        public Transform leftArm, rightArm, torso;
        public float amplitude = 30f;
        // Authored Arms includes both hands AND their wooden oar: keep that assembly rigid.
        public Vector3 hipPivot;
        private Quaternion leftRest, rightRest, bodyRest;
        private Vector3 leftPosition, rightPosition, bodyPosition;
        private bool configured;
        private float appliedLean, appliedPull;
        private SwingRowing subscribed;
        private readonly RowingStrokePose pose = new RowingStrokePose();
        public int LastStrokeFrame { get; private set; } = -1;
        public bool IsStroking => rowing != null && pose.Active(rowing.Rhythm.Elapsed);
        public float BodyLeanDegrees => pose.Lean;
        public float ArmPullDegrees => pose.Pull;
        public void Configure(Transform left, Transform right, SwingRowing source, float degrees = 30f)
        {
            Restore(); Unsubscribe(); leftArm = left; rightArm = right; rowing = source;
            amplitude = Mathf.Max(0f, degrees);
            leftRest = left != null ? left.localRotation : Quaternion.identity;
            rightRest = right != null ? right.localRotation : Quaternion.identity;
            bodyRest = torso != null ? torso.localRotation : Quaternion.identity;
            leftPosition = left != null ? left.localPosition : Vector3.zero;
            rightPosition = right != null ? right.localPosition : Vector3.zero;
            bodyPosition = torso != null ? torso.localPosition : Vector3.zero;
            pose.Reset(); appliedLean = appliedPull = 0f; configured = true; Subscribe();
        }
        private void Start() { if (!configured) Configure(leftArm, rightArm, rowing, amplitude); }
        private void OnEnable() { if (configured) Subscribe(); }
        private void Subscribe()
        {
            if (subscribed == rowing) return;
            Unsubscribe(); subscribed = rowing;
            if (subscribed != null) subscribed.Rhythm.OnJudged += OnJudged;
        }
        private void Unsubscribe()
        {
            if (subscribed != null) subscribed.Rhythm.OnJudged -= OnJudged;
            subscribed = null;
        }
        private void OnJudged(RowingJudgment result)
        {
            if (rowing == null || rowing.Paused || result.Grade == RowingGrade.None) return;
            pose.Begin(rowing.Rhythm.Elapsed, result.Grade, appliedLean, appliedPull);
            LastStrokeFrame = Time.frameCount;
            ApplyStroke();
        }
        private void LateUpdate() => ApplyStroke();
        public void ApplyStroke()
        {
            if (!configured || rowing == null || rowing.Paused) return;
            pose.Sample(rowing.Rhythm.Elapsed);
            float idle = Mathf.Sin((float)rowing.Rhythm.Elapsed * 1.6f) * 0.5f * pose.IdleBlend(rowing.Rhythm.Elapsed);
            appliedLean = pose.Lean + idle; appliedPull = pose.Pull;
            Quaternion lean = Quaternion.Euler(appliedLean, 0f, 0f);
            if (torso != null)
            {
                torso.localPosition = hipPivot + lean * (bodyPosition - hipPivot);
                torso.localRotation = lean * bodyRest;
            }
            ApplyArm(leftArm, leftPosition, leftRest, lean);
            if (rightArm != leftArm) ApplyArm(rightArm, rightPosition, rightRest, lean);
        }
        private void ApplyArm(Transform arm, Vector3 position, Quaternion rotation, Quaternion lean)
        {
            if (arm == null || arm == torso) return;
            bool inherited = torso != null && arm.IsChildOf(torso);
            arm.localPosition = inherited ? position : hipPivot + lean * (position - hipPivot);
            arm.localRotation = (inherited ? Quaternion.identity : lean) * rotation
                * Quaternion.Euler(pose.Pull * amplitude / 30f, 0f, 0f);
        }
        private void Restore()
        {
            if (!configured) return;
            if (torso != null) { torso.localPosition = bodyPosition; torso.localRotation = bodyRest; }
            if (leftArm != null && leftArm != torso) { leftArm.localPosition = leftPosition; leftArm.localRotation = leftRest; }
            if (rightArm != null && rightArm != leftArm && rightArm != torso)
            { rightArm.localPosition = rightPosition; rightArm.localRotation = rightRest; }
        }
        private void OnDisable() { Unsubscribe(); Restore(); pose.Reset(); }
    }
}
