#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using ProcLevelGen;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using static DreamMovers.Tests.DMTestKit;

namespace DreamMovers.Tests
{
    /// <summary>Every room of a dream has a name, corridors have none, and the player reads it once when walking in.</summary>
    public class DMPlacesTests
    {
        string settingsPath;

        [SetUp]
        public void SetUp()
        {
            settingsPath = Path.Combine(Application.temporaryCachePath, $"dm_settings_places_{System.Guid.NewGuid():N}.json");
            DMSettings.PathOverride = settingsPath;
            DMSettings.Reload();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            yield return LeaveRoom();
            File.Delete(settingsPath);
            DMSettings.PathOverride = null;
            DMSettings.Reload();
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator RoomsTellTheirNamesOnce()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return SceneManager.LoadSceneAsync("Assets/_DreamMovers/Scenes/ProcGen.unity", LoadSceneMode.Single);
            yield return null;
            NetworkManager.Singleton.StartHost();
            yield return Until(() => DMGameState.Instance != null && DMGameState.Instance.RoundState == DMRoundState.Playing && DMDoll.Local != null, 60f, "the dream");
            foreach (DMMonster monster in DMMonster.All)
            {
                monster.ThinkPaused = true;
            }

            PLGGenerator map = DMLevelSync.Map;
            int parlor = -1;
            int corridor = -1;
            for (int i = 0; i < map.Layout.Modules.Count; i++)
            {
                PLGPlacedModule placed = map.Layout.Modules[i];
                if (placed.Removed)
                {
                    continue;
                }
                PLGModuleDef def = map.Modules[placed.Def];
                Pose room = map.GetModulePose(i);
                string name = DMPlaces.NameAt(room.position);
                Assert.AreEqual(def.Role == PLGRole.Corridor, name == null, $"{def.Name}: {name}");
                // Almost at the end of its longer side, however it was turned.
                Vector3 inside = PLGSpace.ToUnity(new Vector2(def.Size.x * 0.49f, 0f));
                Assert.AreEqual(name, DMPlaces.NameAt(room.position + room.rotation * inside), $"{def.Name}, at its edge");
                parlor = def.Role == PLGRole.Room ? i : parlor;
                corridor = def.Role == PLGRole.Corridor ? i : corridor;
            }
            Assert.IsNull(DMPlaces.NameAt(Vector3.one * 1000f), "outside");

            Label label = Object.FindFirstObjectByType<DMHudView>().Root.Q<Label>("place");
            string parlorName = DMPlaces.NameAt(map.GetModulePose(parlor).position);
            yield return Stand(map, parlor);
            yield return Until(() => DMMotion.IsShown(label) && label.text == parlorName, 5f, "the name");
            Assert.That(new DMPointed(map.GetModulePose(parlor).position, null).Name, Does.Contain(parlorName), "pointed at the floor there");
            yield return Until(() => !DMMotion.IsShown(label), 10f, "gone again");
            if (corridor >= 0)
            {
                yield return Stand(map, corridor);
                yield return Stand(map, parlor);
                Assert.IsFalse(DMMotion.IsShown(label), "back in the same room");
            }
            yield return Stand(map, 0);
            yield return Until(() => DMMotion.IsShown(label) && label.text != parlorName, 5f, "the next room");
        }

        /// <summary>Longer than the screen needs to notice.</summary>
        static IEnumerator Stand(PLGGenerator map, int room)
        {
            DMDoll.Local.OwnerTeleport(map.GetModulePose(room).position + Vector3.up * 0.1f, 0f);
            yield return new WaitForSeconds(0.6f);
        }
    }
}
#endif
