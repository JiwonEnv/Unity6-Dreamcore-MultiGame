#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using ProcLevelGen;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;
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
                Assert.AreEqual(def.Role != PLGRole.Corridor && def.Name != "EntranceHall", DMPlaces.NoteAt(room.position) != null, $"what is special about {def.Name}");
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

            // The glass gallery warns of what is special about it, and it is so.
            Assert.IsTrue(DMPlaces.TryFindRoom(map, "GlassGallery", out Pose gallery));
            Assert.IsNotNull(DMPlaces.NoteAt(gallery.position));
            Assert.Greater(DMPlaces.BumpNoiseAt(gallery.position), 1f);
            Assert.AreEqual(1f, DMPlaces.BumpNoiseAt(map.GetModulePose(0).position));

            // The chapel is dark but for its candles, and the monsters' eyes agree.
            Assert.IsTrue(DMPlaces.TryFindRoom(map, "Chapel", out Pose chapel));
            Assert.Greater(DMDarkRoom.Current.Candles, 2);
            DMBrightness.Refresh();
            float dark = DMBrightness.At(chapel.position + Vector3.up, null);
            DMRoundSettings round = DMGameState.Instance.Settings;
            DMDarkRoom.PutIn(map, null);
            yield return null;
            DMBrightness.Refresh();
            float open = DMBrightness.At(chapel.position + Vector3.up, null);
            Debug.Log($"[Test] chapel: {dark:0.00} under its roof, {open:0.00} without");
            Assert.Less(dark, open * 0.6f, "the chapel is lit too well to hide in");
            DMDarkRoom.PutIn(map, round.darkRoom);

            TheWallsSaySomething(map);
            yield return TheClocksCoverNoise(map);
            AntiquesGoHome(map);
            TheAtticHasAStair(map);

            yield return TheCarouselTurnsAndShoves(map);
        }

        /// <summary>A few, on walls, and the same ones again for the same map.</summary>
        static void TheWallsSaySomething(PLGGenerator map)
        {
            DMWallWordsSettings settings = DMGameState.Instance.Settings.wallWords;
            string Said() => string.Join(" | ", DMWallWords.Current.Written.Select(w => $"{w.text} {w.transform.position:0.00}"));
            string said = Said();
            Debug.Log($"[Test] on the walls: {said}");
            Assert.AreEqual(settings.perDream, DMWallWords.Current.Written.Count);
            foreach (TextMesh words in DMWallWords.Current.Written)
            {
                Assert.IsTrue(Physics.Raycast(words.transform.position - words.transform.forward * 0.3f, words.transform.forward, 0.4f), "on a wall, facing the room");
            }
            // Something carried in front of the words on this machine only.
            Transform first = DMWallWords.Current.Written[0].transform;
            var carried = GameObject.CreatePrimitive(PrimitiveType.Cube);
            carried.AddComponent<Rigidbody>().isKinematic = true;
            carried.transform.position = first.position - first.forward * 0.3f;
            Physics.SyncTransforms();
            DMWallWords.PutIn(map, settings);
            Assert.AreEqual(said, Said(), "every machine writes the same");
            Object.Destroy(carried);
        }

        /// <summary>Only while they strike, only there, and never the butler's bell.</summary>
        static IEnumerator TheClocksCoverNoise(PLGGenerator map)
        {
            DMClockRoomSettings usual = DMGameState.Instance.Settings.clockRoom;
            Assert.Greater(DMClockRoom.Current.Clocks, 4);
            Assert.IsTrue(DMPlaces.TryFindRoom(map, usual.room, out Pose study));
            Assert.IsTrue(DMPlaces.TryFindRoom(map, "Chapel", out Pose elsewhere));
            DMClockRoomSettings always = Object.Instantiate(usual);
            always.seconds = always.every;
            float heard = 0f;
            void Hear(Vector3 at, float radius, GameObject source, DMNoiseKind kind) => heard = radius;
            DMNoise.Heard += Hear;
            DMClockRoom.PutIn(map, always);
            yield return null;
            DMNoise.Report(study.position, 10f, null, DMNoiseKind.Bump);
            float covered = heard;
            DMNoise.Report(study.position, 10f, null, DMNoiseKind.Bell);
            float bell = heard;
            DMNoise.Report(elsewhere.position, 10f, null, DMNoiseKind.Bump);
            float outside = heard;
            DMNoise.Heard -= Hear;
            DMClockRoom.PutIn(map, usual);
            Object.Destroy(always);
            Assert.AreEqual(outside * usual.noise, covered, 0.01f);
            Assert.AreEqual(outside, bell, 0.01f);
        }

        /// <summary>What lies up there can be walked to and carried down, by monsters as well.</summary>
        static void TheAtticHasAStair(PLGGenerator map)
        {
            Assert.IsTrue(DMPlaces.TryFindRoom(map, "AtticBedroom", out Pose attic));
            List<PLGSpawnSlot> up = map.GetSpawnSlots("Item").FindAll(spot => spot.Role == PLGRole.End);
            Assert.AreEqual(3, up.Count);
            Assert.IsTrue(NavMesh.SamplePosition(attic.position, out NavMeshHit floor, 1f, NavMesh.AllAreas));
            foreach (PLGSpawnSlot spot in up)
            {
                Assert.Greater(spot.Pose.position.y, attic.position.y + 1f);
                Assert.IsTrue(NavMesh.SamplePosition(spot.Pose.position, out NavMeshHit there, 1f, NavMesh.AllAreas));
                var way = new NavMeshPath();
                NavMesh.CalculatePath(floor.position, there.position, NavMesh.AllAreas, way);
                Assert.AreEqual(NavMeshPathStatus.PathComplete, way.status, $"no way up to {spot.Pose.position}");
            }
        }

        /// <summary>Always, by chance or never: the same spots, only in another order.</summary>
        static void AntiquesGoHome(PLGGenerator map)
        {
            List<PLGSpawnSlot> spots = map.GetSpawnSlots("Item");
            var watch = ScriptableObject.CreateInstance<DMValuableData>();
            watch.homeRoom = "ClockStudy";
            var antiques = new List<DMValuableData>();
            for (int i = 0; i < spots.Count; i++)
            {
                antiques.Add(watch);
            }
            int room = spots.FindAll(spot => DMPlaces.KeyOf(map, spot.Module) == watch.homeRoom).Count;
            Assert.Greater(room, 0);
            var sorted = new List<PLGSpawnSlot>(spots);
            DMHomeRooms.Sort(sorted, antiques, map, 1f, new System.Random(1));
            CollectionAssert.AreEquivalent(spots, sorted);
            for (int i = 0; i < room; i++)
            {
                Assert.AreEqual(watch.homeRoom, DMPlaces.KeyOf(map, sorted[i].Module));
            }
            var left = new List<PLGSpawnSlot>(spots);
            DMHomeRooms.Sort(left, antiques, map, 0f, new System.Random(1));
            CollectionAssert.AreEqual(spots, left);
            Object.Destroy(watch);
        }

        static IEnumerator TheCarouselTurnsAndShoves(PLGGenerator map)
        {
            DMCarousel carousel = DMCarousel.Current;
            DMCarouselSettings settings = DMGameState.Instance.Settings.carousel;
            Assert.AreEqual(settings.horses, carousel.Horses.Count);
            DMMonster beast = DMMonster.All.First(m => m is DMBellHorse);
            // Its post is in the middle, and the horses leave it alone there.
            Assert.That(carousel.Horses.All(h => h.Lift == 0f), "nobody in their way");

            // A doll that stays in the way is moved along and ends up beside the ring, on the floor and in one piece.
            DMDoll doll = DMDoll.Local;
            DMCarouselHorse horse = carousel.Horses[0];
            Vector3 stood = horse.transform.position + horse.transform.forward * 1.6f + Vector3.up * 0.05f;
            doll.OwnerTeleport(stood, 0f);
            yield return new WaitForSeconds(3f);
            Assert.Greater(Vector3.Distance(stood, doll.transform.position), 0.3f, "shoved");
            Assert.Less(Mathf.Abs(doll.transform.position.y - carousel.transform.position.y), 0.2f, "on the floor");

            // A monster in the way: up they go, and down again after it.
            Vector3 post = beast.transform.position;
            beast.ServerPlace(carousel.transform.position + carousel.transform.forward * settings.radius, 0f);
            yield return Until(() => carousel.Horses.Any(h => h.Lift >= settings.liftHeight * 0.9f), 6f, "one rises");
            beast.ServerPlace(post, 0f);
            yield return Until(() => carousel.Horses.All(h => h.Lift == 0f), 6f, "down again");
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
