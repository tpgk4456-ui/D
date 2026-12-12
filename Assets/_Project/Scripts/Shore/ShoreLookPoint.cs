using UnityEngine;

namespace EyesOnTheLight.Shore
{
    public sealed class ShoreLookPoint : MonoBehaviour
    {
        public ShoreSceneController shore;
        public Transform viewTarget;
        public string barkId;
        public bool galileeCard;
        public bool Triggered { get; private set; }
        private float gazeTime;

        private void Update()
        {
            if (Triggered || shore == null || !shore.CanExplore || shore.head == null || viewTarget == null) return;
            Vector3 toTarget = viewTarget.position - shore.head.position;
            gazeTime = Vector3.Angle(shore.head.forward, toTarget) <= 10f ? gazeTime + Time.deltaTime : 0f;
            Vector3 toSpot = transform.position - shore.head.position;
            toSpot.y = 0;
            if (toSpot.sqrMagnitude > 16f && gazeTime < 3f) return;
            Triggered = true;
            shore.Story.BarkOnce(barkId);
            if (galileeCard) shore.ShowGalileeCard();
        }
    }
}
