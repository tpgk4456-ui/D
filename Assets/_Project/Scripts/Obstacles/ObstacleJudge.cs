using UnityEngine;

namespace EyesOnTheLight.Obstacles
{
    public enum HandContact { None, Block, Deflect }

    public struct WindowJudgment
    {
        public bool dodged, trackingLost;
        public float clearance, safeFraction, longestViolation;
    }

    /// <summary>Pure geometry and time-weighted decisions; no physics callbacks or scene access.</summary>
    public static class ObstacleJudge
    {
        public const float HandRadius = 0.09f, HeadRadius = 0.12f;
        public const float DeflectScale = 1.4f, DeflectPadding = 0.05f, DamageScale = 0.8f;
        public const float SwingSpeed = 1f, WithDebrisDot = 0.6f;
        public const float LeanEnter = 0.18f, LeanRelease = 0.12f, LeanFraction = 0.6f;
        public const float SideBefore = 0.20f, SideAfter = 0.10f;
        public const float WallGrace = 0.10f, WallViolationFraction = 0.25f, WallContinuousLimit = 0.12f;
        public const float DuckPadding = 0.02f;
        public const float StrikeBefore = 0.10f, StrikeAfter = 0.05f, StrikePadding = 0.12f;
        public const float NearMissClearance = 0.10f;
        public const float MinimumTelegraph = 0.9f, MaximumTelegraph = 4f, MinimumGap = 0.8f;

        public static float PredictDistance(float forwardSpeed, float seconds, float minimumAhead = 0f) =>
            Mathf.Max(minimumAhead, Mathf.Max(0f, forwardSpeed) * seconds);

        public static float PointSegmentDistance(Vector3 point, Vector3 a, Vector3 b)
        {
            Vector3 d = b - a;
            float t = d.sqrMagnitude > 0f ? Mathf.Clamp01(Vector3.Dot(point - a, d) / d.sqrMagnitude) : 0f;
            return Vector3.Distance(point, a + d * t);
        }

        public static bool SegmentSphere(Vector3 a, Vector3 b, Vector3 centre, float radius) =>
            PointSegmentDistance(centre, a, b) <= radius;

        // Independently implemented constrained minimization, including parallel and point segments.
        public static float SegmentDistance(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Vector3 u = b - a, v = d - c, w = a - c;
            float uu = Vector3.Dot(u, u), vv = Vector3.Dot(v, v), uv = Vector3.Dot(u, v);
            float uw = Vector3.Dot(u, w), vw = Vector3.Dot(v, w);
            float best = Mathf.Min(PointSegmentDistance(a, c, d), PointSegmentDistance(b, c, d),
                PointSegmentDistance(c, a, b), PointSegmentDistance(d, a, b));
            float determinant = uu * vv - uv * uv;
            if (determinant > 0.0000001f)
            {
                float s = (uv * vw - vv * uw) / determinant;
                float t = (uu * vw - uv * uw) / determinant;
                if (s >= 0f && s <= 1f && t >= 0f && t <= 1f)
                    best = Mathf.Min(best, (w + s * u - t * v).magnitude);
            }
            return best;
        }

        public static bool CapsuleSegment(Vector3 a, Vector3 b, float radius, Vector3 c, Vector3 d) =>
            SegmentDistance(a, b, c, d) <= radius;

        public static float SweepClearance(Vector3 a0, Vector3 a1, float aRadius,
            Vector3 b0, Vector3 b1, float bRadius) =>
            PointSegmentDistance(Vector3.zero, a0 - b0, a1 - b1) - aRadius - bRadius;

        public static HandContact JudgeHand(Vector3 h0, Vector3 h1, Vector3 debris0, Vector3 debris1,
            float visualRadius, Vector3 peakVelocity)
        {
            if (SweepClearance(h0, h1, HandRadius, debris0, debris1,
                visualRadius * DeflectScale + DeflectPadding) > 0f) return HandContact.None;
            if (peakVelocity.magnitude < SwingSpeed) return HandContact.Block;
            if (Vector3.Dot(peakVelocity.normalized, (debris1 - debris0).normalized) > WithDebrisDot)
                return HandContact.None;
            return HandContact.Deflect;
        }

        public static bool LeanState(bool previous, float safeLean) =>
            safeLean >= (previous ? LeanRelease : LeanEnter);

        // Samples are held until the next timestamp, clipped at both window boundaries.
        // No samples / missing coverage are tracking loss, never a punitive default pose.
        private static bool Lost(PoseHistory history, float start, float end)
        {
            if (history.Count == 0 || history[0].time > start + 0.00001f
                || history[history.Count - 1].time < end - 0.00001f) return true;
            for (int i = 0; i < history.Count; i++)
            {
                float next = i + 1 < history.Count ? history[i + 1].time : history[i].time;
                if (next >= start && history[i].time <= end && !history[i].Tracked) return true;
            }
            return false;
        }

        public static WindowJudgment SideWave(PoseHistory history, float crossing, ObstacleSide side)
        {
            float start = crossing - SideBefore, end = crossing + SideAfter;
            var result = new WindowJudgment { trackingLost = Lost(history, start, end), clearance = float.NegativeInfinity };
            bool leaned = false;
            float safe = 0f;
            for (int i = 0; i + 1 < history.Count; i++)
            {
                float lean = history[i].lean * (side == ObstacleSide.Left ? 1f : -1f);
                leaned = (side == ObstacleSide.Left || side == ObstacleSide.Right) && LeanState(leaned, lean);
                float dt = Mathf.Max(0f, Mathf.Min(end, history[i + 1].time) - Mathf.Max(start, history[i].time));
                if (dt <= 0f) continue;
                if (leaned) safe += dt;
                result.clearance = Mathf.Max(result.clearance, lean - LeanEnter);
            }
            result.safeFraction = safe / (end - start);
            result.dodged = result.trackingLost || result.safeFraction + 0.00001f >= LeanFraction;
            return result;
        }

        public static WindowJudgment Wall(PoseHistory history, float enter, float exit, float bottom)
        {
            var result = new WindowJudgment { trackingLost = Lost(history, enter, exit), clearance = float.NegativeInfinity };
            float start = Mathf.Min(exit, enter + WallGrace), violation = 0f, run = 0f;
            for (int i = 0; i + 1 < history.Count; i++)
            {
                float dt = Mathf.Max(0f, Mathf.Min(exit, history[i + 1].time) - Mathf.Max(start, history[i].time));
                if (dt <= 0f) continue;
                // Local poses intentionally exclude the lift; wall clearance must include it.
                float height = history[i].head.y + history[i].eyeHeightLift;
                bool duck = history[i].desktopDuck || height < bottom - DuckPadding;
                result.clearance = Mathf.Max(result.clearance, bottom - DuckPadding - height);
                if (duck) run = 0f;
                else { violation += dt; run += dt; result.longestViolation = Mathf.Max(result.longestViolation, run); }
            }
            float duration = exit - start;
            result.safeFraction = duration > 0f ? 1f - violation / duration : 1f;
            result.dodged = result.trackingLost || (result.safeFraction + 0.00001f >= 1f - WallViolationFraction
                && result.longestViolation <= WallContinuousLimit + 0.00001f);
            return result;
        }

        public static WindowJudgment Lightning(PoseHistory history, float strike, Vector3 centre, float radius, bool worldSpace = false)
        {
            float start = strike - StrikeBefore, end = strike + StrikeAfter, best = 0f;
            var result = new WindowJudgment { trackingLost = Lost(history, start, end) };
            for (int i = 0; i < history.Count; i++)
            {
                float next = i + 1 < history.Count ? history[i + 1].time : history[i].time;
                if ((next <= start && history[i].time < start) || history[i].time > end) continue;
                Vector3 delta = (worldSpace ? history[i].worldHead : history[i].head) - centre; delta.y = 0f;
                best = Mathf.Max(best, delta.magnitude);
            }
            result.clearance = best - Mathf.Max(0f, radius - StrikePadding);
            result.dodged = result.trackingLost || result.clearance >= 0f;
            return result;
        }

        public static float CrossingFraction(Vector3 start, Vector3 end, Vector3 point, Vector3 normal)
        {
            float travel = Vector3.Dot(end - start, normal);
            return Mathf.Abs(travel) > 0.00001f ? Mathf.Clamp01(Vector3.Dot(point - start, normal) / travel) : 0.5f;
        }

        // Segment versus a rectangle in hazard coordinates. Relative motion catches tunnelling
        // by either the body or the wave, including a rotated route and a long desktop frame.
        public static bool SweptRectangle(Vector2 from, Vector2 to, Vector2 halfSize, out float enter, out float exit)
        {
            enter = 0f; exit = 1f;
            for (int axis = 0; axis < 2; axis++)
            {
                float delta = to[axis] - from[axis];
                if (Mathf.Abs(delta) < 0.000001f)
                { if (Mathf.Abs(from[axis]) > halfSize[axis]) return false; continue; }
                float a = (-halfSize[axis] - from[axis]) / delta;
                float b = (halfSize[axis] - from[axis]) / delta;
                enter = Mathf.Max(enter, Mathf.Min(a, b)); exit = Mathf.Min(exit, Mathf.Max(a, b));
                if (enter > exit) return false;
            }
            return true;
        }
    }
}
