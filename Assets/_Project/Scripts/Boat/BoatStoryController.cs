using EyesOnTheLight.Flow;
using EyesOnTheLight.Story;
using UnityEngine;

namespace EyesOnTheLight.Boat
{
    [DefaultExecutionOrder(-300)]
    public sealed class BoatStoryController : MonoBehaviour
    {
        public BoatProgress progress;
        public StormEvents storm;
        public Transform head;
        public StoryDirector Story { get; private set; }
        private float idleTime, selectionTime;
        private bool openingEnded;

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
            progress.OnRowingStep += RowingStep;
            Story.Dialogue.OnOpened += Pause;
            Story.Dialogue.OnClosed += Resume;
            Story.PlaySequence(new[] { "S1_01", "S1_02", "S1_03", "S1_04", "S1_05", "S1_06" },
                () => { openingEnded = true; Story.Hints.ShowOnce("T1"); });
        }

        private void Pause() { storm.RevealPaused = true; SetPaused(true); }
        private void Resume() { storm.RevealPaused = false; SetPaused(false); }
        private void SetPaused(bool paused)
        {
            progress.Model.Paused = paused;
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
        private void RowingStep(float dt)
        {
            if (!openingEnded || storm.LightRevealed || progress.Model.HasReachedGoal) return;
            idleTime = progress.Speed < 0.5f ? idleTime + dt : 0f;
            if (idleTime >= 6f) Story.BarkOnce("S1_13");
        }
        private void Reveal()
        {
            // StormEvents has disabled thrust. Keep integrating its two-second glide.
            SetPaused(Story.Dialogue.IsOpen);
            Story.CompleteHint("T1");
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
            if (progress != null) { progress.Model.OnProgressChanged -= ProgressChanged; progress.OnRowingStep -= RowingStep; }
            if (Story == null) return;
            Story.Dialogue.OnOpened -= Pause;
            Story.Dialogue.OnClosed -= Resume;
        }
    }
}
