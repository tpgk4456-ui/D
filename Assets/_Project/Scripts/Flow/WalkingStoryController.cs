using EyesOnTheLight.Obstacles;
using EyesOnTheLight.Story;
using UnityEngine;

namespace EyesOnTheLight.Flow
{
    [DefaultExecutionOrder(-300)]
    public sealed class WalkingStoryController : MonoBehaviour
    {
        public WalkOnWaterDirector director;
        public StoryDirector Story { get; private set; }
        private WindUpGauge gauge;
        private SinkRescueController sink;
        private ArmSwingLocomotion arm;
        private FearLookDetector fear;
        private bool begun, running, wound, walked, lowSpring, fearHint;
        private float walkDistance, idleTime;
        private float reminderDistance;
        private bool reminder;

        private void Awake() => SetPaused(true);

        public void BeginOpening()
        {
            if (begun) return;
            begun = true;
            gauge = director.player.gauge;
            sink = director.player.sinkController;
            arm = director.player.originRoot.GetComponent<ArmSwingLocomotion>();
            fear = director.player.Fear;
            Story = StoryDirector.Instance;
            Story.LoadScene("S2", director.player.head);
            Story.Dialogue.OnOpened += Pause;
            Story.Dialogue.OnClosed += Resume;
            gauge.OnSpringChanged += SpringChanged;
            gauge.OnFocusChanged += FocusChanged;
            if (arm != null) arm.OnWalked += Walked;
            if (fear != null) fear.OnFearLook += FearLook;
            if (sink != null) { sink.OnSinking.AddListener(Sinking); sink.OnRescued.AddListener(Rescued); }
            director.spawner.OnSectionChanged += SectionChanged;
            director.OnRunStep += RunStep;
            director.OnNearLight += NearLight;
            director.OnArrived += Arrived;
            ObstacleEvents.OnWarning += Warning;
            ObstacleEvents.OnHit += Hit;
            ObstacleEvents.OnDeflected += Deflected;
            ObstacleEvents.OnPassed += Passed;
            // Let T4 teach winding rather than finishing immediately on the default full spring.
            gauge.SetSpring(0.5f);
            Story.PlaySequence(new[] { "S2_01", "S2_02", "S2_03", "S2_04" }, () =>
            {
                running = true;
                director.Begin();
                // OnClosed fires before the sequence completion callback (also for a fast Skip).
                // Resume all participants only after Begin has initialized and started the spawner.
                SetPaused(Story.Dialogue.IsOpen);
                Story.Hints.ShowOnce("T4");
            });
        }

        private void Pause() => SetPaused(true);
        private void Resume() => SetPaused(!running);
        private void SetPaused(bool paused)
        {
            if (director == null) return;
            director.Paused = paused;
            var player = director.player;
            if (player.gauge != null) player.gauge.Paused = paused;
            if (player.sinkController != null) player.sinkController.Paused = paused;
            if (player.originRoot != null)
            {
                var locomotion = player.originRoot.GetComponent<ArmSwingLocomotion>();
                if (locomotion != null) locomotion.Paused = paused;
            }
            if (director.spawner != null) director.spawner.Paused = paused;
        }
        private void SpringChanged(float spring)
        {
            if (!running) return;
            if (!wound && spring >= 0.999f)
            {
                wound = true;
                Story.CompleteHint("T4");
                Story.Hints.ShowOnce("T5");
            }
            if (spring < 0.3f && !lowSpring)
            {
                lowSpring = true;
                Story.Hints.ShowOnce("T6");
            }
            if (lowSpring && spring >= 0.999f) Story.CompleteHint("T6");
            if (fearHint && gauge.IsFocused) Story.CompleteHint("T11");
        }
        private void FocusChanged(bool focused)
        {
            if (focused && fearHint) Story.CompleteHint("T11");
        }
        private void Walked(float distance)
        {
            if (!running) return;
            idleTime = 0f;
            if (reminder)
            {
                reminderDistance += distance;
                if (reminderDistance >= 3f) { Story.CompleteHint("T5"); reminder = false; }
            }
            if (!wound || walked) return;
            walkDistance += distance;
            if (walkDistance < 3f) return;
            walked = true;
            Story.CompleteHint("T5");
            Story.BarkOnce("S2_10");
        }
        private void RunStep(float dt)
        {
            idleTime = gauge.Spring >= 0.999f ? idleTime + dt : 0f;
            if (!wound || idleTime < 8f) return;
            idleTime = 0f;
            if (Story.Hints.Show("T5")) { reminder = true; reminderDistance = 0f; }
        }
        private void SectionChanged(StageSection section)
        {
            if (section.sectionName == "Storm") Story.BarkOnce("S2_30");
        }
        private void Warning(ObstacleBase obstacle, ObstacleSide side)
        {
            if (!running || obstacle.Context != director.player) return;
            string direction = side == ObstacleSide.Left ? "left" : "right";
            switch (obstacle.Type)
            {
                case ObstacleType.FloatingDebris:
                    Story.Hints.ShowOnce("T7"); WarningBark("S2_11"); break;
                case ObstacleType.FlyingDebris:
                    Story.Hints.ShowOnce("T8"); WarningBark("S2_20", direction); break;
                case ObstacleType.SideWave:
                    Story.Hints.ShowOnce("T9"); WarningBark("S2_31", direction); break;
                case ObstacleType.Lightning:
                    Story.Hints.ShowOnce("T10"); break;
                case ObstacleType.WaveWall:
                    Story.Hints.ShowOnce("T12"); WarningBark("S2_40"); break;
            }
        }
        private void WarningBark(string id, string side = null)
        {
            bool first = !Story.Barks.State.HasSeen(id);
            if (!first && Random.Range(0, 3) != 0) return;
            if (side != null)
            {
                if (first) Story.Barks.BarkOnce(id, side);
                else Story.Barks.Bark(id, side);
            }
            else if (first) Story.BarkOnce(id);
            else Story.Bark(id);
        }
        private void Deflected(FlyingDebris debris)
        {
            if (debris.Context != director.player) return;
            Story.BarkOnce("S2_21"); Story.CompleteHint("T8");
        }
        private void Hit(ObstacleType type)
        {
            if (!running) return;
            if (type == ObstacleType.FlyingDebris) { Story.BarkOnce("S2_22"); Story.CompleteHint("T8"); }
        }
        private void Passed(ObstacleBase obstacle)
        {
            if (obstacle.Context != director.player) return;
            switch (obstacle.Type)
            {
                case ObstacleType.FloatingDebris: Story.CompleteHint("T7"); break;
                case ObstacleType.FlyingDebris: Story.CompleteHint("T8"); break;
                case ObstacleType.SideWave: Story.CompleteHint("T9"); break;
                case ObstacleType.Lightning: Story.CompleteHint("T10"); break;
                case ObstacleType.WaveWall:
                    Story.Bark("S2_41"); Story.CompleteHint("T12"); break;
            }
        }
        private void FearLook()
        {
            if (!running) return;
            fearHint = true;
            Story.BarkOnce("S2_32"); Story.Hints.ShowOnce("T11");
        }
        private void Sinking() { Story.BarkOnce("S2_50"); Story.Hints.ShowOnce("T13"); }
        private void Rescued() { Story.BarkOnce("S2_51"); Story.CompleteHint("T13"); }
        private void NearLight() { Story.BarkOnce("S2_60"); Story.Hints.ShowOnce("T14"); }
        private void Arrived() { Story.CompleteHint("T14"); running = false; SetPaused(true); }

        private void OnDestroy()
        {
            if (!begun) return;
            if (Story != null) { Story.Dialogue.OnOpened -= Pause; Story.Dialogue.OnClosed -= Resume; }
            if (gauge != null) { gauge.OnSpringChanged -= SpringChanged; gauge.OnFocusChanged -= FocusChanged; }
            if (arm != null) arm.OnWalked -= Walked;
            if (fear != null) fear.OnFearLook -= FearLook;
            if (sink != null) { sink.OnSinking.RemoveListener(Sinking); sink.OnRescued.RemoveListener(Rescued); }
            if (director.spawner != null) director.spawner.OnSectionChanged -= SectionChanged;
            director.OnRunStep -= RunStep;
            director.OnNearLight -= NearLight;
            director.OnArrived -= Arrived;
            ObstacleEvents.OnWarning -= Warning;
            ObstacleEvents.OnHit -= Hit;
            ObstacleEvents.OnDeflected -= Deflected;
            ObstacleEvents.OnPassed -= Passed;
        }
    }
}
