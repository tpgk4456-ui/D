using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;
namespace EyesOnTheLight.Flow
{
    // One material across scenes; active owners release it when the last canvas disappears.
    public sealed class HeadsetUiMaterial : MonoBehaviour
    {
        private static Material shared;
        private static readonly HashSet<HeadsetUiMaterial> owners = new HashSet<HeadsetUiMaterial>();
        private readonly List<Graphic> graphics = new List<Graphic>();
        private readonly Dictionary<Graphic, Material> originals = new Dictionary<Graphic, Material>();
        public static bool IsHeadset => Application.isPlaying && !DesktopMode.IsActive && DesktopMode.HeadsetAvailable();
        public static void Apply(Canvas canvas)
        {
            if (!IsHeadset || canvas == null) return;
            var helper=canvas.GetComponent<HeadsetUiMaterial>();
            if (helper == null) helper=canvas.gameObject.AddComponent<HeadsetUiMaterial>();
            if (helper.isActiveAndEnabled) helper.Refresh();
            var ray=canvas.GetComponent<TrackedDeviceGraphicRaycaster>();
            if (ray != null) { ray.checkFor3DOcclusion=false; ray.checkFor2DOcclusion=false; }
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetMaterial() { if (shared != null) Destroy(shared); shared=null; owners.Clear(); }
        private void OnEnable() { if (IsHeadset) Refresh(); }
        private void LateUpdate() { if (IsHeadset) Refresh(); else OnDisable(); }
        private void Refresh()
        {
            owners.Add(this);
            if (shared == null)
            {
                shared=new Material(Canvas.GetDefaultCanvasMaterial()) { name="Headset UI Always Visible", hideFlags=HideFlags.HideAndDontSave, renderQueue=4000 };
                shared.SetInt("unity_GUIZTestMode",8);
            }
            graphics.Clear(); GetComponentsInChildren(true,graphics);
            foreach (var graphic in graphics)
            {
                if (!originals.ContainsKey(graphic)) originals.Add(graphic, graphic.material);
                if (graphic.material != shared) graphic.material=shared;
            }
        }
        private void OnDestroy() => OnDisable();
        private void OnDisable()
        {
            foreach (var pair in originals) if (pair.Key != null) pair.Key.material=pair.Value;
            originals.Clear();
            owners.Remove(this);
            if (owners.Count == 0 && shared != null) { Destroy(shared); shared=null; }
        }
    }
}
