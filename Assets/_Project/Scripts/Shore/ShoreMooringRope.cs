using System;
using UnityEngine;

namespace EyesOnTheLight.Shore
{
    /// <summary>Small, allocation-free visual springs; the quest still owns all three pull decisions.</summary>
    [DefaultExecutionOrder(200)] // After hand/knot posing and the shore's desktop item posing.
    public sealed class ShoreMooringRope : MonoBehaviour
    {
        public const int SegmentCount = 16;
        public const float BoatBob = 0.035f;
        public const float MaxBowJolt = 0.055f;
        public ShoreSceneController shore;
        public float Tension { get; private set; }
        public float Sag { get; private set; }
        public float RopeLength { get; private set; }
        private readonly Vector3[] points = new Vector3[SegmentCount];
        private Vector3 home, drift, jolt, joltVelocity;
        private float previousPull, wave, waveVelocity;
        private bool initialized;

        private void LateUpdate() => Step(Time.deltaTime, Time.time);

        public void JoltToward(Vector3 player)
        {
            Initialize();
            if (!initialized) return;
            Vector3 direction = Vector3.ProjectOnPlane(player - shore.bow.position, Vector3.up).normalized;
            joltVelocity += direction * 0.55f;
            waveVelocity += 0.24f;
        }

        private void Initialize()
        {
            if (initialized || shore == null || shore.boat == null) return;
            home = shore.boat.position;
            initialized = true;
        }

        // Public deterministic step also lets scene validation sample both bob extremes.
        public void Step(float dt, float time)
        {
            Initialize();
            if (!initialized || shore.knot == null || shore.bow == null || shore.bowLine == null) return;
            dt = Mathf.Clamp(dt, 0f, 0.1f);
            float pull = shore.knot.PullDistance;
            Tension = Mathf.Clamp01(pull / 0.5f);
            // A returning hand and a release both send a decaying transverse wave down the rope.
            if (pull < previousPull) waveVelocity += Mathf.Min(previousPull - pull, 0.5f) * 1.2f;
            previousPull = pull;
            float remaining = dt;
            while (remaining > 0f)
            {
                float step = Mathf.Min(remaining, 0.01f);
                waveVelocity += (-180f * wave - 12f * waveVelocity) * step;
                wave += waveVelocity * step;
                joltVelocity += (-100f * jolt - 10f * joltVelocity) * step;
                jolt = Vector3.ClampMagnitude(jolt + joltVelocity * step, MaxBowJolt);
                remaining -= step;
            }
            if (shore.State.RopeDone)
                drift = Vector3.MoveTowards(drift, Vector3.right * 0.3f, dt * 0.12f);
            shore.boat.position = home + drift + jolt + (shore.State.RopeDone ? Vector3.up * (Mathf.Sin(time * 1.3f) * BoatBob) : Vector3.zero);

            shore.knot.FitRopeGrip(shore.knot.AttachPoint, shore.bow.position);
            if (shore.State.RopeDone) { shore.bowLine.enabled = false; return; }
            var line = shore.bowLine;
            line.positionCount = SegmentCount;
            line.startWidth = line.endWidth = Mathf.Lerp(0.025f, 0.019f, Tension);
            Vector3 start = shore.knot.AttachPoint;
            Vector3 end = shore.bow.position;
            Vector3 side = Vector3.Cross(end - start, Vector3.up).normalized;
            Sag = Mathf.Lerp(0.22f, 0.018f, Tension);
            RopeLength = 0f;
            const float curvature = 2f;
            float denominator = (float)Math.Cosh(curvature * 0.5f) - 1f;
            for (int i = 0; i < SegmentCount; i++)
            {
                float t = i / (float)(SegmentCount - 1);
                float catenary = ((float)Math.Cosh(curvature * (t - 0.5f)) - (float)Math.Cosh(curvature * 0.5f)) / denominator;
                float envelope = Mathf.Sin(t * Mathf.PI);
                float wobble = envelope * (wave * Mathf.Sin(t * Mathf.PI * 2f - time * 12f)
                    + 0.008f * Tension * Mathf.Sin(t * Mathf.PI * 3f - time * 19f));
                points[i] = Vector3.Lerp(start, end, t) + Vector3.up * (Sag * catenary) + side * wobble;
                if (i > 0) RopeLength += Vector3.Distance(points[i - 1], points[i]);
            }
            // Endpoints are exact even in a release oscillation (no sin(pi) rounding at the bow).
            points[0] = start;
            points[SegmentCount - 1] = end;
            line.SetPositions(points);
        }
    }
}
