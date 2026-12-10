using EyesOnTheLight.Flow;
using EyesOnTheLight.Story;
using UnityEngine;

namespace EyesOnTheLight.Boat
{
    [DefaultExecutionOrder(-300)]
    public sealed class BoatStoryController : MonoBehaviour
    {
        public BoatProgress progress;
        public SwingingBoom boom;
        public StormEvents storm;
        public Transform head;
        public StoryDirector Story { get; private set; }
        private float pushedBackTime, selectionTime;
        private bool warned;

        private void Start()
        {
            Story = StoryDirector.Instance;
            Story.LoadScene("S1", head);
            storm.StoryControlled = true;
            storm.OnLightRevealed += Reveal;
            storm.OnLightArrived += Arrived;
            storm.OnLightChosen += Choose;
            storm.OnWaitingForSelection += Waiting;
            progress.Model.OnProgressChanged += ProgressChanged;
            progress.OnHeadwindStep += Headwind;
            boom.OnWarning += Warning;
            boom.OnDodged += Dodge;
            boom.OnHit += Hit;
            Story.Dialogue.OnOpened += Pause;
            Story.Dialogue.OnClosed += Resume;
            Story.PlaySequence(new[] { "S1_01", "S1_02", "S1_03", "S1_04", "S1_05", "S1_06" },
                () => Story.Hints.ShowOnce("T1"));
        }

        private void Pause() { storm.RevealPaused = true; SetPaused(true); }
        private void Resume() { storm.RevealPaused = false; SetPaused(storm.LightRevealed); }
        private void SetPaused(bool paused)
        {
            progress.Model.Paused = boom.Paused = paused;
            storm.Paused = paused;
        }
        private void ProgressChanged(float value)
        {
            if (storm.LightRevealed) return;
            if (value >= 0.1f) Story.CompleteHint("T1");
            if (value >= 0.25f) Story.BarkOnce("S1_10");
            if (value >= 0.5f) Story.BarkOnce("S1_11");
            if (value >= 0.75f) Story.BarkOnce("S1_12");
        }
        private void Headwind(float dt, bool pushedBack)
        {
            pushedBackTime = pushedBack ? pushedBackTime + dt : 0f;
            if (pushedBackTime > 5f) Story.BarkOnce("S1_13");
        }
        private void Warning()
        {
            if (!warned)
            {
                warned = true;
                Story.Bark("S1_20");
                Story.Hints.ShowOnce("T2");
            }
            else if (Random.Range(0, 3) == 0) Story.Bark("S1_20");
        }
        private void Dodge() { Story.BarkOnce("S1_21"); Story.CompleteHint("T2"); }
        private void Hit() { Story.BarkOnce("S1_22"); Story.CompleteHint("T2"); }
        private void Reveal()
        {
            SetPaused(true);
            foreach (var rower in FindObjectsByType<DiscipleRower>()) rower.enabled = false;
            Story.CompleteHint("T1");
            Story.CompleteHint("T2");
            Story.CompleteHint("T1b");
            Story.CompleteHint("T1c");
        }
        private void Arrived()
        {
            Story.PlaySequence(new[] { "S1_30", "S1_31", "S1_32", "S1_33", "S1_34", "S1_35" }, () =>
            {
                Story.Hints.ShowOnce("T3");
                storm.AllowLightSelection();
            });
        }
        private void Waiting(float dt)
        {
            selectionTime += dt;
            if (selectionTime >= 4f) Story.BarkOnce("S1_36");
        }
        private void Choose()
        {
            Story.CompleteHint("T3");
            Story.PlaySequence(new[] { "S1_37" }, () => SceneFlow.EnsureInstance().GoTo(SceneNames.S2_WalkOnWater));
        }
        private void OnDestroy()
        {
            if (storm != null)
            {
                storm.OnLightRevealed -= Reveal;
                storm.OnLightArrived -= Arrived;
                storm.OnLightChosen -= Choose;
                storm.OnWaitingForSelection -= Waiting;
            }
            if (progress != null) { progress.Model.OnProgressChanged -= ProgressChanged; progress.OnHeadwindStep -= Headwind; }
            if (boom != null) { boom.OnWarning -= Warning; boom.OnDodged -= Dodge; boom.OnHit -= Hit; }
            if (Story == null) return;
            Story.Dialogue.OnOpened -= Pause;
            Story.Dialogue.OnClosed -= Resume;
        }
    }
}
