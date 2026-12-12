using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace EyesOnTheLight.Shore
{
    public sealed class ShoreBoat : XRSimpleInteractable
    {
        public ShoreSceneController shore;
        public override bool IsSelectableBy(IXRSelectInteractor interactor) =>
            shore != null && shore.CanBoard && base.IsSelectableBy(interactor);
        protected override void OnSelectEntered(SelectEnterEventArgs args)
        {
            base.OnSelectEntered(args);
            shore.BoardBoat();
        }
    }
}
