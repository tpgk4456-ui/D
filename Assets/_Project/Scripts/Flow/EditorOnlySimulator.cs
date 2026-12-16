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
            // With a real headset (Quest Link) the simulator would remove it from the Input System and
            // feed fake head and controller poses, so it must never be enabled alongside one.
            if (Application.isEditor && !DesktopMode.HeadsetAvailable()) return;
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
}
