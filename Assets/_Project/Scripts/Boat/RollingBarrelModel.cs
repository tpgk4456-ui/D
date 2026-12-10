using System;

namespace EyesOnTheLight.Boat
{
    public enum BarrelResult { None, Avoided, Blocked, Hit }

    /// <summary>One resolution per barrel and a shared damage cooldown across subsequent barrels.</summary>
    public sealed class RollingBarrelModel
    {
        public const float Penalty = 0.05f, LeanDistance = 0.25f, InvulnerabilitySeconds = 1f;
        public bool Active { get; private set; }
        public float Invulnerability { get; private set; }
        public bool Begin() { if (Active) return false; Active = true; return true; }
        public void Tick(float dt)
        {
            if (dt > 0f && !float.IsInfinity(dt)) Invulnerability = Math.Max(0f, Invulnerability - dt);
        }
        public BarrelResult Resolve(float headOffset, bool blocked)
        {
            if (!Active) return BarrelResult.None;
            Active = false;
            if (blocked) return BarrelResult.Blocked;
            if (Math.Abs(headOffset) >= LeanDistance || Invulnerability > 0f) return BarrelResult.Avoided;
            Invulnerability = InvulnerabilitySeconds;
            return BarrelResult.Hit;
        }
        public void Cancel() => Active = false;
    }
}
