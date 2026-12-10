using System;
using EyesOnTheLight.Flow;
using UnityEngine;

namespace EyesOnTheLight.Story
{
    public sealed partial class DialogueDatabase
    {
        public static DialogueDatabase Load(string scene)
        {
            string code = Localization.Code(Localization.Current);
            string other = code == "en" ? "ko" : "en";
            var primary = Resources.Load<TextAsset>("Dialogue/" + code + "/" + scene);
            var alternate = Resources.Load<TextAsset>("Dialogue/" + other + "/" + scene);
            if (primary == null && alternate == null) throw new InvalidOperationException("Missing dialogue scene: " + scene);
            if (primary == null)
            {
                Debug.LogWarning("Missing dialogue " + code + "/" + scene + "; using " + other);
                return Parse(alternate.text);
            }
            return WithFallback(Parse(primary.text), alternate != null ? Parse(alternate.text) : null,
                id => Debug.LogWarning("Missing dialogue id " + code + "/" + scene + "/" + id + "; using " + other));
        }
    }
}
