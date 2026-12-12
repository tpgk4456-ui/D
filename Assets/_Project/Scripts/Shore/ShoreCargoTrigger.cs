using UnityEngine;

namespace EyesOnTheLight.Shore
{
    public sealed class ShoreCargoTrigger : MonoBehaviour
    {
        public ShoreSocket basketSocket;
        private void OnTriggerStay(Collider other)
        {
            var item = other.GetComponentInParent<ShoreItem>();
            if (item != null && item.kind == ShoreItemKind.Basket && !item.IsHeld)
                basketSocket.TryPlace(item);
        }
    }
}
