using System;
using System.Collections.Generic;

namespace EyesOnTheLight.Story
{
    /// <summary>One current item plus pending items. New duplicates replace older pending copies.</summary>
    public abstract class PresentationQueue
    {
        private readonly int capacity;
        private readonly List<string> pending = new List<string>();
        private readonly HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
        public string CurrentId { get; private set; }
        public int PendingCount => pending.Count;
        protected PresentationQueue(int pendingCapacity) { capacity = pendingCapacity; }

        public bool Enqueue(string id, bool once = false)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("An id is required.", nameof(id));
            if ((once && (seen.Contains(id) || pending.Contains(id))) || CurrentId == id) return false;
            pending.Remove(id);
            if (pending.Count == capacity) pending.RemoveAt(0);
            pending.Add(id);
            return true;
        }
        // A bark remains pending while dialogue is open; the caller decides when to promote it.
        public bool TryStartNext()
        {
            if (CurrentId != null || pending.Count == 0) return false;
            CurrentId = pending[0];
            pending.RemoveAt(0);
            seen.Add(CurrentId);
            return true;
        }
        public bool Complete(string id)
        {
            if (id != null && CurrentId == id) { CurrentId = null; return true; }
            if (id == null || !pending.Remove(id)) return false;
            seen.Add(id);
            return true;
        }
        public bool HasSeen(string id) => seen.Contains(id);
        public void Clear()
        {
            CurrentId = null;
            pending.Clear();
            seen.Clear();
        }
    }
    public sealed class BarkQueueState : PresentationQueue
    {
        public BarkQueueState() : base(2) { }
        public static double Duration(string text) => 2.2 + 0.06 * (text?.Length ?? 0);
    }
    public sealed class HintQueueState : PresentationQueue
    {
        public HintQueueState() : base(int.MaxValue) { }
    }
}
