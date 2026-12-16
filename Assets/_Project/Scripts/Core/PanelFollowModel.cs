using System;
namespace EyesOnTheLight.Core
{
    // Rig-local position and yaw: locomotion never enters the follow filter.
    public sealed class PanelFollowModel
    {
        public float X { get; private set; }
        public float Y { get; private set; }
        public float Z { get; private set; }
        public float Yaw { get; private set; }
        public bool Following { get; private set; }
        private bool placed;
        public void Step(float x, float y, float z, float yaw, float dt, bool snap = false)
        {
            float dx = x-X, dy = y-Y, dz = z-Z;
            float distance = (float)Math.Sqrt(dx*dx+dy*dy+dz*dz);
            float angle = (yaw-Yaw)%360f;
            if (angle > 180f) angle -= 360f;
            if (angle < -180f) angle += 360f;
            if (snap || !placed) { X=x; Y=y; Z=z; Yaw=yaw; Following=false; placed=true; return; }
            if (distance > 0.15f || Math.Abs(angle) > 20f) Following=true;
            if (distance <= 0.03f && Math.Abs(angle) <= 3f) Following=false;
            if (!Following) return;
            float blend=1f-(float)Math.Exp(-5f*Math.Max(0f,dt));
            X+=dx*blend; Y+=dy*blend; Z+=dz*blend; Yaw+=angle*blend;
        }
    }
}
