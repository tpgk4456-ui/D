using System;
using System.Collections.Generic;

namespace EyesOnTheLight.Shore
{
    /// <summary>Scene 0 rules without Unity, input, timing, or presentation dependencies.</summary>
    public sealed class ShoreQuestState
    {
        public const float PullDistance = 0.25f;
        public const float ResetDistance = 0.10f;
        private readonly HashSet<int> loadedOars = new HashSet<int>();
        private const float BackOffDistance = 0.12f;
        private bool pullArmed = true, needsOutwardStroke;
        private float peakDistance, lowestDistance;
        public int OarsLoaded => loadedOars.Count;
        public int KnotPulls { get; private set; }
        public bool BasketLoaded { get; private set; }
        public bool OarsDone => OarsLoaded == 2;
        public bool RopeDone => KnotPulls == 3;
        public bool DepartureEnabled => OarsDone && RopeDone;

        public bool LoadOar(int id) => id >= 0 && id < 2 && loadedOars.Add(id);

        // After a partial back-off, require a fresh outward stroke from its lowest point.
        // Continuing outward, holding, jitter, and returning slowly never count another pull.
        public bool PullKnot(float distance)
        {
            if (!OarsDone || RopeDone || float.IsNaN(distance) || float.IsInfinity(distance)) return false;
            if (distance <= ResetDistance) ReleaseKnot();
            if (!pullArmed)
            {
                peakDistance = Math.Max(peakDistance, distance);
                if (distance <= peakDistance - BackOffDistance)
                {
                    pullArmed = true;
                    needsOutwardStroke = true;
                    lowestDistance = distance;
                }
                return false;
            }
            if (needsOutwardStroke)
            {
                lowestDistance = Math.Min(lowestDistance, distance);
                if (distance < lowestDistance + BackOffDistance) return false;
            }
            if (distance < PullDistance) return false;
            pullArmed = false;
            needsOutwardStroke = false;
            peakDistance = distance;
            KnotPulls++;
            return true;
        }

        public void ReleaseKnot()
        {
            pullArmed = true;
            needsOutwardStroke = false;
            peakDistance = lowestDistance = 0f;
        }
        public bool LoadBasket()
        {
            if (BasketLoaded) return false;
            BasketLoaded = true;
            return true;
        }
    }

    public static class ShoreRunProgress
    {
        // Survives SceneFlow's S1 RunStats.Reset. Clear only when starting a new S0 preparation.
        public static bool BasketLoaded { get; private set; }
        public static void BeginRun() => BasketLoaded = false;
        public static void RecordBasket() => BasketLoaded = true;
    }
}
