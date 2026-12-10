using System.Collections;
using System.Reflection;
using EyesOnTheLight.Flow;
using EyesOnTheLight.Shore;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EyesOnTheLight.Tests
{
    public sealed class MainlandSunsetTests
    {
        [UnityTest]
        public IEnumerator DepartureSunsetKeepsMainlandLitAndWalkAreaOnDrySand()
        {
            yield return SceneManager.LoadSceneAsync(SceneNames.S0_Lakeshore);
            yield return null;
            var shore = Object.FindAnyObjectByType<ShoreSceneController>();
            var land = GameObject.Find("S0 Mainland Terrain");
            Assert.That(land, Is.Not.Null);
            var filters = land.GetComponentsInChildren<MeshFilter>();
            var colors = new Color[filters.Length][];
            for (int i = 0; i < filters.Length; i++) colors[i] = filters[i].sharedMesh.colors;
            bool fastTransitions = DebugSceneControls.FastTransitions;
            float timeScale = Time.timeScale;
            try
            {
                DebugSceneControls.FastTransitions = false;
                Time.timeScale = 1;
                var sunset = (IEnumerator)typeof(ShoreSceneController)
                    .GetMethod("Sunset", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(shore, null);
                yield return shore.StartCoroutine(sunset);
                Assert.That(shore.sun.color.r, Is.GreaterThan(shore.sun.color.b + 0.4f));
                Assert.That(RenderSettings.ambientLight.r, Is.GreaterThan(RenderSettings.ambientLight.b));
                Assert.That(RenderSettings.fog, Is.True);
                for (int i = 0; i < filters.Length; i++)
                {
                    Assert.That(filters[i].sharedMesh.colors, Is.EqualTo(colors[i]));
                    foreach (Color color in colors[i])
                        Assert.That(color.a, Is.EqualTo(1f), "Mainland uses lit vertex colours at sunset");
                    Assert.That(filters[i].GetComponent<Renderer>().enabled, Is.True);
                }
                // Exercise the real desktop/room-scale walk boundary with the new terrain present.
                var inland = new Vector3(-50, shore.origin.position.y, 2);
                Assert.That(shore.walkArea.TryGround(inland, out _), Is.False);
                Assert.That(shore.walkArea.TryGround(shore.walkArea.Clamp(inland), out _), Is.True);
                LogAssert.NoUnexpectedReceived();
            }
            finally
            {
                DebugSceneControls.FastTransitions = fastTransitions;
                Time.timeScale = timeScale;
            }
        }
    }
}
