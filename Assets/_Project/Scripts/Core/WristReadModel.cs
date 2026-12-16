using System;
namespace EyesOnTheLight.Core
{
    public struct WristReadModel
    {
        public bool Visible { get; private set; }
        private float held;
        public bool Step(bool palm, float distance, float belowHead, float gazeDegrees, bool dialogue, float dt)
        {
            if (dialogue) { Visible=false; held=0f; return false; }
            bool valid=palm && distance <= (Visible ? 0.7f : 0.6f) && belowHead <= (Visible ? 0.55f : 0.45f)
                && gazeDegrees <= (Visible ? 40f : 30f);
            if (!valid) { Visible=false; held=0f; return false; }
            held+=Math.Max(0f,dt);
            if (held >= 0.15f) Visible=true;
            return Visible;
        }
    }
}
