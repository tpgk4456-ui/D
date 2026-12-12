using UnityEngine;

namespace EyesOnTheLight.Flow
{
    // XRI's simulator can also run in a Standalone player. It is intentionally Editor-only here.
    // The builder also tags this hierarchy EditorOnly so Unity strips it from headset builds.
    [DefaultExecutionOrder(-32000)]
    public sealed class EditorOnlySimulator : MonoBehaviour
    {
        private void Awake()
        {
            if (Application.isEditor) return;
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
}
