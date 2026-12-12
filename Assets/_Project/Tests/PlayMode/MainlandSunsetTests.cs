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
            Assert.That(filters, Has.Length.EqualTo(2));
            var materials = new Material[filters.Length];
            var meshes = new Mesh[filters.Length];
            // EditMode checks the source vertex colours/alpha. In PlayMode these filters
            // can reference an unreadable static batch, so only inspect rendering state.
            for (int i = 0; i < filters.Length; i++)
            {
                materials[i] = filters[i].GetComponent<Renderer>().sharedMaterial;
                meshes[i] = filters[i].sharedMesh;
                // Task 02 retextured the mainland with the Idyllic triplanar ground shader.
                Assert.That(materials[i].shader.name, Is.EqualTo("EyesOnTheLight/IdyllicGroundTriplanar"));
            }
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
                    Assert.That(filters[i].sharedMesh, Is.SameAs(meshes[i]), "Sunset keeps the mainland geometry");
                    Assert.That(filters[i].GetComponent<Renderer>().sharedMaterial, Is.SameAs(materials[i]),
                        "Sunset keeps the lit mainland material");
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
