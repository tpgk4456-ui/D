using System.Collections.Generic;

namespace EyesOnTheLight.Shore
{
    /// <summary>Scene 0 rules without Unity, input, timing, or presentation dependencies.</summary>
    public sealed class ShoreQuestState
    {
        public const float PullDistance = 0.25f;
        public const float ResetDistance = 0.10f;
        private readonly HashSet<int> loadedOars = new HashSet<int>();
        private bool pullArmed = true;
        public int OarsLoaded => loadedOars.Count;
        public int KnotPulls { get; private set; }
        public bool BasketLoaded { get; private set; }
        public bool OarsDone => OarsLoaded == 2;
        public bool RopeDone => KnotPulls == 3;
        public bool DepartureEnabled => OarsDone && RopeDone;

        public bool LoadOar(int id) => id >= 0 && id < 2 && loadedOars.Add(id);

        // A sustained pull counts once. Return the hand toward the stake or release and re-grip
        // before the next stroke; jitter at the outer threshold cannot undo the knot instantly.
        public bool PullKnot(float distance)
        {
            if (!OarsDone || RopeDone || float.IsNaN(distance) || float.IsInfinity(distance)) return false;
            if (distance <= ResetDistance) pullArmed = true;
            if (!pullArmed || distance < PullDistance) return false;
            pullArmed = false;
            KnotPulls++;
            return true;
        }

        public void ReleaseKnot() => pullArmed = true;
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
