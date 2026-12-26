#if UNITY_EDITOR
using System;
using System.Collections;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace DreamMovers.Tests
{
    /// <summary>What most tests that play need: waiting for something with a limit, and leaving nothing behind.</summary>
    public static class DMTestKit
    {
        /// <summary>Fails the test when it does not happen in time.</summary>
        public static IEnumerator Until(Func<bool> done, float seconds, string what)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (!done())
            {
                Assert.Less(Time.realtimeSinceStartup, until, $"timed out: {what}");
                yield return null;
            }
        }

        /// <summary>Closes the room if there is one, and leaves no scene behind for the tests that build in the open one.</summary>
        public static IEnumerator LeaveRoom()
        {
            if (NetworkManager.Singleton == null)
            {
                yield break;
            }
            DMRoomFlow.Unhook();
            NetworkManager.Singleton.Shutdown();
            Object.Destroy(NetworkManager.Singleton.gameObject);
            yield return null;
            Scene played = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene($"After {played.name}"));
            yield return SceneManager.UnloadSceneAsync(played);
        }
    }
}
#endif
