using UnityEngine;

namespace EyesOnTheLight.Scenery
{
    /// <summary>A 360-degree local storm volume, with CPU sea contact only for 180 small near splashes/sec.</summary>
    public sealed class StormRainRig : MonoBehaviour
    {
        public const int DropBudget = 1200, SplashBudget = 220, TotalBudget = DropBudget + SplashBudget;
        public Transform observer;
        public ParticleSystem drops, splashes;
        public bool storm = true;
        private float splashClock;
        private uint sequence;
        public void Follow()
        {
            if (observer == null) return;
            transform.SetPositionAndRotation(new Vector3(observer.position.x, observer.position.y + 8f, observer.position.z), Quaternion.identity);
        }
        private void LateUpdate()
        {
            Follow();
            if (!storm || splashes == null || observer == null) return;
            splashClock += Time.deltaTime * 180f;
            int count = Mathf.Min(12, Mathf.FloorToInt(splashClock));
            splashClock -= count;
            for (int i = 0; i < count; i++)
            {
                sequence++;
                float angle = sequence * 2.399963f;
                float radius = 1.5f + (sequence % 97) / 97f * 7f;
                Vector3 p = observer.position + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * radius;
                p.y = StormSea.SampleHeight(p, StormSea.CurrentTime) + 0.035f;
                splashes.Emit(new ParticleSystem.EmitParams { position = p, velocity = Vector3.up * 0.7f }, 1);
            }
        }
        public void SetStorm(bool active)
        {
            storm = active;
            if (!active) splashClock = 0f;
            if (splashes != null)
            {
                if (active) splashes.Play();
                else splashes.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }
        public void Preview()
        {
            Follow();
            if (drops != null) { drops.useAutoRandomSeed = false; drops.randomSeed = 812; drops.Simulate(0.65f, false, true); }
            if (splashes == null || observer == null) return;
            for (int i = 0; i < 100; i++)
            {
                float angle = i * 2.399963f, radius = 1.5f + (i % 31) * 0.22f;
                Vector3 p = observer.position + new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*radius;
                p.y = StormSea.SampleHeight(p,StormSea.CurrentTime)+0.05f;
                splashes.Emit(new ParticleSystem.EmitParams { position=p, velocity=Vector3.up*0.4f },1);
            }
        }
    }
}
