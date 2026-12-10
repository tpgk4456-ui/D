using EyesOnTheLight.Obstacles;
using UnityEngine;

namespace EyesOnTheLight.Boat
{
    public sealed class BarrelContact : MonoBehaviour
    {
        public RollingBarrel barrel;
        private void OnTriggerEnter(Collider other) => HandleContact(other);
        private void OnTriggerStay(Collider other) => HandleContact(other);
        public bool HandleContact(Collider other) => other != null &&
            other.GetComponentInParent<HandDeflector>() != null && barrel != null && barrel.Block();
    }
}
