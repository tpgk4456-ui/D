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
            var terrain = Object.FindAnyObjectByType<Terrain>();
            Assert.That(terrain, Is.Not.Null);
            var data = terrain.terrainData;
            var material = terrain.materialTemplate;
            Assert.That(material.shader.name, Is.EqualTo("Universal Render Pipeline/Terrain/Lit"));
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
                Assert.That(terrain.terrainData, Is.SameAs(data), "Sunset keeps hand-sculpted terrain");
                Assert.That(terrain.materialTemplate, Is.SameAs(material), "Sunset keeps the lit terrain material");
                Assert.That(terrain.enabled && terrain.drawHeightmap, Is.True);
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
