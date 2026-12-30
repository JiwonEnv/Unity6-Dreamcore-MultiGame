using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using ProcLevelGen;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using static DreamMovers.Tests.DMTestKit;

namespace DreamMovers.Tests
{
    /// <summary>The map: that places on it are where they are in the world, what it tells, and the machine that shows it.</summary>
    public class DMMapTests
    {
        const int Seed = 535117761;
        const string DevicePath = "Assets/_DreamMovers/Gameplay/MapDevice.prefab";

        static NetworkManager Net => NetworkManager.Singleton;
        static DMDoll Doll => DMDoll.Local;
        static PLGGenerator House => DMGameMode.Instance.Generator;
        static DMMapGround Ground => DMMapGround.Current;

        string settingsPath;
        DMMapSettings changed;
        DMMapReveal reveal;

        [SetUp]
        public void SetUp()
        {
            settingsPath = System.IO.Path.Combine(Application.temporaryCachePath, $"settings_map_{System.Guid.NewGuid():N}.json");
            DMSettings.PathOverride = settingsPath;
            DMSettings.Reload();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (changed != null)
            {
                changed.reveal = reveal;
                changed = null;
            }
            DMSettings.PathOverride = null;
            DMSettings.Reload();
            System.IO.File.Delete(settingsPath);
            if (Net == null)
            {
                // No dream was opened, and the scene that is open belongs to the test runner.
                yield break;
            }
            Net.Shutdown();
            Object.Destroy(Net.gameObject);
            yield return null;
            Scene empty = SceneManager.CreateScene($"DMMap Empty {System.Guid.NewGuid():N}");
            SceneManager.SetActiveScene(empty);
            for (int i = SceneManager.sceneCount - 1; i >= 0; --i)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (scene != empty && scene.isLoaded)
                {
                    yield return SceneManager.UnloadSceneAsync(scene);
                }
            }
        }

        static IEnumerator StartDream()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return SceneManager.LoadSceneAsync("Assets/_DreamMovers/Scenes/ProcGen.unity", LoadSceneMode.Single);
            yield return null;
            const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(PLGGenerator).GetField("seed", Hidden).SetValue(House, Seed);
            typeof(PLGGenerator).GetField("newSeedEachRun", Hidden).SetValue(House, false);
            Assert.IsTrue(Net.StartHost(), "host started");
            yield return Until(() => DMGameState.Instance != null && DMGameState.Instance.RoundState == DMRoundState.Playing && Doll != null, 40f, "the dream starts");
            foreach (DMMonster monster in DMMonster.All)
            {
                monster.ThinkPaused = true;
            }
            DMGameMode.Instance.IgnoreAllDown = true;
            Doll.ScriptedInput = new DMDollInput();
        }

        static IEnumerator Press(DMDollInput input)
        {
            Doll.ScriptedInput = input;
            yield return null;
            Doll.ScriptedInput = new DMDollInput();
            yield return new WaitForSeconds(0.4f);
        }

        // ---- The way between the world and the screen ----

        [Test]
        public void PlacesAreWhereTheyAre()
        {
            var settings = ScriptableObject.CreateInstance<DMMapSettings>();
            var area = new Rect(-20f, 10f, 40f, 30f);
            DMMapWindow all = DMMapWindow.Of(area, settings, new Vector3(5f, 0f, 20f), 90f);
            Near(Vector2.zero, all.ToScreen(new Vector3(0f, 3f, 25f)), "the middle");
            Near(new Vector2(0.5f, 0f), all.ToScreen(new Vector3(20f, 0f, 25f)), "east is right");
            Near(new Vector2(0f, 0.25f), all.ToScreen(new Vector3(0f, 0f, 35f)), "north is up");

            settings.turnsWithMe = true;
            settings.viewMeters = 10f;
            DMMapWindow mine = DMMapWindow.Of(area, settings, new Vector3(5f, 0f, 20f), 90f);
            Near(Vector2.zero, mine.ToScreen(new Vector3(5f, 0f, 20f)), "I am in the middle");
            Near(new Vector2(0f, 0.4f), mine.ToScreen(new Vector3(9f, 0f, 20f)), "what I look at is up");
            Near(new Vector2(-0.3f, 0f), mine.ToScreen(new Vector3(5f, 0f, 23f)), "north is on my left");
            Near(new Vector2(9f, 23f), mine.ToWorld(mine.ToScreen(new Vector3(9f, 0f, 23f))), "and back");

            settings.turnsWithMe = false;
            DMMapWindow corner = DMMapWindow.Of(area, settings, new Vector3(-20f, 0f, 10f), 0f);
            Near(new Vector2(-0.5f, -0.5f), corner.ToScreen(new Vector3(-20f, 0f, 10f)), "never past the edge");
            Object.DestroyImmediate(settings);
        }

        static void Near(Vector2 expected, Vector2 actual, string what) => Assert.Less(Vector2.Distance(expected, actual), 0.001f, $"{what}: {expected} but {actual}");

        [Test]
        public void APlaceByHandHasFloorsAndSquares()
        {
            var place = new GameObject("Place");
            place.transform.position = new Vector3(100f, 0f, 0f);
            var map = place.AddComponent<DMMapFromPicture>();
            map.SetUp(new Vector2(60f, 40f), new[] { new DMMapFromPicture.Floor { height = 0f, picture = Texture2D.grayTexture }, new DMMapFromPicture.Floor { height = 4f, picture = Texture2D.whiteTexture } }, 10f);
            Assert.AreSame(map, DMMapGround.Current);
            Assert.AreEqual(0, map.FloorAt(1.5f));
            Assert.AreEqual(1, map.FloorAt(3.9f));
            Assert.AreSame(Texture2D.whiteTexture, map.PictureOf(1));
            Assert.AreEqual(-1, map.CellAt(Vector3.zero));
            var here = new Vector3(75f, 0f, -15f);
            Assert.AreEqual(0, map.CellAt(here));
            Assert.AreEqual(8, map.CellAt(new Vector3(95f, 0f, -5f)));
            Assert.AreEqual(new Rect(90f, -10f, 10f, 10f), map.CellArea(8));
            map.Memory.Visit(here);
            Assert.IsTrue(map.Memory.Knows(here + Vector3.right * 4f));
            Assert.IsFalse(map.Memory.Knows(here + Vector3.up * 4f), "another floor");
            Assert.IsFalse(map.Memory.Knows(here + Vector3.right * 6f), "the next square");
            var cover = (Texture2D)map.Memory.CoverOf(0);
            Assert.AreEqual(0f, cover.GetPixelBilinear(5f / 60f, 5f / 40f).a);
            Assert.AreEqual(1f, cover.GetPixelBilinear(15f / 60f, 5f / 40f).a);
            Object.DestroyImmediate(place);
            Assert.IsNull(DMMapGround.Current);
        }

        // ---- In a dream ----

        [UnityTest, Timeout(180000)]
        public IEnumerator TheHouseDrawsItselfAndTheMachineShowsIt()
        {
            yield return StartDream();
            Assert.IsInstanceOf<DMMapFromLayout>(Ground);
            DMMapSettings settings = DMGameState.Instance.Settings.map;
            DMMapPaper paper = DMMapFromLayout.Paint(House, settings);
            Color32 outside = settings.paper;
            Color32 wall = settings.wall;
            int doors = 0;
            for (int i = 0; i < House.Layout.Modules.Count; i++)
            {
                PLGPlacedModule placed = House.Layout.Modules[i];
                if (placed.Removed)
                {
                    continue;
                }
                PLGModuleDef def = House.Modules[placed.Def];
                Pose room = House.GetModulePose(i);
                Assert.AreEqual(i, Ground.CellAt(room.position));
                Assert.IsTrue(Ground.Area.Contains(new Vector2(room.position.x, room.position.z)));
                Assert.AreNotEqual(outside, paper.At(room.position), $"{def.Name} is on it");
                for (int s = 0; s < def.Sockets.Count; s++)
                {
                    Vector2 plan = PLG.SocketLocalPoint(def, def.Sockets[s]) * 0.995f;
                    Color32 there = paper.At(room.position + room.rotation * PLGSpace.ToUnity(plan));
                    bool open = placed.Links[s] != PLG.IndexNone;
                    doors += open ? 1 : 0;
                    Assert.AreEqual(!open, there.Equals(wall), $"{def.Name}, door {s}: {(open ? "a gap" : "wall")}");
                }
            }
            Assert.Greater(doors, 4);
            Assert.AreEqual(outside, paper.At(new Vector3(Ground.Area.xMin, 0f, Ground.Area.yMin)));
            Assert.IsTrue(Ground.Names.Any(name => name.text == "현관 홀"));

            // Bought like any tool, in the hand like any tool.
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(DevicePath);
            Assert.IsNotNull(prefab.GetComponent<DMTakeHome>().Item, "it can come home");
            var tool = Object.Instantiate(prefab, Doll.EyePosition + Doll.transform.forward, Quaternion.identity).GetComponent<DMHandTool>();
            tool.NetworkObject.Spawn(true);
            Assert.IsTrue(Doll.Grab.ServerGrab(tool, tool.transform.position));
            yield return new WaitForSeconds(0.4f);
            var device = (DMMapDevice)tool.Work;
            Assert.IsNull(device.Shown, "down in the hand it is only carried");
            yield return Press(new DMDollInput { GrabPressed = true });
            Assert.IsNotNull(device.Shown, "held up");
            Assert.IsTrue(DMToolHud.FillsView, "the bar and the crosshair make room");
            int things = DMValuable.All.Count(v => v.ShowsPrice && !v.IsPocketed);
            Assert.Greater(things, 3);
            Assert.AreEqual(things + 2, device.Shown.SignCount, "every antique, the music box and me; no monsters");
            Vector2 me = device.Shown.Window.ToScreen(Doll.transform.position);
            Assert.IsTrue(DMMapWindow.IsOn(me));

            // Another rule, and it only tells what the team has seen.
            changed = settings;
            reveal = settings.reveal;
            settings.reveal = ScriptableObject.CreateInstance<DMMapRevealVisited>();
            yield return new WaitForSeconds(0.3f);
            int seen = DMValuable.All.Count(v => v.ShowsPrice && !v.IsPocketed && Ground.CellAt(v.transform.position) == Ground.CellAt(Doll.transform.position));
            Assert.AreEqual(1, Ground.Memory.Count, "only the hall so far");
            Assert.AreEqual(seen + 2, device.Shown.SignCount);
            settings.reveal = reveal;

            yield return Press(new DMDollInput { GrabReleased = true });
            Assert.IsNull(device.Shown, "let go");
            Assert.IsFalse(DMToolHud.FillsView);
            yield return Press(new DMDollInput { GrabPressed = true });
            Assert.IsNotNull(device.Shown);
            Doll.Grab.ServerDropHeld();
            yield return new WaitForSeconds(0.2f);
            Assert.IsNull(device.Shown, "on the floor it shows nothing");
        }
    }
}
