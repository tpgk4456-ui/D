using EyesOnTheLight.Boat;
using EyesOnTheLight.Obstacles;
using EyesOnTheLight.Shore;
using EyesOnTheLight.Story;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EyesOnTheLight.Flow
{
    /// <summary>One dev API shared by keyboard shortcuts and the full-flow smoke test.</summary>
    public sealed class DebugSceneControls : MonoBehaviour
    {
        public static bool Available => Debug.isDebugBuild || Application.isEditor;
        private static bool fastTransitions;
        public static bool FastTransitions
        {
            get => Available && fastTransitions;
            set { fastTransitions = Available && value; }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetTestState() => fastTransitions = false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (Available && SceneFlow.EnsureInstance().GetComponent<DebugSceneControls>() == null)
                SceneFlow.Instance.gameObject.AddComponent<DebugSceneControls>();
        }

        private void Update()
        {
            if (!Available || Keyboard.current == null) return;
            var keys = Keyboard.current;
            if (keys.f5Key.wasPressedThisFrame) Jump(SceneNames.S0_Lakeshore);
            else if (keys.f6Key.wasPressedThisFrame) Jump(SceneNames.S1_Boat);
            else if (keys.f7Key.wasPressedThisFrame) Jump(SceneNames.S2_WalkOnWater);
            else if (keys.f8Key.wasPressedThisFrame) Jump(SceneNames.S3_ReachJesus);
            else if (keys.tabKey.wasPressedThisFrame) SkipDialogue();
            else if (keys.f9Key.wasPressedThisFrame) CompleteObjective();
        }

        public static bool Jump(string scene)
        {
            if (!Available || SceneFlow.EnsureInstance().IsTransitioning) return false;
            if (scene == SceneNames.S2_WalkOnWater) RunStats.Reset();
            SceneFlow.EnsureInstance().GoTo(scene);
            return true;
        }

        public static bool SkipDialogue()
        {
            if (!Available) return false;
            var box = FindAnyObjectByType<DialogueBox>();
            if (box == null || !box.IsOpen) return false;
            box.Skip();
            return true;
        }

        public static bool CompleteObjective()
        {
            if (!Available) return false;
            var shore = FindAnyObjectByType<ShoreSceneController>();
            if (shore != null) return shore.DebugCompleteObjective();
            var progress = FindAnyObjectByType<BoatProgress>();
            if (progress != null)
            {
                SkipDialogue();
                progress.Model.SetProgress(1f);
                return true;
            }
            var walking = FindAnyObjectByType<WalkOnWaterDirector>();
            if (walking == null || walking.HasArrived) return false;
            SkipDialogue();
            walking.spawner.DebugCompleteWalk();
            var player = walking.player;
            Vector3 delta = player.Forward * -3f + walking.lightTarget.position - player.head.position;
            delta.y = 0f;
            var controller = player.originRoot.GetComponent<CharacterController>();
            bool enabled = controller != null && controller.enabled;
            if (enabled) controller.enabled = false;
            player.originRoot.position += delta;
            if (enabled) controller.enabled = true;
            player.gauge?.SetSpring(1f);
            return true;
        }
    }
}
