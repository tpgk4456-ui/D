using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace EyesOnTheLight.Shore
{
    public sealed class ShoreSocket : XRSocketInteractor
    {
        public ShoreSceneController shore;
        public ShoreItemKind accepts;
        public GameObject glow;
        public bool Filled { get; private set; }
        private ShoreItem pending;

        public bool Accepts(ShoreItem item) => isActiveAndEnabled && socketActive && !Filled && item != null && item.gameObject.activeInHierarchy && !item.Locked &&
            item.kind == accepts && (item.kind != ShoreItemKind.Oar || item.HasBeenPickedUp) && shore != null && shore.CanExplore;

        public override bool CanHover(IXRHoverInteractable interactable) =>
            interactable is ShoreItem item && Accepts(item) && base.CanHover(interactable);
        public override bool CanSelect(IXRSelectInteractable interactable) =>
            interactable is ShoreItem item && Accepts(item) && base.CanSelect(interactable);

        protected override void OnSelectEntered(SelectEnterEventArgs args)
        {
            base.OnSelectEntered(args);
            pending = args.interactableObject as ShoreItem;
        }

        private void LateUpdate()
        {
            if (pending == null) return;
            var item = pending;
            pending = null;
            TryPlace(item);
        }

        public bool TryPlace(ShoreItem item)
        {
            if (!Accepts(item) || item.DesktopHeld || (item.isSelected && !IsSelecting(item))) return false;
            return Commit(item);
        }

        // The explicit E action can commit while held; XR/cargo triggers still wait for release.
        public bool TryPlaceDesktop(ShoreItem item)
        {
            if (!Accepts(item) || !item.DesktopHeld || item.isSelected) return false;
            return Commit(item);
        }

        private bool Commit(ShoreItem item)
        {
            if (!shore.LoadItem(item)) return false;
            Filled = true;
            item.LockAt(attachTransform != null ? attachTransform : transform);
            socketActive = false;
            if (glow != null) glow.SetActive(false);
            return true;
        }
    }
}
