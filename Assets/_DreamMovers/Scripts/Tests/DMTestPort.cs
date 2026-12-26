#if UNITY_EDITOR
using NUnit.Framework;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine.SceneManagement;

namespace DreamMovers.Tests
{
    /// <summary>
    /// Tests that start a scene's network by themselves would all use the port written in the scene. This gives them the one of
    /// -dmport=, so two editors can run different tests at the same time.
    /// </summary>
    [SetUpFixture]
    public class DMTestPort
    {
        [OneTimeSetUp]
        public void Watch() => SceneManager.sceneLoaded += UsePort;

        [OneTimeTearDown]
        public void Stop() => SceneManager.sceneLoaded -= UsePort;

        static void UsePort(Scene scene, LoadSceneMode mode)
        {
            if (NetworkManager.Singleton != null && !NetworkManager.Singleton.IsListening && NetworkManager.Singleton.TryGetComponent(out UnityTransport transport))
            {
                transport.ConnectionData.Port = DMSession.Port;
            }
        }
    }
}
#endif
