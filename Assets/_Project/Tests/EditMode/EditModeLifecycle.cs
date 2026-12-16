using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace EyesOnTheLight.Tests
{
    /// <summary>EditMode neither dispatches OnEnable/OnDisable nor allows SendMessage; call them directly.</summary>
    internal static class EditModeLifecycle
    {
        public static void InvokeLifecycle(this MonoBehaviour target, string method)
        {
            var info = target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(info, Is.Not.Null, target.GetType().Name + "." + method);
            info.Invoke(target, null);
        }
    }
}
