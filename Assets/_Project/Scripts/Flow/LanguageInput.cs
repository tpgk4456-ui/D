using UnityEngine;
using UnityEngine.InputSystem;

namespace EyesOnTheLight.Flow
{
    public sealed class LanguageInput : MonoBehaviour
    {
        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.f10Key.wasPressedThisFrame) Localization.Toggle();
        }
    }
}
