using System.Collections;
using System.IO;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DreamMovers.Tests
{
    /// <summary>
    /// Out-game checks: settings save and load, the host's join rules, and the whole menu flow (menu scene → create a
    /// room → game scene hosting → pause → leave → back in the menu), plus a failed join coming back with a reason.
    /// Settings go to a temporary file, never the player's own.
    /// </summary>
    public class DMOutGameTests
    {
        const string MenuScenePath = "Assets/_DreamMovers/Scenes/MainMenu.unity";
        // URP 17.3 logs this from its own probe volume shader in some editor sessions; not ours (see PLGSelfTest).
        const string KnownUrpError = "Host type is not matching any asset type";
        // Unity Transport logs this when a join gets no answer, which is what the failed-join step does on purpose.
        const string ExpectedJoinFailure = "Failed to connect to server";

        string settingsPath;

        [SetUp]
        public void SetUp()
        {
            settingsPath = Path.Combine(Application.temporaryCachePath, $"dm_settings_test_{System.Guid.NewGuid():N}.json");
            DMSettings.PathOverride = settingsPath;
            DMSettings.Reload();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (NetworkManager.Singleton != null)
            {
                NetworkManager.Singleton.Shutdown();
                Object.Destroy(NetworkManager.Singleton.gameObject);
            }
            yield return null;
            Scene empty = SceneManager.CreateScene($"DMOutGame Empty {System.Guid.NewGuid():N}");
            SceneManager.SetActiveScene(empty);
            for (int i = SceneManager.sceneCount - 1; i >= 0; --i)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (scene != empty && scene.isLoaded)
                {
                    yield return SceneManager.UnloadSceneAsync(scene);
                }
            }
            if (File.Exists(settingsPath))
            {
                File.Delete(settingsPath);
            }
            DMSettings.PathOverride = null;
            DMSettings.Reload();
            DMSession.MenuMessage = null;
        }

        [Test]
        public void SettingsSaveAndLoad()
        {
            DMSettings settings = DMSettings.Current;
            settings.masterVolume = 0.25f;
            settings.mouseSensitivity = 2.5f;
            settings.invertY = true;
            settings.collapseIntensity = 0.4f;
            settings.language = "en";
            settings.nickname = "  솜뭉치가된곰인형입니다아아  ";
            settings.Save();

            DMSettings.Reload();
            DMSettings loaded = DMSettings.Current;
            Assert.AreEqual(0.25f, loaded.masterVolume, 1e-4f);
            Assert.AreEqual(2.5f, loaded.mouseSensitivity, 1e-4f);
            Assert.IsTrue(loaded.invertY);
            Assert.AreEqual(0.4f, loaded.collapseIntensity, 1e-4f);
            Assert.AreEqual("en", loaded.language);
            Assert.AreEqual(DMSettings.MaxNicknameLength, loaded.nickname.Length, "nickname trimmed and cut to 12");

            File.WriteAllText(settingsPath, "{ not json");
            DMSettings.Reload();
            Assert.AreEqual(1f, DMSettings.Current.masterVolume, "a broken file falls back to defaults");

            DMSettings.Current.masterVolume = 9f;
            DMSettings.Current.language = "xx";
            DMSettings.Current.Sanitize();
            Assert.AreEqual(1f, DMSettings.Current.masterVolume);
            Assert.AreEqual("ko", DMSettings.Current.language);

            DMSettings.Current.nickname = "곰";
            DMSettings.Current.mouseSensitivity = 2f;
            DMSettings.Current.ResetOptions();
            Assert.AreEqual(1f, DMSettings.Current.mouseSensitivity, "reset restores options");
            Assert.AreEqual("곰", DMSettings.Current.nickname, "reset keeps the profile");
        }

        [Test]
        public void KeyChangesAreSavedAndRestored()
        {
            DMControls.Map.RemoveAllBindingOverrides();
            DMControls.Jump.ApplyBindingOverride(0, "<Keyboard>/f");
            string saved = DMControls.SaveOverrides();
            DMControls.Map.RemoveAllBindingOverrides();
            Assert.AreEqual("Space", DMControls.Jump.GetBindingDisplayString(0));
            DMControls.LoadOverrides(saved);
            Assert.AreEqual("F", DMControls.Jump.GetBindingDisplayString(0));
            DMControls.Rebindable people = DMControls.Rebindables().Find(k => k.Action == DMControls.People);
            Assert.AreEqual("없음", DMControls.KeyName(people), "the list of people has no key of its own at first");
            DMControls.People.ApplyBindingOverride(people.BindingIndex, "<Keyboard>/p");
            Assert.AreEqual("P", DMControls.KeyName(people), "but can get one");
            DMControls.People.ApplyBindingOverride(people.BindingIndex, "<Keyboard>/v");
            Assert.IsNotNull(DMSettingsScreen.ResolveDuplicate(people, string.Empty), "a key in use is refused");
            Assert.AreEqual("없음", DMControls.KeyName(people));
            Assert.AreEqual("V", DMControls.Talk.GetBindingDisplayString(0), "and talking keeps its key");
            DMControls.LoadOverrides(string.Empty);
            Assert.AreEqual("Space", DMControls.Jump.GetBindingDisplayString(0));
            Assert.AreEqual(12, DMControls.Rebindables().Count, "WASD (4) + jump, sprint, grab, rotate, talk, people, crouch, interact");
        }

        [Test]
        public void ChangingToAKeyInUseSwapsThem()
        {
            DMControls.Map.RemoveAllBindingOverrides();
            DMControls.Rebindable jump = DMControls.Rebindables().Find(k => k.Action == DMControls.Jump);
            DMControls.Rebindable forward = DMControls.Rebindables().Find(k => k.Action == DMControls.Move && k.Label.EndsWith("앞"));
            // Jump is changed to W, which Move forward uses.
            DMControls.Jump.ApplyBindingOverride(jump.BindingIndex, "<Keyboard>/w");
            string note = DMSettingsScreen.ResolveDuplicate(jump, "<Keyboard>/space");
            StringAssert.Contains(forward.Label, note);
            Assert.AreEqual("<Keyboard>/space", DMControls.Move.bindings[forward.BindingIndex].effectivePath, "forward takes jump's old key");
            Assert.AreEqual("<Keyboard>/w", DMControls.Jump.bindings[jump.BindingIndex].effectivePath);
            Assert.IsNull(DMSettingsScreen.ResolveDuplicate(jump, "<Keyboard>/w"), "no clash, nothing swapped");
            DMControls.Map.RemoveAllBindingOverrides();
        }

        [Test]
        public void TheLeftButtonNeverLeavesGrab()
        {
            DMControls.Map.RemoveAllBindingOverrides();
            DMControls.Rebindable grab = DMControls.Rebindables().Find(k => k.Action == DMControls.Grab);
            // Grab is changed to E, which Interact uses: a swap would give Interact the left button, so it is undone.
            DMControls.Grab.ApplyBindingOverride(grab.BindingIndex, "<Keyboard>/e");
            string note = DMSettingsScreen.ResolveDuplicate(grab, "<Mouse>/leftButton");
            StringAssert.Contains("잡기 전용", note);
            Assert.AreEqual("<Mouse>/leftButton", DMControls.Grab.bindings[grab.BindingIndex].effectivePath, "grab keeps the left button");
            Assert.AreEqual("<Keyboard>/e", DMControls.Interact.bindings[0].effectivePath, "interact keeps E");
            // To a free key it moves fine.
            DMControls.Grab.ApplyBindingOverride(grab.BindingIndex, "<Keyboard>/f");
            Assert.IsNull(DMSettingsScreen.ResolveDuplicate(grab, "<Mouse>/leftButton"));
            DMControls.Map.RemoveAllBindingOverrides();
        }

        [Test]
        public void LoadingScreenNeverHidesAFailedRound()
        {
            Assert.IsTrue(DMOutGameUI.WaitingForMap(null, false, false), "no game state yet");
            Assert.IsTrue(DMOutGameUI.WaitingForMap(DMRoundState.Preparing, true, false));
            Assert.IsTrue(DMOutGameUI.WaitingForMap(DMRoundState.Playing, false, false), "joined mid-round, map still building");
            Assert.IsFalse(DMOutGameUI.WaitingForMap(DMRoundState.Playing, true, false));
            Assert.IsFalse(DMOutGameUI.WaitingForMap(DMRoundState.Aborted, false, false), "generation failed: the HUD says so");
            Assert.IsFalse(DMOutGameUI.WaitingForMap(DMRoundState.Playing, false, true), "this PC's build failed: sent back instead");
        }

        [Test]
        public void DroppedPlayersReadKoreanReasons()
        {
            Assert.AreEqual("방이 가득 찼습니다 (최대 4명)", DMSession.ReasonForPlayer("방이 가득 찼습니다 (최대 4명)", false, "1.2.3.4"), "host's refusal shown as is");
            Assert.AreEqual("방장이 방을 닫았습니다", DMSession.ReasonForPlayer("Disconnected due to host shutting down.", true, "1.2.3.4"));
            StringAssert.Contains("접속하지 못했습니다", DMSession.ReasonForPlayer("[Disconnect Event][Client-0][MaxConnectionAttempts] Connection closed", false, "1.2.3.4"));
            Assert.AreEqual("방장과 연결이 끊겼습니다", DMSession.ReasonForPlayer(null, true, "1.2.3.4"));
        }

        [Test]
        public void HostLetsInOnlyWhoFits()
        {
            DMSession.JoinRequest request = DMSession.ReadPayload(DMSession.Payload("0.1", "토끼"));
            Assert.AreEqual("0.1", request.Version);
            Assert.AreEqual("토끼", request.Nickname);

            Assert.IsTrue(DMSession.Evaluate(request, "0.1", 1, 4, false, true, out string reason));
            Assert.IsEmpty(reason);
            Assert.IsFalse(DMSession.Evaluate(request, "0.2", 1, 4, false, true, out reason));
            StringAssert.Contains("버전", reason);
            Assert.IsFalse(DMSession.Evaluate(request, "0.1", 4, 4, false, true, out reason));
            StringAssert.Contains("가득", reason);
            Assert.IsFalse(DMSession.Evaluate(request, "0.1", 1, 1, false, true, out reason), "a solo room takes nobody");
            Assert.IsTrue(DMSession.Evaluate(request, "0.1", 2, 4, true, true, out reason), "joining mid-round allowed when the room allows it");
            Assert.IsFalse(DMSession.Evaluate(request, "0.1", 2, 4, true, false, out reason));
            StringAssert.Contains("진행 중", reason);
            Assert.IsFalse(DMSession.Evaluate(DMSession.ReadPayload(null), "0.1", 1, 4, false, true, out reason), "no payload");
        }

        [Test]
        public void CharacterStepsSkipTakenOnes()
        {
            Assert.AreEqual(1, DMCharacters.NextFree(0, 1, c => false), "next one");
            Assert.AreEqual(3, DMCharacters.NextFree(0, -1, c => false), "wraps to the last going left");
            Assert.AreEqual(2, DMCharacters.NextFree(0, 1, c => c == 1), "skips a character someone else has");
            Assert.AreEqual(0, DMCharacters.NextFree(3, 1, c => c == 1 || c == 2), "wraps to the first going right");
            Assert.AreEqual(2, DMCharacters.NextFree(2, 1, c => c != 2), "stays when every other one is taken");
            Assert.AreEqual(2, DMCharacters.FirstFree(c => c < 2), "a new player gets the first free one");
            Assert.AreEqual(DMCharacters.Count, DMCharacters.All.Length);
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator AFailedMapShowsTheReasonNotEndlessLoading()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return SceneManager.LoadSceneAsync("Assets/_DreamMovers/Scenes/ProcGen.unity", LoadSceneMode.Single);
            yield return null;
            // The generator's own test kit that cannot fit the start and hub rooms: generation fails on purpose.
            DMGameMode.Instance.Generator.ApplyTestKit("impossible");
            Assert.IsTrue(NetworkManager.Singleton.StartHost(), "host started");
            yield return WaitFor(() => DMGameState.Instance != null && DMGameState.Instance.RoundState == DMRoundState.Aborted, 30f);
            Assert.AreEqual(DMRoundState.Aborted, DMGameState.Instance.RoundState, "round aborted");
            yield return null;
            yield return null;
            Assert.IsFalse(DMOutGameUI.Instance.LoadingVisible, "no endless loading screen over the abort message");
            Assert.IsFalse(DMOutGameUI.CoversScreen, "the HUD can draw why");
        }

        static IEnumerator WaitFor(System.Func<bool> condition, float timeout)
        {
            float until = Time.realtimeSinceStartup + timeout;
            while (!condition() && Time.realtimeSinceStartup < until)
            {
                yield return null;
            }
        }

        [UnityTest]
        [Timeout(180000)]
        public IEnumerator MenuToRoomAndBack()
        {
            LogAssert.ignoreFailingMessages = true;
            var errors = new System.Collections.Generic.List<string>();
            void OnLog(string message, string stack, LogType type)
            {
                if ((type == LogType.Error || type == LogType.Exception) && !message.Contains(KnownUrpError) && !message.Contains(ExpectedJoinFailure))
                {
                    errors.Add(message);
                }
            }
            Application.logMessageReceived += OnLog;
            try
            {
                yield return SceneManager.LoadSceneAsync(MenuScenePath, LoadSceneMode.Single);
                yield return null;
                DMOutGameUI ui = DMOutGameUI.Instance;
                Assert.IsNotNull(ui, "menu scene has the out-game UI");
                Assert.IsTrue(ui.Current == DMOutGameScreen.Title || ui.Current == DMOutGameScreen.Menu, $"starts on title or menu, was {ui.Current}");
                Assert.IsTrue(DMOutGameUI.BlocksGameInput);

                ui.Show(DMOutGameScreen.Menu);
                Assert.IsFalse(string.IsNullOrEmpty(DMSettings.Current.nickname), "a nickname is picked on first visit");
                ui.Show(DMOutGameScreen.Settings);
                ui.SettingsView.Open();
                ui.SettingsView.ShowTab("controls");
                ui.CloseSettings();
                Assert.AreEqual(DMOutGameScreen.Menu, ui.Current);
                Assert.IsTrue(File.Exists(settingsPath), "closing settings saves");

                // Play alone: the game scene loads and this machine hosts a room nobody else can join.
                // (Rooms with friends go through Steam, which batch runs do not start.)
                ui.PlaySolo();
                yield return WaitFor(() => NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer, 30f);
                Assert.IsTrue(NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer, "hosting after play alone");
                Assert.IsTrue(DMSession.IsSolo, "solo room");
                Assert.AreEqual(1, DMSession.MaxPlayers, "room for one");
                Assert.AreEqual(DMConnection.Address, DMSession.Connection, "no Steam needed alone");
                Assert.AreEqual("127.0.0.1", NetworkManager.Singleton.GetComponent<Unity.Netcode.Transports.UTP.UnityTransport>().ConnectionData.ServerListenAddress, "listens on this PC only");

                // Every room opens in the waiting room: a doll to walk around, no map, no timer. First the character select.
                Assert.AreEqual(DMSession.RoomScene, SceneManager.GetActiveScene().name, "room opens in the waiting room");
                yield return WaitFor(() => DMOutGameUI.Instance != null && DMOutGameUI.Instance.Current == DMOutGameScreen.CharacterSelect && DMDoll.Local != null, 30f);
                Assert.AreEqual(DMOutGameScreen.CharacterSelect, DMOutGameUI.Instance.Current, "character select opens on entering the room");
                Assert.IsTrue(DMOutGameUI.BlocksGameInput, "the doll waits while choosing");
                Assert.IsNotNull(DMCharacterStage.Instance, "the waiting room has the stage of clowns");
                Assert.Less(DMCharacterStage.Instance.transform.position.y, -10f, "the stage is out of the waiting room's sight, far below it");
                yield return null;
                Assert.IsTrue(DMCharacterStage.Instance.Showing, "the stage camera shows the clowns");
                Assert.IsFalse(DMWaitingRoom.Instance.CanStart, "no dream while someone is choosing");
                Assert.IsFalse(DMRoomFlow.StartDream(), "not even asked directly");
                int first = DMCharacterSelect.Current;
                Assert.IsTrue(DMCharacters.IsValid(first), "a character from the start");
                DMCharacterSelect.Step(1);
                yield return WaitFor(() => DMCharacterSelect.Current != first, 5f);
                Assert.AreEqual((first + 1) % DMCharacters.Count, DMCharacterSelect.Current, "the arrow steps to the next character");
                int picked = DMCharacterSelect.Current;
                DMCharacterSelect.Confirm();
                yield return WaitFor(() => DMOutGameUI.Instance.Current == DMOutGameScreen.None, 5f);
                Assert.AreEqual(DMOutGameScreen.None, DMOutGameUI.Instance.Current, "ready closes the select screen");
                yield return null; // the stage follows the screen at the end of a frame
                Assert.IsFalse(DMCharacterStage.Instance.Showing, "back to the doll's own view");
                Assert.AreEqual(picked, DMSettings.Current.character, "the pick is remembered for the next room");

                // The character stays for the rest of the room: even asking the server directly changes nothing.
                DMGameState.Instance.PickCharacterRpc((byte)((picked + 1) % DMCharacters.Count));
                yield return null;
                yield return null;
                Assert.AreEqual(picked, DMCharacterSelect.Current, "no character change in the waiting room");

                // The wardrobe changes the clothes only: walk up to it, press the interact key.
                DMOutfitWardrobe wardrobe = Object.FindAnyObjectByType<DMOutfitWardrobe>();
                Assert.IsNotNull(wardrobe, "the waiting room has a wardrobe");
                Vector3 stand = wardrobe.transform.position + wardrobe.transform.forward * 1.2f;
                DMDoll.Local.OwnerTeleport(new Vector3(stand.x, DMDoll.Local.transform.position.y, stand.z), wardrobe.transform.eulerAngles.y + 180f);
                yield return new WaitForSeconds(0.3f);
                Assert.IsNotNull(DMOutfitWardrobe.InReach(DMDoll.Local), "standing at the wardrobe, facing it");
                Assert.IsTrue(DMCharacterSelect.CanChangeOutfit, "clothes can change in the waiting room");
                // Press the interact key as the player would (the doll reads it; the host's dream start must not fire).
                DMDoll.Local.ScriptedInput = new DMDollInput { Interact = true };
                yield return null;
                DMDoll.Local.ScriptedInput = null;
                yield return null;
                Assert.AreEqual(DMOutGameScreen.Outfit, DMOutGameUI.Instance.Current, "the interact key at the wardrobe opens the outfit screen");
                Assert.IsFalse(DMRoomFlow.IsChangingScene, "and does not start the dream");
                Assert.IsNotNull(DMDressingRoom.Instance, "the waiting room has a dressing room");
                Assert.Less(DMDressingRoom.Instance.transform.position.y, -10f, "the dressing room is out of the waiting room's sight");
                Assert.IsTrue(DMDressingRoom.Instance.Showing, "the outfit screen shows the dressing room");
                Assert.IsNotNull(DMOutfitWardrobe.InReach(DMDoll.Local), "the doll itself stays at the wardrobe, facing it");
                Assert.IsTrue(DMOutGameUI.BlocksGameInput, "the doll waits while dressing");
                DMCharacterSelect.StepOutfit(1);
                DMCharacterSelect.StepHat(1);
                DMCharacterSelect.StepHat(1);
                yield return WaitFor(() => DMCharacterSelect.TryGetLocal(out DMPlayerEntry dressed) && dressed.Outfit == 1 && dressed.Hat == 2, 5f);
                Assert.IsTrue(DMCharacterSelect.TryGetLocal(out DMPlayerEntry worn) && worn.Outfit == 1 && worn.Hat == 2,
                    $"second color set, no hat (outfit {worn.Outfit}, hat {worn.Hat})");
                Assert.AreEqual(picked, worn.Character, "still the same character");
                DMOutGameUI.Instance.CloseOutfit();
                yield return null;
                Assert.AreEqual(DMOutGameScreen.None, DMOutGameUI.Instance.Current, "done closes the outfit screen");
                yield return null; // the dressing room follows the screen at the end of a frame
                Assert.IsFalse(DMDressingRoom.Instance.Showing, "back from the dressing room to the doll's own view");
                Assert.IsNotNull(DMOutfitWardrobe.InReach(DMDoll.Local), "facing the wardrobe again, so the next press opens it (not the dream)");
                Assert.AreEqual(1, DMSettings.Current.outfit, "the clothes are remembered for the next room");
                Assert.AreEqual(2, DMSettings.Current.hat);
                yield return WaitFor(() => DMWaitingRoom.Instance != null && DMWaitingRoom.Instance.CanStart && DMDoll.Local != null, 30f);
                Assert.IsTrue(DMWaitingRoom.Instance != null && DMWaitingRoom.Instance.CanStart, "waiting room ready to start");
                Assert.IsNotNull(DMDoll.Local, "a doll in the waiting room");
                Assert.AreEqual(DMRoundState.Waiting, DMGameState.Instance.RoundState);
                Assert.IsTrue(DMRoomFlow.InWaitingRoom, "players may come in now");

                // The host's interact key opens the workshop; the dream starts from its quest board.
                DMDoll.Local.ServerInteract();
                Assert.IsTrue(DMRoomFlow.GoingToWorkshop, "to the workshop");
                Assert.IsFalse(DMRoomFlow.InWaitingRoom, "nobody comes in during the change");
                yield return WaitFor(() => DMRoomFlow.InWorkshop && DMWaitingRoom.Instance != null && DMWaitingRoom.Instance.CanStart && DMDoll.Local != null, 30f);
                Assert.IsTrue(DMRoomFlow.InWorkshop && DMRoomFlow.InWaitingRoom, "in the workshop, where players may come in, too");
                Assert.IsTrue(DMWorkshop.Instance.Depart(0), "off to the first quest");
                Assert.IsTrue(DMRoomFlow.GoingToDream, "into the dream");
                yield return WaitFor(() => SceneManager.GetActiveScene().name == DMSession.GameScene && DMGameMode.Instance != null, 30f);
                Assert.AreEqual(DMSession.GameScene, SceneManager.GetActiveScene().name);
                ui = DMOutGameUI.Instance;
                Assert.IsNotNull(ui, "game scene has the out-game UI");

                yield return WaitFor(() => DMGameState.Instance != null && DMGameState.Instance.RoundState == DMRoundState.Playing, 60f);
                Assert.AreEqual(DMRoundState.Playing, DMGameState.Instance.RoundState, "round starts");
                yield return null;
                Assert.IsFalse(ui.LoadingVisible, "loading screen gone once the round plays");
                Assert.AreEqual(DMOutGameScreen.None, ui.Current, "no menu over the game");
                Assert.AreEqual(1, DMGameState.Instance.Players.Count, "host is in the player list");
                Assert.AreEqual(DMSettings.Current.nickname, DMGameState.Instance.Players[0].Name.ToString(), "with its nickname");

                ui.OpenPause();
                Assert.IsTrue(DMOutGameUI.BlocksGameInput, "pause frees the mouse");
                ui.Resume();
                Assert.AreEqual(DMOutGameScreen.None, ui.Current);

                // Leave: back to the menu, network gone.
                DMSession.Leave();
                yield return WaitFor(() => SceneManager.GetActiveScene().name == DMSession.MenuScene && DMOutGameUI.Instance != null, 30f);
                yield return null;
                Assert.AreEqual(DMSession.MenuScene, SceneManager.GetActiveScene().name, "back in the menu");
                Assert.IsTrue(NetworkManager.Singleton == null, "network shut down and removed");
                Assert.AreEqual(DMOutGameScreen.Menu, DMOutGameUI.Instance.Current, "menu (title only once)");

                // Join nowhere: comes back to the menu with the reason.
                DMOutGameUI.Instance.Show(DMOutGameScreen.JoinRoom);
                DMSession.Join("127.0.0.1");
                yield return WaitFor(() => DMSession.IsConnecting, 20f);
                Assert.IsTrue(DMSession.IsConnecting, "knocking on the host's door");
                yield return WaitFor(() => SceneManager.GetActiveScene().name == DMSession.MenuScene && DMOutGameUI.Instance != null && DMOutGameUI.Instance.PopupOpen, DMSession.ConnectTimeoutSeconds + 15f);
                Assert.AreEqual(DMSession.MenuScene, SceneManager.GetActiveScene().name, "failed join returns to the menu");
                Assert.IsTrue(DMOutGameUI.Instance.PopupOpen, "with a pop-up");
                StringAssert.Contains("접속하지 못했습니다", DMOutGameUI.Instance.PopupText);
                Debug.Log($"[DMTest] PASS out-game flow; failed join said: {DMOutGameUI.Instance.PopupText}");

                Assert.IsEmpty(errors, string.Join("\n", errors));
            }
            finally
            {
                Application.logMessageReceived -= OnLog;
            }
        }
    }
}
