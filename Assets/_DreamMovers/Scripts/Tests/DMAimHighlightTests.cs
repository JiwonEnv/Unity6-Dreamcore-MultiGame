#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DreamMovers.Tests
{
    /// <summary>
    /// The line goes around the thing alone. Unity joins what never moves into one mesh as the scene loads, so the mesh of
    /// one sign can hold the whole workshop.
    /// </summary>
    public class DMAimHighlightTests
    {
        [UnityTest, Timeout(60000)]
        public IEnumerator TheLineGoesAroundTheThingAlone([Values("Workshop", "WaitingRoom")] string scene)
        {
            LogAssert.ignoreFailingMessages = true;
            yield return SceneManager.LoadSceneAsync($"Assets/_DreamMovers/Scenes/{scene}.unity", LoadSceneMode.Single);
            yield return null;
            int joined = 0;
            var wrong = new List<string>();
            foreach (DMInteractable thing in Object.FindObjectsByType<DMInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID))
            {
                foreach (MeshFilter filter in thing.GetComponentsInChildren<MeshFilter>())
                {
                    if (filter.sharedMesh == null || !filter.TryGetComponent(out MeshRenderer renderer) || !renderer.enabled)
                    {
                        continue;
                    }
                    joined += renderer.isPartOfStaticBatch ? 1 : 0;
                    DMAimHighlight.PartOf(filter, renderer, out int first, out int count, out Matrix4x4 place);
                    Bounds itself = renderer.bounds;
                    itself.Expand(0.02f);
                    for (int i = first; i < first + count; i++)
                    {
                        Bounds drawn = GeometryUtility.CalculateBounds(Corners(filter.sharedMesh.GetSubMesh(i).bounds), place);
                        if (!itself.Contains(drawn.min) || !itself.Contains(drawn.max))
                        {
                            wrong.Add($"{thing.name}/{filter.name} part {i} of {filter.sharedMesh.subMeshCount}: {drawn} for {renderer.bounds}");
                        }
                    }
                }
            }
            Assert.IsEmpty(wrong, $"{wrong.Count} parts lie outside, for example {(wrong.Count > 0 ? wrong[0] : "")}");
            if (scene == "Workshop")
            {
                Assert.Greater(joined, 0, "this test is about joined meshes");
            }
        }

        static Vector3[] Corners(Bounds of)
        {
            var corners = new Vector3[8];
            for (int i = 0; i < 8; i++)
            {
                corners[i] = of.center + Vector3.Scale(of.extents, new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2 & 1) * 2 - 1));
            }
            return corners;
        }
    }
}
#endif
