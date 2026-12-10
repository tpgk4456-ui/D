using System;
using System.IO;
using System.Linq;
using EyesOnTheLight.Flow;
using EyesOnTheLight.Obstacles;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace EyesOnTheLight.Tests
{
    public sealed class ObstacleAudioTests
    {
        private static readonly string[] Names = {
            "storm_ambience_loop", "calm_shore_loop", "wind_gust", "wave_roar", "wave_wall_rumble",
            "lightning_charge", "thunder_crack", "boom_creak", "barrel_roll", "splash_small", "splash_big",
            "hit_thud", "deflect_whack", "water_scoop", "water_toss", "knot_pull", "oar_stroke",
            "ui_advance", "hint_chime", "quest_done", "rescue_swell" };

        [Test]
        public void EveryProceduralWavHasCorrectPcmHeadroomEnergyAndLoopSeam()
        {
            foreach (string name in Names)
            {
                string path = Path.Combine(Application.dataPath, "_Project/Audio/" + name + ".wav");
                Assert.That(File.Exists(path), Is.True, name);
                using (var reader = new BinaryReader(File.OpenRead(path)))
                {
                    Assert.That(new string(reader.ReadChars(4)), Is.EqualTo("RIFF"));
                    reader.ReadInt32();
                    Assert.That(new string(reader.ReadChars(4)), Is.EqualTo("WAVE"));
                    byte[] pcm = null;
                    while (reader.BaseStream.Position + 8 <= reader.BaseStream.Length)
                    {
                        string id = new string(reader.ReadChars(4));
                        int size = reader.ReadInt32();
                        long next = reader.BaseStream.Position + size + (size & 1);
                        if (id == "fmt ")
                        {
                            Assert.That(reader.ReadInt16(), Is.EqualTo(1), name + " PCM");
                            Assert.That(reader.ReadInt16(), Is.EqualTo(1), name + " mono");
                            Assert.That(reader.ReadInt32(), Is.EqualTo(44100), name);
                            reader.ReadInt32(); reader.ReadInt16();
                            Assert.That(reader.ReadInt16(), Is.EqualTo(16), name);
                        }
                        else if (id == "data") pcm = reader.ReadBytes(size);
                        reader.BaseStream.Position = next;
                    }
                    Assert.That(pcm, Is.Not.Null);
                    double energy = 0, peak = 0;
                    for (int i = 0; i < pcm.Length; i += 2)
                    {
                        double value = BitConverter.ToInt16(pcm, i) / 32768d;
                        peak = Math.Max(peak, Math.Abs(value)); energy += value * value;
                    }
                    Assert.That(20 * Math.Log10(peak), Is.InRange(-3.01, -2.5), name);
                    Assert.That(Math.Sqrt(energy / (pcm.Length / 2)), Is.GreaterThan(0.001), name);
                    Assert.That(Math.Abs(BitConverter.ToInt16(pcm, 0) - BitConverter.ToInt16(pcm, pcm.Length - 2)), Is.LessThanOrEqualTo(1), name);
                }
                var importer = (AudioImporter)AssetImporter.GetAtPath("Assets/_Project/Audio/" + name + ".wav");
                Assert.That(importer.forceToMono, Is.True);
                Assert.That(importer.defaultSampleSettings.loadType, Is.EqualTo(name.Contains("_loop") ? AudioClipLoadType.Streaming :
                    name == "barrel_roll" ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad));
            }
        }

        [Test]
        public void EveryObstacleFactoryDefaultHasPositionedWarningAudio()
        {
            var root = new GameObject("Audio obstacle test");
            try
            {
                var head = new GameObject("Head").transform; head.SetParent(root.transform, false); head.localPosition = Vector3.up * 1.7f;
                var context = new PlayerContext { head = head, originRoot = root.transform };
                foreach (ObstacleType type in Enum.GetValues(typeof(ObstacleType)))
                {
                    var obstacle = ObstacleFactory.Create(type, context, ObstacleSide.Left, parent: root.transform);
                    Assert.That(obstacle.telegraphAudio.clip, Is.Not.Null, type.ToString());
                    Assert.That(obstacle.telegraphAudio.spatialBlend, Is.EqualTo(1f));
                    Assert.That(obstacle.telegraphAudio.minDistance, Is.EqualTo(3f));
                    Assert.That(obstacle.telegraphAudio.rolloffMode, Is.EqualTo(AudioRolloffMode.Logarithmic));
                    Assert.That(obstacle.telegraphAudio.transform, Is.SameAs(obstacle.transform));
                }
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void PeripheralIndicatorShowsAtNinetyHidesAtZeroAndNeverCoversLight()
        {
            var root = new GameObject("Indicator test");
            try
            {
                var camera = root.AddComponent<Camera>(); camera.aspect = 1280f / 720f; camera.fieldOfView = 60;
                var threat = new GameObject("Threat").transform; threat.SetParent(root.transform); threat.localPosition = Vector3.right * 5;
                var light = new GameObject("Light").transform; light.SetParent(root.transform); light.position = camera.ViewportToWorldPoint(new Vector3(.92f, .5f, 10));
                var indicator = root.AddComponent<ThreatIndicator>();
                indicator.head = root.transform; indicator.threat = threat; indicator.lightTarget = light; indicator.telegraphing = true;
                Assert.That(ThreatIndicator.IsOutsideView(Vector3.forward, Vector3.right), Is.True);
                Assert.That(ThreatIndicator.IsOutsideView(Vector3.forward, Vector3.forward), Is.False);
                indicator.Step(1f);
                Assert.That(indicator.Alpha, Is.EqualTo(1f));
                Canvas.ForceUpdateCanvases();
                var panel = root.GetComponentInChildren<Canvas>();
                var rect = EditorTools.SceneSnapshot.StoryViewportRect(camera, (RectTransform)panel.transform);
                Vector3 point = camera.WorldToViewportPoint(light.position);
                Assert.That(rect.Contains(new Vector2(point.x, point.y)), Is.False);
                threat.localPosition = Vector3.forward * 5;
                indicator.Step(1f);
                Assert.That(indicator.Alpha, Is.Zero);
                Assert.That(root.GetComponentsInChildren<UnityEngine.UI.Graphic>(true).All(g => !g.raycastTarget), Is.True);
                threat.localPosition = Vector3.right * 5; indicator.Step(1f);
                indicator.telegraphing = false; indicator.Step(1f);
                Assert.That(indicator.Alpha, Is.Zero);
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
