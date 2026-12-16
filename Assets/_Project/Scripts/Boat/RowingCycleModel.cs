using System;
namespace EyesOnTheLight.Boat
{
    /// <summary>One stroke per swing cycle, for front/back, up/down and elbow-arc paths, in phase or alternating arms.</summary>
    public sealed class RowingCycleModel
    {
        private const float FireSpeed = 0.7f, RearmSpeed = 0.25f;
        // The arm that sets the rhythm. The other arm only takes over after this one stopped pulling,
        // otherwise alternating arms would count twice per cycle.
        private const float LeaderSeconds = 1.3f;
        private readonly HandPull left = new HandPull(), right = new HandPull();
        private HandPull leader;
        private float cooldown, leaderAge;
        private bool armed = true;

        public bool Tick(float dt, float leftY, float leftZ, float rightY, float rightZ,
            bool leftTracked = true, bool rightTracked = true)
        {
            if (dt <= 0f || float.IsNaN(dt) || float.IsInfinity(dt)) return false;
            cooldown = Math.Max(0f, cooldown - dt);
            leaderAge += dt;
            left.Tick(dt, leftY, leftZ, leftTracked);
            right.Tick(dt, rightY, rightZ, rightTracked);
            if (leader != null && (leaderAge > LeaderSeconds || leader == left && !leftTracked || leader == right && !rightTracked))
                leader = null;
            HandPull hand = leader ?? (left.Pull >= right.Pull ? left : right);
            if (hand.Pull < RearmSpeed) armed = true;
            if (!armed || hand.Pull <= FireSpeed || cooldown > 0f) return false;
            leader = hand; leaderAge = 0f;
            armed = false; cooldown = 0.35f;
            return true;
        }
        public void Reset() { left.Reset(); right.Reset(); leader = null; cooldown = leaderAge = 0f; armed = true; }

        private sealed class HandPull
        {
            public float Pull { get; private set; }
            private float energyY, energyZ;
            private bool vertical;
            public void Tick(float dt, float y, float z, bool tracked)
            {
                if (!tracked) { Reset(); return; }
                if (!(y * y + z * z <= 36f)) y = z = 0f; // Tracking spikes and NaN.
                // Judge only the main axis of the swing. On an elbow arc the hand goes down AND forward, then up AND
                // back, so accepting a pull on either axis would count both halves of one cycle.
                float follow = 1f - (float)Math.Exp(-dt / 0.4f);
                bool resting = energyY + energyZ < 0.02f;
                energyY += (y * y - energyY) * follow; energyZ += (z * z - energyZ) * follow;
                if (resting) vertical = energyY >= energyZ;
                else if (vertical ? energyZ > energyY * 1.6f : energyY > energyZ * 1.6f) vertical = !vertical;
                float pull = vertical ? -y : -z; // Down, or towards the body.
                Pull += (pull - Pull) * (1f - (float)Math.Exp(-dt / 0.05f));
            }
            public void Reset() { Pull = energyY = energyZ = 0f; vertical = false; }
        }
    }
}
