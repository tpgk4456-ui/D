using EyesOnTheLight.Flow;
using EyesOnTheLight.Story;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EyesOnTheLight.Tests
{
    public sealed class StoryUiTests
    {
        [Test]
        public void QueuedSideBarkKeepsFirstDirectionAndDisplaysBoatSpeakerTag()
        {
            var root = new GameObject("Side bark test");
            try
            {
                var data = DialogueDatabase.Parse(StoryModelTests.Json.Replace("끝", "{side}!")
                    .Replace("베드로", "안드레 (배에서)"));
                var dialogue = root.AddComponent<DialogueBox>();
                dialogue.Configure(data);
                var barks = root.AddComponent<BarkPlayer>();
                barks.Configure(data, dialogue);
                dialogue.PlaySequence(new[] { "a" });
                Assert.That(barks.BarkOnce("b", "왼쪽"), Is.True);
                Assert.That(barks.BarkOnce("b", "오른쪽"), Is.False);
                dialogue.Skip();
                var labels = root.GetComponentsInChildren<Text>(true).Where(t => t.transform.parent.name == "Bark");
                Assert.That(labels.Single(t => t.name == "Line").text, Is.EqualTo("왼쪽!"));
                Assert.That(labels.Single(t => t.name == "Speaker").text, Is.EqualTo("안드레 (배에서)"));
                Assert.That(data.GetLine("b").Text, Is.EqualTo("{side}!"));
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void SharedViewsUseKoreanFontAndNeverInterceptUiRaysOrGrabbing()
        {
            var root = new GameObject("Story UI Test");
            try
            {
                var data = DialogueDatabase.Parse(StoryModelTests.Json);
                var dialogue = root.AddComponent<DialogueBox>();
                dialogue.Configure(data);
                var barks = root.AddComponent<BarkPlayer>();
                barks.Configure(data, dialogue);
                var hints = root.AddComponent<HintCard>();
                hints.Configure(data);
                Font korean = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/Art/Fonts/NotoSansKR.ttf");
                Assert.That(korean, Is.Not.Null);
                Assert.That(UiFont.Default, Is.SameAs(korean));
                foreach (Text text in root.GetComponentsInChildren<Text>(true)) Assert.That(text.font, Is.SameAs(korean));
                foreach (Graphic graphic in root.GetComponentsInChildren<Graphic>(true)) Assert.That(graphic.raycastTarget, Is.False);
                foreach (CanvasGroup group in root.GetComponentsInChildren<CanvasGroup>(true)) Assert.That(group.blocksRaycasts, Is.False);
                Assert.That(root.GetComponentsInChildren<BaseRaycaster>(true), Is.Empty);
                Assert.That(root.GetComponentsInChildren<Collider>(true), Is.Empty);
                dialogue.PlaySequence(new[] { "a" });
                Assert.That(dialogue.IsOpen, Is.True);
                barks.Bark("b");
                Assert.That(barks.CurrentId, Is.Null, "Bark must wait while dialogue is open.");
                Assert.That(barks.State.PendingCount, Is.EqualTo(1));
                hints.Show("h");
                Assert.That(hints.IsShowing, Is.True);
                Assert.That(hints.Complete("h"), Is.True);
                Assert.That(hints.Complete("h"), Is.False);
                dialogue.Cancel();
                Assert.That(dialogue.IsOpen, Is.False);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void WristVisibilityRequiresPalmDotStrictlyGreaterThanPointSix()
        {
            Assert.That(QuestLog.IsPalmFacingHead(Vector3.up, Vector3.up), Is.True);
            Assert.That(QuestLog.IsPalmFacingHead(Vector3.down, Vector3.up), Is.False);
            Assert.That(QuestLog.IsPalmFacingHead(Vector3.up, new Vector3(0.8f, 0.6f, 0)), Is.False);
            Assert.That(QuestLog.IsPalmFacingHead(Vector3.zero, Vector3.up), Is.False);
        }
    }
}
