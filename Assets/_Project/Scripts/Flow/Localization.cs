using System;
using System.Collections.Generic;
using System.Globalization;
using EyesOnTheLight.Story;
using UnityEngine;

namespace EyesOnTheLight.Flow
{
    public enum Language { English, Korean }

    /// <summary>JSON tables shared by all views; the saved choice overrides the English default.</summary>
    public static class Localization
    {
        public const string PreferenceKey = "EyesOnTheLight.Language";
        private static Language? selected;
        private static readonly Dictionary<Language, IReadOnlyDictionary<string, string>> tables =
            new Dictionary<Language, IReadOnlyDictionary<string, string>>();
        public static event Action Changed;
        public static Language Current => selected ?? (selected =
            PlayerPrefs.GetInt(PreferenceKey, 0) == 1 ? Language.Korean : Language.English).Value;
        public static string Code(Language language) => language == Language.Korean ? "ko" : "en";
        public static void SetLanguage(Language language, bool persist = true)
        {
            if (language != Language.English && language != Language.Korean)
                throw new ArgumentOutOfRangeException(nameof(language));
            bool changed = Current != language;
            selected = language;
            if (persist)
            {
                PlayerPrefs.SetInt(PreferenceKey, (int)language);
                PlayerPrefs.Save();
            }
            if (changed) Changed?.Invoke();
        }
        public static void Toggle() => SetLanguage(Current == Language.English ? Language.Korean : Language.English);
        public static IReadOnlyDictionary<string, string> Table(Language language)
        {
            if (!tables.TryGetValue(language, out var table))
            {
                var asset = Resources.Load<TextAsset>("Strings/" + Code(language));
                if (asset == null) throw new InvalidOperationException("Missing string table: " + Code(language));
                tables.Add(language, table = DialogueDatabase.ParseStrings(asset.text));
            }
            return table;
        }
        public static string Text(string key) => Table(Current)[key];
        public static string Format(string key, params object[] values) =>
            string.Format(CultureInfo.InvariantCulture, Text(key), values);
        public static string Resolve(string keyOrText) => Table(Current).TryGetValue(keyOrText, out var value) ? value : keyOrText;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { selected = null; tables.Clear(); Changed = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if (UnityEngine.Object.FindAnyObjectByType<LanguageInput>() != null) return;
            var host = new GameObject("Language Input");
            UnityEngine.Object.DontDestroyOnLoad(host);
            host.AddComponent<LanguageInput>();
        }
    }

}
