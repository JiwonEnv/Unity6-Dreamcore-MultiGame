using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using ProcLevelGen;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace DreamMovers.Tests
{
    /// <summary>
    /// The rules around carrying, in the generated dream (UE5 test seed): the entrance hall is safe, a held antique can be
    /// turned, breaking leaves shards, the dream stirs at 50% and 25%, playing alone really pauses, and finishing the task
    /// opens a way out that everyone has to reach.
    /// </summary>
    public class DMRulesTests
    {
        const int Seed = 535117761;
        const string ScenePath = "Assets/_DreamMovers/Scenes/ProcGen.unity";

        string settingsPath;

        static NetworkManager Net => NetworkManager.Singleton;
        static DMGameState State => DMGameState.Instance;
        static Transform Hall => DMGameMode.Instance.Generator.transform;
        static DMDoll Doll => DMDoll.Local;

        [SetUp]
        public void UseTestSettings()
        {
            settingsPath = System.IO.Path.Combine(Application.temporaryCachePath, $"dm_settings_rules_{System.Guid.NewGuid():N}.json");
            DMSettings.PathOverride = settingsPath;
            DMSettings.Reload();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (Net != null)
            {
                Net.Shutdown();
                Object.Destroy(Net.gameObject);
            }
            yield return null;
            Assert.AreEqual(1f, Time.timeScale, "time runs again after the room closes");
            Assert.Less(Vector3.Angle(Physics.gravity, Vector3.down), 0.01f, "gravity is level again after the room closes");
            Scene empty = SceneManager.CreateScene("DMRulesTest Empty");
            SceneManager.SetActiveScene(empty);
            for (int i = SceneManager.sceneCount - 1; i >= 0; --i)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (scene != empty && scene.isLoaded)
                {
                    yield return SceneManager.UnloadSceneAsync(scene);
                }
            }
            DMSettings.PathOverride = null;
            DMSettings.Reload();
            if (System.IO.File.Exists(settingsPath))
            {
                System.IO.File.Delete(settingsPath);
            }
        }

        static IEnumerator StartDream()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            yield return null;
            PLGGenerator generator = DMGameMode.Instance.Generator;
            typeof(PLGGenerator).GetField("seed", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(generator, Seed);
            typeof(PLGGenerator).GetField("newSeedEachRun", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(generator, false);
            Assert.IsTrue(Net.StartHost(), "host started");
            yield return Until(() => State != null && State.RoundState == DMRoundState.Playing && Doll != null, 40f, "the dream starts");
            foreach (DMMonster monster in DMMonster.All)
            {
                monster.ThinkPaused = true;
            }
        }

        static IEnumerator Until(System.Func<bool> done, float seconds, string what)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (!done())
            {
                Assert.Less(Time.realtimeSinceStartup, until, $"timed out: {what}");
                yield return null;
            }
        }

        static void Place(DMValuable item, Vector3 position)
        {
            item.Body.linearVelocity = Vector3.zero;
            item.Body.angularVelocity = Vector3.zero;
            item.Body.position = position;
            item.Body.rotation = Quaternion.identity;
            item.transform.SetPositionAndRotation(position, Quaternion.identity);
            Physics.SyncTransforms();
        }

        static Vector3 InHall(float x, float y, float z) => Hall.TransformPoint(new Vector3(x, y, z));

        static DMValuable Antique(System.Func<DMValuable, bool> which) => DMValuable.All.Where(v => v.CanExtract && !(v is DMCottonBall)).First(which);

        static void CleanEverything()
        {
            DMStainField field = DMStainField.Instance;
            for (int i = 0; i < field.Count; i++)
            {
                field.ServerScrub(i, float.MaxValue, DMCleaningToolKind.Mop);
            }
        }

        /// <summary>Everything on the list, without walking or mopping.</summary>
        static IEnumerator FinishTask()
        {
            CleanEverything();
            yield return null;
            while (!State.AreObjectivesComplete)
            {
                DMValuable item = DMValuable.All.First(v => State.Wants(v) && !v.IsExtracted);
                int before = State.CollectedValue;
                Place(item, DMExtractionZone.Instance.transform.position + Vector3.down * 0.5f);
                yield return Until(() => State.CollectedValue > before || State.RoundState != DMRoundState.Playing, 5f, $"{item.DisplayName} is banked");
            }
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator EntranceHallIsSafe()
        {
            yield return StartDream();
            Vector3 inside = InHall(0f, 0.05f, 0f);
            Doll.OwnerTeleport(inside, 0f);
            yield return new WaitForSeconds(0.2f);
            DMButler butler = DMMonster.All.OfType<DMButler>().First();
            butler.ServerPlace(InHall(0f, 0f, 1f), Hall.eulerAngles.y + 180f);
            Assert.IsTrue(DMSafeZone.Contains(Doll.Center));
            Assert.IsFalse(butler.CanSee(Doll), "not seen in the hall");
            Assert.IsFalse(butler.CanCatch(Doll), "not caught in the hall");
            // Players' side of the map stays walkable; only the monsters' mask leaves the hall out.
            Assert.IsTrue(NavMesh.SamplePosition(inside, out _, 1f, NavMesh.AllAreas), "the hall has a navmesh");
            Assert.IsFalse(NavMesh.SamplePosition(inside, out _, 1f, DMSafeZone.MonsterAreaMask), "but not for monsters");
            foreach (DMMonster monster in DMMonster.All)
            {
                Assert.AreEqual(DMSafeZone.MonsterAreaMask, monster.GetComponent<NavMeshAgent>().areaMask, monster.name);
            }
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator HeldAntiqueTurnsAndKeepsItsSide()
        {
            yield return StartDream();
            Doll.OwnerTeleport(InHall(0f, 0.05f, 0f), Hall.eulerAngles.y);
            DMValuable item = Antique(v => v.MassKg < 1f && !v.IsSturdy);
            Place(item, Doll.EyePosition + Doll.ViewRotation * Vector3.forward * 1.5f);
            Assert.IsTrue(Doll.Grab.ServerGrab(item, item.transform.position), "grabbed");
            Doll.Grab.ServerSetHoldDistance(1.5f);
            yield return new WaitForSeconds(0.5f);
            Quaternion before = item.Body.rotation;
            Doll.Grab.ServerRotate(new Vector2(0f, 0.01f));
            yield return new WaitForSeconds(0.3f);
            Quaternion start = item.Body.rotation;
            Assert.Less(Quaternion.Angle(before, start), 40f, "starting to turn does not make it jump");
            Doll.Grab.ServerRotate(new Vector2(90f, 0f));
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(90f, Quaternion.Angle(start, item.Body.rotation), 8f, "turned a quarter");
            float yaw = Doll.Yaw;
            Quaternion side = Quaternion.Inverse(Quaternion.Euler(0f, yaw, 0f)) * item.Body.rotation;
            Doll.OwnerTeleport(Doll.transform.position, yaw + 60f);
            yield return new WaitForSeconds(1.2f);
            Assert.Less(Quaternion.Angle(side, Quaternion.Inverse(Quaternion.Euler(0f, Doll.Yaw, 0f)) * item.Body.rotation), 10f, "keeps its side to the holder");
            Assert.AreEqual(item, Doll.Grab.HeldValuable, "still held");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator BreakingCostsValueAndLeavesShards()
        {
            yield return StartDream();
            DMValuable item = Antique(v => v.MassKg < 1f && !v.IsSturdy);
            var breakable = item.GetComponent<DMBreakable>();
            int full = item.CurrentValue;
            Place(item, InHall(2f, 0.5f, 2f));
            Assert.IsFalse(breakable.WouldCrack(breakable.CrackSpeed - 0.1f));
            Assert.IsTrue(breakable.WouldCrack(breakable.CrackSpeed));
            breakable.ServerCrack(breakable.CrackSpeed);
            Assert.AreEqual(1, item.Cracks);
            Assert.AreEqual(full - Mathf.RoundToInt(full * breakable.Preset.lossPerCrack), item.CurrentValue, "a crack right at crack speed costs the preset's share");
            int alive = DMRoundEffects.Shards.AliveCount;
            while (item != null && item.IsSpawned)
            {
                breakable.ServerCrack(breakable.CrackSpeed);
            }
            yield return null;
            yield return null;
            Assert.AreEqual(full, State.BrokenValue, "the whole value is counted as broken");
            Assert.Greater(DMRoundEffects.Shards.AliveCount, alive, "shards");
            yield return new WaitForSeconds(DMShardPreset.Default.lifetime + 0.5f);
            Assert.AreEqual(0, DMRoundEffects.Shards.AliveCount, "shards go away by themselves");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator DreamStirsOnceAtEachThreshold()
        {
            yield return StartDream();
            DMDreamStir stir = DMDreamStir.Instance;
            TurnStirringOn();
            DMValuable globe = Antique(v => v.DisplayName == "별자리 지구본");
            // It rolls a random way: not into the delivery spot next to it, where it would be banked and gone.
            DMExtractionZone.Instance.enabled = false;
            Place(globe, InHall(0f, globe.Size.y * 0.5f + 0.01f, 1f));
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(0, stir.StirCount);
            Vector3 rest = globe.transform.position;
            float fastest = 0f;
            float leaned = 0f;
            State.DebugLimitTime(State.Settings.roundSeconds * 0.49f);
            yield return Until(() => stir.IsStirring, 2f, "stirs at 50%");
            bool tilted = false;
            while (stir.IsStirring)
            {
                yield return new WaitForFixedUpdate();
                float angle = Vector3.Angle(Physics.gravity, Vector3.down);
                Assert.LessOrEqual(angle, stir.Settings.tiltDegrees + 0.1f);
                tilted |= angle > stir.Settings.tiltDegrees * 0.5f;
                fastest = Mathf.Max(fastest, globe.Body.linearVelocity.magnitude);
                leaned = Mathf.Max(leaned, CameraLean());
            }
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(tilted, "gravity tilted");
            Assert.Greater(leaned, 1f, "and the picture with it");
            Assert.LessOrEqual(leaned, stir.Settings.tiltDegrees * stir.Settings.cameraTiltShare + 0.1f, "without shaking");
            Assert.AreEqual(0f, DMViewCamera.Instance.Shake.Trauma, "no shake at all");
            Assert.Less(Vector3.Angle(Physics.gravity, Vector3.down), 0.01f, "and is level again");
            float rolled = Vector3.Distance(rest, globe.transform.position);
            Debug.Log($"[DMTest] stir rolled the globe {rolled:0.00} m, fastest {fastest:0.00} m/s, cracks {globe.Cracks}");
            Assert.Greater(rolled, 0.2f, "round things roll");
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(1, stir.StirCount, "once");

            // With the lean turned off the picture stays level while things still roll.
            DMSettings.Current.reduceShake = true;
            State.DebugLimitTime(State.Settings.roundSeconds * 0.24f);
            yield return Until(() => stir.IsStirring, 2f, "stirs at 25%");
            tilted = false;
            leaned = 0f;
            while (stir.IsStirring)
            {
                yield return new WaitForFixedUpdate();
                tilted |= Vector3.Angle(Physics.gravity, Vector3.down) > stir.Settings.tiltDegrees * 0.5f;
                leaned = Mathf.Max(leaned, CameraLean());
            }
            Assert.AreEqual(2, stir.StirCount, "once more at 25%");
            Assert.IsTrue(tilted, "gravity still tilts");
            Assert.Less(leaned, 0.05f, "the picture stands still");
        }

        /// <summary>The game ships with it off (<see cref="TheDreamNeverStirsAsShipped"/>); a copy, so the asset stays as it is.</summary>
        static void TurnStirringOn()
        {
            DMStirSettings on = Object.Instantiate(DMDreamStir.Instance.Settings);
            on.stirs = true;
            typeof(DMDreamStir).GetField("settings", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(DMDreamStir.Instance, on);
        }

        /// <summary>As the game is set: even with a time limit nothing tilts, rolls or fades, and the settings do not offer to turn it off.</summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator TheDreamNeverStirsAsShipped()
        {
            yield return StartDream();
            State.DebugLimitTime(State.Settings.roundSeconds * 0.2f);
            yield return new WaitForSeconds(0.5f);
            DMDreamStir.Instance.ServerStir();
            for (int i = 0; i < 30; i++)
            {
                yield return new WaitForFixedUpdate();
                Assert.Less(Vector3.Angle(Physics.gravity, Vector3.down), 0.001f);
            }
            Assert.IsFalse(DMDreamStir.Instance.IsStirring);
            Assert.AreEqual(0, DMDreamStir.Instance.StirCount);
            Assert.Less(CameraLean(), 0.05f);
            DMHud.Instance.SnapCollapse();
            Assert.AreEqual(0f, DMHud.Instance.Collapse, 0.001f, "every color stays");
            DMOutGameUI.Instance.Show(DMOutGameScreen.Settings);
            yield return null;
            VisualElement stir = DMOutGameUI.Instance.GetComponent<UIDocument>().rootVisualElement.Q("stir-settings");
            Assert.AreEqual(DisplayStyle.None, stir.style.display.value);
        }

        /// <summary>How far the picture is turned away from where the player looks, in degrees.</summary>
        static float CameraLean() => Quaternion.Angle(DMViewCamera.Instance.transform.rotation, Doll.ViewRotation);

        [UnityTest, Timeout(120000)]
        public IEnumerator PausingAloneStopsTheClock()
        {
            yield return StartDream();
            State.DebugLimitTime(300f);
            // The pause rule asks whether this is a solo room; the direct start of this scene is not marked as one.
            PropertyInfo solo = typeof(DMSession).GetProperty(nameof(DMSession.IsSolo));
            bool was = DMSession.IsSolo;
            solo.SetValue(null, true);
            try
            {
                DMOutGameUI.Instance.OpenPause();
                yield return null;
                yield return null;
                Assert.AreEqual(0f, Time.timeScale, "stopped");
                float remaining = State.RemainingSeconds;
                yield return new WaitForSecondsRealtime(1.5f);
                Assert.AreEqual(remaining, State.RemainingSeconds, 0.001f, "the clock stands");
                DMOutGameUI.Instance.Show(DMOutGameScreen.None);
                yield return null;
                yield return null;
                Assert.AreEqual(1f, Time.timeScale, "runs again");
                Assert.AreEqual(remaining, State.RemainingSeconds, 0.2f, "from where it stood");
                yield return new WaitForSeconds(1f);
                Assert.AreEqual(remaining - 1f, State.RemainingSeconds, 0.35f, "and counts down again");

                solo.SetValue(null, false);
                DMOutGameUI.Instance.OpenPause();
                yield return null;
                yield return null;
                Assert.AreEqual(1f, Time.timeScale, "with friends nothing stops");
            }
            finally
            {
                solo.SetValue(null, was);
            }
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator FinishedTaskOpensTheWayOut()
        {
            yield return StartDream();
            Doll.OwnerTeleport(InHall(0f, 0.05f, 3f), 0f);
            Assert.IsFalse(State.EscapeOpen);
            yield return FinishTask();
            yield return Until(() => State.EscapeOpen, 2f, "the way out opens");
            yield return new WaitForSeconds(2f);
            Assert.AreEqual(DMRoundState.Playing, State.RoundState, "the round waits for the doll");
            Assert.AreEqual(0, State.EscapeInside);
            Assert.AreEqual(1, State.EscapeNeeded);
            Assert.AreEqual(1f, DMEscapePoint.Instance.LidOpen, 0.01f, "the lid is open");
            VisualElement hud = Object.FindAnyObjectByType<DMHudView>().Root;
            Assert.AreEqual(DisplayStyle.Flex, hud.Q("escape").resolvedStyle.display);
            StringAssert.EndsWith("0/1", hud.Q<Label>("escape-text").text);
            Doll.OwnerTeleport(DMEscapePoint.Instance.transform.position + Vector3.down * 0.95f, 0f);
            yield return Until(() => State.RoundState != DMRoundState.Playing, 3f, "the round ends");
            Assert.AreEqual(DMRoundState.Success, State.RoundState);
        }

        /// <summary>As the game is set: no clock on the screen, no stirring, and nothing but the players ends the dream.</summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator TheDreamHasNoTimeLimit()
        {
            yield return StartDream();
            VisualElement hud = Object.FindAnyObjectByType<DMHudView>().Root;
            yield return new WaitForSeconds(2f);
            Assert.IsFalse(State.LimitsTime);
            Assert.IsFalse(State.HasTimeLimit);
            Assert.AreEqual(1f, State.Stability);
            Assert.AreEqual(DMRoundState.Playing, State.RoundState);
            Assert.AreEqual(0, DMDreamStir.Instance.StirCount);
            Assert.AreEqual(DisplayStyle.None, hud.Q("stability-text").resolvedStyle.display, "no clock");
            Assert.AreEqual(DisplayStyle.None, hud.Q("stability-fill").parent.resolvedStyle.display, "and no bar");

            // Turned on again, everything about it is there.
            State.DebugLimitTime(50f);
            yield return null;
            yield return null;
            Assert.AreEqual(DisplayStyle.Flex, hud.Q("stability-text").resolvedStyle.display);
            StringAssert.Contains("깨기까지 0:5", hud.Q<Label>("stability-text").text);
            Assert.IsTrue(hud.Q("round").ClassListContains("round--hurry"), "red in the last minute");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator LeavingTooLateStillFails()
        {
            yield return StartDream();
            Doll.OwnerTeleport(InHall(0f, 0.05f, 3f), 0f);
            yield return FinishTask();
            yield return Until(() => State.EscapeOpen, 2f, "the way out opens");
            State.DebugLimitTime(0.5f);
            yield return Until(() => State.RoundState != DMRoundState.Playing, 5f, "the round ends");
            Assert.AreEqual(DMRoundState.Failed, State.RoundState, "nobody was out in time");
        }

        /// <summary>A new player reads on the screen what to do and what just happened: grab, let go, delivered, cracked, broken, caught.</summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator TheHudTellsWhatHappened()
        {
            yield return StartDream();
            VisualElement hud = Object.FindAnyObjectByType<DMHudView>().Root;
            var keys = hud.Q<Label>("card-keys");
            DMExtractionZone zone = DMExtractionZone.Instance;
            Vector3 stand = zone.transform.position + zone.transform.forward * 3f;
            stand.y = InHall(0f, 0.05f, 0f).y;
            Vector3 to = zone.transform.position - stand;
            Doll.OwnerTeleport(stand, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
            DMValuable item = Antique(v => v.MassKg < 1f && !v.IsSturdy);
            Place(item, Doll.EyePosition + Doll.ViewRotation * Vector3.forward * 1f);
            yield return null;
            yield return null;
            Assert.IsTrue(Doll.Grab.ServerGrab(item, item.transform.position), "grabbed");
            Doll.Grab.ServerSetHoldDistance(0.9f);
            yield return Until(() => keys.text.Contains("휠") && !keys.ClassListContains("card-keys--now"), 3f, "in hand: how to move it");
            Assert.IsTrue(hud.Q("card").parent.ClassListContains("card-anchor--held"), "the card is out of the way of what is carried");
            Doll.Grab.ServerSetHoldDistance(2.4f);
            yield return Until(() => keys.text == "손을 놓으면 납품된다", 5f, "over the music box: let go");
            Assert.AreEqual(0, State.CollectedValue, "not before it is let go");
            int value = item.CurrentValue;
            Doll.Grab.ServerDropHeld();
            yield return Until(() => State.CollectedValue == value, 5f, "delivered");
            yield return Until(() => News(hud).Contains($"납품 +{value:N0}"), 1f, "the delivery is told");

            DMValuable fragile = Antique(v => v.MassKg < 1f && !v.IsExtracted && !v.IsSturdy);
            Place(fragile, stand + Vector3.up * 0.5f - to.normalized);
            yield return null;
            yield return null;
            int whole = fragile.CurrentValue;
            var breakable = fragile.GetComponent<DMBreakable>();
            breakable.ServerCrack(breakable.CrackSpeed);
            yield return null;
            yield return null;
            Assert.AreEqual($"금이 갔다  −{whole - fragile.CurrentValue:N0}", hud.Q("notes").Q<Label>(className: "note").text);
            while (fragile != null && fragile.IsSpawned)
            {
                breakable.ServerCrack(breakable.CrackSpeed);
            }
            yield return null;
            yield return null;
            Assert.AreEqual($"골동품이 깨졌다  −{whole:N0}", News(hud).Last());
            Assert.LessOrEqual(News(hud).Count, 3);
            yield return new WaitForSeconds(5.2f);
            Assert.AreEqual(0, News(hud).Count, "old news goes away");
        }

        static List<string> News(VisualElement hud) => hud.Q("news").Query<Label>().ToList().Select(line => line.text).ToList();

        /// <summary>The delivery that finishes the task also uses up the last of the stability: with everyone at the way out, that is a win.</summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator LastDeliveryAsTimeRunsOutWins()
        {
            yield return StartDream();
            Doll.OwnerTeleport(DMEscapePoint.Instance.transform.position + Vector3.down * 0.95f, 0f);
            yield return new WaitForSeconds(0.3f);
            CleanEverything();
            // No time left in the very frame the last thing on the list lands.
            void OnBanked(DMValuable item)
            {
                if (DMValuable.All.Count(v => v.IsSturdy && !v.IsExtracted) == 0)
                {
                    State.DebugLimitTime(0f);
                }
            }
            State.Banked += OnBanked;
            yield return FinishTask();
            State.Banked -= OnBanked;
            yield return Until(() => State.RoundState != DMRoundState.Playing, 3f, "the round ends");
            Assert.AreEqual(DMRoundState.Success, State.RoundState);
        }

        /// <summary>What the dream asks for cannot be lost: it does not crack, and falling out of the map brings it back. Everything else breaks as ever.</summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator WhatIsAskedForCannotBeLost()
        {
            yield return StartDream();
            Assert.AreEqual(3, State.Objectives.Count, "two antiques to carry and the stains");
            VisualElement hud = Object.FindAnyObjectByType<DMHudView>().Root;
            DMValuable wanted = DMValuable.All.First(State.Wants);
            Assert.IsTrue(wanted.IsSturdy);
            int whole = wanted.CurrentValue;
            var breakable = wanted.GetComponent<DMBreakable>();
            Assert.IsFalse(breakable.WouldCrack(100f));
            breakable.ServerCrack(100f);
            Assert.AreEqual(0, wanted.Cracks);
            Assert.AreEqual(whole, wanted.CurrentValue);
            Assert.IsTrue(DMValuable.All.Any(v => v.ShowsPrice && !v.IsSturdy && v.GetComponent<DMBreakable>().WouldCrack(100f)), "the others still crack");

            Vector3 home = wanted.transform.position;
            Place(wanted, home + Vector3.down * 40f);
            yield return Until(() => Vector3.Distance(wanted.transform.position, home) < 1f, 5f, "it is put back");

            Place(wanted, Doll.EyePosition + Doll.ViewRotation * Vector3.forward * 1.5f);
            yield return Until(() => hud.Q("tags").Query<Label>("tag-text").ToList().Any(tag => tag.text.StartsWith($"★ {wanted.DisplayName}")), 3f, "its tag says so");

            // An antique nobody asked for is money, not progress.
            DMValuable other = Antique(v => !v.IsSturdy && v.MassKg < 10f);
            int linesDone = Done();
            Place(other, DMExtractionZone.Instance.transform.position + Vector3.down * 0.5f);
            yield return Until(() => State.CollectedValue > 0, 5f, "sold later");
            yield return null;
            Assert.AreEqual(linesDone, Done());
            Assert.IsFalse(State.EscapeOpen);
            string name = wanted.DisplayName;
            Place(wanted, DMExtractionZone.Instance.transform.position + Vector3.down * 0.5f);
            yield return Until(() => Done() == linesDone + 1, 5f, "one line done");
            yield return Until(() => News(hud).Any(line => line == $"할 일을 마쳤다  ·  {name} 1 / 1"), 2f, "and told");
            Assert.IsFalse(State.EscapeOpen, "the rest of the list is still open");
        }

        static int Done()
        {
            int done = 0;
            foreach (DMObjectiveProgress task in State.Objectives)
            {
                done += task.IsComplete ? 1 : 0;
            }
            return done;
        }
    }
}
