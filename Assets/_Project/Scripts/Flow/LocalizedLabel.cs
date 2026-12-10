using UnityEngine;
using UnityEngine.UI;

namespace EyesOnTheLight.Flow
{
    /// <summary>A serialized key also refreshes labels in generated scenes after deserialization.</summary>
    [RequireComponent(typeof(Text))]
    public sealed class LocalizedLabel : MonoBehaviour
    {
        [SerializeField] private string key;
        public void Bind(string value) { key = value; Subscribe(); Refresh(); }
        private void Subscribe() { Localization.Changed -= Refresh; Localization.Changed += Refresh; }
        private void OnEnable() { Subscribe(); Refresh(); }
        private void OnDisable() => Localization.Changed -= Refresh;
        private void OnDestroy() => Localization.Changed -= Refresh;
        private void Refresh()
        {
            // Edit-mode DestroyImmediate skips OnDestroy for non-ExecuteAlways scripts: drop stale subscriptions here.
            if (this == null) { Localization.Changed -= Refresh; return; }
            if (!string.IsNullOrEmpty(key)) GetComponent<Text>().text = Localization.Text(key);
        }
    }
}
