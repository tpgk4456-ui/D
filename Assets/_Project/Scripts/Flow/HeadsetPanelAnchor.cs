using EyesOnTheLight.Core;
using Unity.XR.CoreUtils;
using UnityEngine;
namespace EyesOnTheLight.Flow
{
    internal sealed class HeadsetPanelAnchor
    {
        private readonly PanelFollowModel model = new PanelFollowModel();
        private Transform previousRig;
        public void Place(Transform panel, Transform head, float distance, float elevation, float dt, bool snap)
        {
            var origin = head.GetComponentInParent<XROrigin>();
            Transform rig = origin != null ? (origin.Origin != null ? origin.Origin.transform : origin.transform) : head.root;
            Vector3 local = rig.InverseTransformPoint(head.position);
            Vector3 forward = rig.InverseTransformDirection(head.forward);
            float yaw = Mathf.Atan2(forward.x, forward.z)*Mathf.Rad2Deg;
            model.Step(local.x,local.y,local.z,yaw,dt,snap || previousRig != rig);
            previousRig=rig;
            Vector3 worldForward = rig.TransformDirection(Quaternion.Euler(0f,model.Yaw,0f)*Vector3.forward);
            worldForward=Vector3.ProjectOnPlane(worldForward,Vector3.up);
            if (worldForward.sqrMagnitude < 0.001f) worldForward=Vector3.forward;
            Quaternion rotation=Quaternion.LookRotation(worldForward,Vector3.up)*Quaternion.Euler(-elevation,0f,0f);
            panel.SetPositionAndRotation(rig.TransformPoint(new Vector3(model.X,model.Y,model.Z))+rotation*Vector3.forward*distance,rotation);
        }
    }
}
