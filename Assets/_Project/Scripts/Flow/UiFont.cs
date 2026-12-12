using UnityEngine;
using UnityEngine.UI;

namespace EyesOnTheLight.Flow
{
    /// <summary>Resources/UiFont references the original Art/Fonts/NotoSansKR.ttf for player builds.</summary>
    public sealed class UiFont : ScriptableObject
    {
        [SerializeField] private Font koreanFont;
        private static Font cached;

        public static Font Default
        {
            get
            {
                if (cached != null) return cached;
                UiFont settings = Resources.Load<UiFont>("UiFont");
                cached = settings != null ? settings.koreanFont : null;
                if (cached == null) cached = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return cached;
            }
        }

        public static void Apply(Component root, Font font = null)
        {
            if (root == null) return;
            foreach (Text text in root.GetComponentsInChildren<Text>(true)) text.font = font != null ? font : Default;
        }
    }
}
