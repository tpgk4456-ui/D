using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace EyesOnTheLight.Story
{
    public enum QuestState { Locked, Active, Done }

    public sealed class Quest
    {
        public string Id { get; }
        public string Title { get; }
        public bool Optional { get; }
        public int Progress { get; internal set; }
        public int Target { get; }
        public QuestState State { get; internal set; }
        internal Quest(string id, string title, int target, bool optional, QuestState state)
        { Id = id; Title = title; Target = target; Optional = optional; State = state; }
    }

    /// <summary>Scene-owned model. Locked quests ignore progress; done quests cannot regress.</summary>
    public sealed class QuestLogModel
    {
        private readonly Dictionary<string, Quest> byId = new Dictionary<string, Quest>(StringComparer.Ordinal);
        private readonly List<Quest> ordered = new List<Quest>();
        public ReadOnlyCollection<Quest> Quests { get; }
        public event Action<Quest> OnChanged;
        public QuestLogModel() { Quests = ordered.AsReadOnly(); }
        public Quest Get(string id) => byId[id];
        public bool TryGet(string id, out Quest quest) => byId.TryGetValue(id, out quest);

        public Quest Add(string id, string title, int target = 1, bool optional = false, bool locked = false)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("An id is required.", nameof(id));
            if (string.IsNullOrWhiteSpace(title)) throw new ArgumentException("A title is required.", nameof(title));
            if (target < 1) throw new ArgumentOutOfRangeException(nameof(target));
            var quest = new Quest(id, title, target, optional, locked ? QuestState.Locked : QuestState.Active);
            byId.Add(id, quest);
            ordered.Add(quest);
            OnChanged?.Invoke(quest);
            return quest;
        }
        public bool Activate(string id)
        {
            Quest quest = Get(id);
            if (quest.State != QuestState.Locked) return false;
            quest.State = QuestState.Active;
            OnChanged?.Invoke(quest);
            return true;
        }
        public bool SetProgress(string id, int progress)
        {
            Quest quest = Get(id);
            if (quest.State != QuestState.Active) return false;
            progress = Math.Max(0, Math.Min(quest.Target, progress));
            if (quest.Progress == progress) return false;
            quest.Progress = progress;
            if (progress == quest.Target) quest.State = QuestState.Done;
            OnChanged?.Invoke(quest);
            return true;
        }
        public bool AddProgress(string id, int amount = 1) =>
            SetProgress(id, (int)Math.Max(0L, Math.Min(int.MaxValue, (long)Get(id).Progress + amount)));
        public bool Complete(string id) => SetProgress(id, Get(id).Target);
    }
}
