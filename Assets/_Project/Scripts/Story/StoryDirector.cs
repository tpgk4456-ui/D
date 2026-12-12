using System;
using EyesOnTheLight.Flow;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EyesOnTheLight.Story
{
    /// <summary>Opt-in, scene-owned service. Access Instance or place in a scene; nothing is auto-wired into S0.</summary>
    public sealed class StoryDirector : MonoBehaviour
    {
        private static StoryDirector instance;
        public static StoryDirector Instance => EnsureInstance();
        public DialogueBox Dialogue { get; private set; }
        public BarkPlayer Barks { get; private set; }
        public HintCard Hints { get; private set; }
        public QuestLog Quests { get; private set; }
        private DialogueDatabase database;
        private string resourceKey;
        public DialogueDatabase Database
        {
            get
            {
                if (database == null) LoadScene(gameObject.scene.name.Split('_')[0]);
                return database;
            }
        }
        public static StoryDirector EnsureInstance()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (instance == null || instance.gameObject.scene != scene)
            {
                instance = null;
                foreach (StoryDirector director in FindObjectsByType<StoryDirector>(FindObjectsInactive.Exclude))
                    if (director.gameObject.scene == scene) { instance = director; break; }
                if (instance == null) instance = new GameObject("Story Director").AddComponent<StoryDirector>();
            }
            instance.EnsureServices();
            return instance;
        }
        private void Awake() { instance = this; EnsureServices(); }
        private void OnEnable() { Localization.Changed -= LanguageChanged; Localization.Changed += LanguageChanged; }
        private void OnDisable() => Localization.Changed -= LanguageChanged;
        private void LanguageChanged()
        {
            // Destroyed in edit mode without OnDisable/OnDestroy: drop the stale subscription.
            if (this == null) { Localization.Changed -= LanguageChanged; return; }
            if (resourceKey == null) return;
            database = DialogueDatabase.Load(resourceKey);
            Dialogue.Relocalize(database);
            Barks.Relocalize(database);
            Hints.Relocalize(database);
        }
        private void Start()
        {
            if (database == null) LoadScene(gameObject.scene.name.Split('_')[0]);
        }
        public void LoadScene(string resourceKey, Transform head = null, Transform leftWrist = null)
        {
            // Explicit setup also runs in EditMode snapshot/tests, without lifecycle callbacks.
            Localization.Changed -= LanguageChanged;
            Localization.Changed += LanguageChanged;
            this.resourceKey = resourceKey;
            Configure(DialogueDatabase.Load(resourceKey), head != null ? head : Camera.main != null ? Camera.main.transform : null, leftWrist);
        }
        public void Configure(DialogueDatabase data, Transform head = null, Transform leftWrist = null)
        {
            database = data ?? throw new ArgumentNullException(nameof(data));
            EnsureServices();
            Dialogue.Configure(data, head);
            Barks.Configure(data, Dialogue, head);
            Hints.Configure(data, head);
            Quests.Configure(head, leftWrist);
        }
        private void EnsureServices()
        {
            if (Dialogue == null) Dialogue = FindOrCreate<DialogueBox>();
            if (Barks == null) Barks = FindOrCreate<BarkPlayer>();
            if (Hints == null) Hints = FindOrCreate<HintCard>();
            if (Quests == null) Quests = FindOrCreate<QuestLog>();
        }
        private T FindOrCreate<T>() where T : Component
        {
            foreach (T component in FindObjectsByType<T>(FindObjectsInactive.Exclude))
                if (component.gameObject.scene == gameObject.scene) return component;
            var go = new GameObject(typeof(T).Name);
            go.transform.SetParent(transform, false);
            return go.AddComponent<T>();
        }
        public void PlaySequence(string[] ids, Action onComplete = null) => Dialogue.PlaySequence(ids, onComplete);
        public bool Bark(string id) => Barks.Bark(id);
        public bool BarkOnce(string id) => Barks.BarkOnce(id);
        public bool ShowHint(string id) => Hints.Show(id);
        public bool CompleteHint(string id) => Hints.Complete(id);
        private void OnDestroy() { Localization.Changed -= LanguageChanged; if (instance == this) instance = null; }
    }
}
