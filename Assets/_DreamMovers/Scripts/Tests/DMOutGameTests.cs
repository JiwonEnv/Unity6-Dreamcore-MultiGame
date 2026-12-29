using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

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
            File.Delete(DMCollection.FilePath);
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
            settings.nickname = "  솜뭉치가된곰인형입니다아아  ";
            settings.Save();

            DMSettings.Reload();
            DMSettings loaded = DMSettings.Current;
            Assert.AreEqual(0.25f, loaded.masterVolume, 1e-4f);
            Assert.AreEqual(2.5f, loaded.mouseSensitivity, 1e-4f);
            Assert.IsTrue(loaded.invertY);
            Assert.AreEqual(0.4f, loaded.collapseIntensity, 1e-4f);
            Assert.AreEqual(DMSettings.MaxNicknameLength, loaded.nickname.Length, "nickname trimmed and cut to 12");

            File.WriteAllText(settingsPath, "{ not json");
            DMSettings.Reload();
            Assert.AreEqual(1f, DMSettings.Current.masterVolume, "a broken file falls back to defaults");
            Assert.IsTrue(DMSafeFile.TakeNotice(out _), "and says so");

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
            Assert.AreSame(DMControls.KeyName(DMControls.Drop), DMControls.KeyName(DMControls.Drop), "a key's name is made once, not each time a screen asks");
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
            Assert.IsNotNull(DMKeyList.ResolveDuplicate(people, string.Empty), "a key in use is refused");
            Assert.AreEqual("없음", DMControls.KeyName(people));
            Assert.AreEqual("V", DMControls.Talk.GetBindingDisplayString(0), "and talking keeps its key");
            DMControls.LoadOverrides(string.Empty);
            Assert.AreEqual("Space", DMControls.Jump.GetBindingDisplayString(0));
            Assert.AreEqual(23, DMControls.Rebindables().Count, "WASD (4) + jump, sprint, grab, rotate, throw, point, talk, people, emote, say, crouch, interact, two for equipment, four slots, drop");
        }

        [Test]
        public void ChangingToAKeyInUseSwapsThem()
        {
            DMControls.Map.RemoveAllBindingOverrides();
            DMControls.Rebindable jump = DMControls.Rebindables().Find(k => k.Action == DMControls.Jump);
            DMControls.Rebindable forward = DMControls.Rebindables().Find(k => k.Action == DMControls.Move && k.Label.EndsWith("앞"));
            // Jump is changed to W, which Move forward uses.
            DMControls.Jump.ApplyBindingOverride(jump.BindingIndex, "<Keyboard>/w");
            string note = DMKeyList.ResolveDuplicate(jump, "<Keyboard>/space");
            StringAssert.Contains(forward.Label, note);
            Assert.AreEqual("<Keyboard>/space", DMControls.Move.bindings[forward.BindingIndex].effectivePath, "forward takes jump's old key");
            Assert.AreEqual("<Keyboard>/w", DMControls.Jump.bindings[jump.BindingIndex].effectivePath);
            Assert.IsNull(DMKeyList.ResolveDuplicate(jump, "<Keyboard>/w"), "no clash, nothing swapped");
            DMControls.Map.RemoveAllBindingOverrides();
        }

        [Test]
        public void TheLeftButtonNeverLeavesGrab()
        {
            DMControls.Map.RemoveAllBindingOverrides();
            DMControls.Rebindable grab = DMControls.Rebindables().Find(k => k.Action == DMControls.Grab);
            // Grab is changed to E, which Interact uses: a swap would give Interact the left button, so it is undone.
            DMControls.Grab.ApplyBindingOverride(grab.BindingIndex, "<Keyboard>/e");
            string note = DMKeyList.ResolveDuplicate(grab, "<Mouse>/leftButton");
            StringAssert.Contains("잡기 전용", note);
            Assert.AreEqual("<Mouse>/leftButton", DMControls.Grab.bindings[grab.BindingIndex].effectivePath, "grab keeps the left button");
            Assert.AreEqual("<Keyboard>/e", DMControls.Interact.bindings[0].effectivePath, "interact keeps E");
            // To a free key it moves fine.
            DMControls.Grab.ApplyBindingOverride(grab.BindingIndex, "<Keyboard>/x");
            Assert.IsNull(DMKeyList.ResolveDuplicate(grab, "<Mouse>/leftButton"));
            DMControls.Map.RemoveAllBindingOverrides();
        }

        [Test]
        public void LoadingScreenNeverHidesAFailedRound()
        {
            Assert.IsTrue(DMLoadingView.WaitingForMap(null, false, false), "no game state yet");
            Assert.IsTrue(DMLoadingView.WaitingForMap(DMRoundState.Preparing, true, false));
            Assert.IsTrue(DMLoadingView.WaitingForMap(DMRoundState.Playing, false, false), "joined mid-round, map still building");
            Assert.IsFalse(DMLoadingView.WaitingForMap(DMRoundState.Playing, true, false));
            Assert.IsFalse(DMLoadingView.WaitingForMap(DMRoundState.Aborted, false, false), "generation failed: the HUD says so");
            Assert.IsFalse(DMLoadingView.WaitingForMap(DMRoundState.Playing, false, true), "this PC's build failed: sent back instead");
        }

        [Test]
        public void EveryTipComesUpBeforeOneComesAgain()
        {
            System.Collections.Generic.List<string> all = DMLoadingTips.All();
            CollectionAssert.AllItemsAreUnique(all);
            CollectionAssert.DoesNotContain(all, string.Empty);
            var tips = new DMLoadingTips();
            var seen = new System.Collections.Generic.List<string>();
            for (int i = 0; i < all.Count; i++)
            {
                tips.Next();
                seen.Add(tips.Current);
            }
            CollectionAssert.AreEquivalent(all, seen);
            tips.Next();
            Assert.AreNotEqual(seen[seen.Count - 1], tips.Current, "not the same one twice in a row");
        }

        [Test]
        public void ARoomThatDidNotOpenIsOfferedAgain()
        {
            int asked = 0;
            DMJoinRetry.Remember(() => asked++);
            Assert.IsTrue(DMJoinRetry.Offers(DMConnectionMessages.TooSlow));
            Assert.IsTrue(DMJoinRetry.Offers(DMConnectionMessages.FriendRoomFull));
            Assert.IsTrue(DMJoinRetry.Offers(DMConnectionMessages.ReasonForPlayer(null, true, null)), "the connection broke");
            Assert.IsFalse(DMJoinRetry.Offers(DMConnectionMessages.Kicked));
            Assert.IsFalse(DMJoinRetry.Offers(DMConnectionMessages.HostClosedRoom));
            Assert.IsFalse(DMJoinRetry.Offers(DMConnectionMessages.OtherVersion("1", "2")));
            DMJoinRetry.Go();
            Assert.AreEqual(1, asked);
            DMJoinRetry.Forget();
            Assert.IsFalse(DMJoinRetry.Offers(DMConnectionMessages.TooSlow), "after opening a room of one's own");
        }

        [Test]
        public void DroppedPlayersReadKoreanReasons()
        {
            Assert.AreEqual("방이 가득 찼습니다 (최대 4명)", DMConnectionMessages.ReasonForPlayer("방이 가득 찼습니다 (최대 4명)", false, "1.2.3.4"), "host's refusal shown as is");
            Assert.AreEqual("방장이 방을 닫았습니다", DMConnectionMessages.ReasonForPlayer("Disconnected due to host shutting down.", true, "1.2.3.4"));
            StringAssert.Contains("접속하지 못했습니다", DMConnectionMessages.ReasonForPlayer("[Disconnect Event][Client-0][MaxConnectionAttempts] Connection closed", false, "1.2.3.4"));
            Assert.AreEqual("방장과 연결이 끊겼습니다", DMConnectionMessages.ReasonForPlayer(null, true, "1.2.3.4"));
        }

        [Test]
        public void HostLetsInOnlyWhoFits()
        {
            DMJoinRequest request = DMJoinRequest.Read(DMJoinRequest.Payload("0.1", "토끼"));
            Assert.AreEqual("0.1", request.Version);
            Assert.AreEqual("토끼", request.Nickname);

            Assert.IsTrue(DMJoinRules.Evaluate(request, "0.1", 1, 4, false, out string reason));
            Assert.IsEmpty(reason);
            Assert.IsFalse(DMJoinRules.Evaluate(request, "0.2", 1, 4, false, out reason));
            StringAssert.Contains("버전", reason);
            Assert.IsFalse(DMJoinRules.Evaluate(request, "0.1", 4, 4, false, out reason));
            StringAssert.Contains("가득", reason);
            Assert.IsFalse(DMJoinRules.Evaluate(request, "0.1", 1, 1, false, out reason), "a solo room takes nobody");
            Assert.IsFalse(DMJoinRules.Evaluate(request, "0.1", 2, 4, true, out reason), "nobody walks into a dream");
            StringAssert.Contains("진행 중", reason);
            Assert.IsFalse(DMJoinRules.Evaluate(DMJoinRequest.Read(null), "0.1", 1, 4, false, out reason), "no payload");
        }

        [Test]
        public void WardrobeHasWholePiecesAndForgetsMissingOnes()
        {
            DMWardrobeData all = DMWardrobeData.Current;
            Assert.AreEqual(5, all.costumes.Count, "fox, bear, rabbit, monkey, mouse");
            Assert.Greater(all.colors.Count, 1);
            Assert.AreEqual(0, all.hats[0].shapes.Count, "the first hat is none");
            foreach (DMWardrobeData.Piece piece in all.costumes)
            {
                Assert.IsNotEmpty(piece.displayName);
                Assert.IsNotEmpty(piece.shapes);
            }
            for (int i = 0; i < 20; i++)
            {
                Assert.IsTrue(all.Has(all.Random()));
            }
            Assert.IsFalse(all.Has(new DMLook(all.costumes.Count, 0, 0)));

            DMSettings settings = DMSettings.Current;
            settings.SetLook(new DMLook(0, 0, 200));
            Assert.IsTrue(all.Has(settings.EnsureLook()), "a hat that is gone: something else to wear");
            settings.SetLook(new DMLook(3, 2, 1));
            settings.ResetOptions();
            Assert.AreEqual(new DMLook(3, 2, 1), settings.EnsureLook(), "resetting the options keeps the clothes");
            Assert.AreEqual(4, DMMyLook.Wrap(-1, 5));
            Assert.AreEqual(0, DMMyLook.Wrap(5, 5));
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
        [Timeout(60000)]
        public IEnumerator APadMovesThroughTheMenus()
        {
            LogAssert.ignoreFailingMessages = true;
            InputSettings.EditorInputBehaviorInPlayMode editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSettings.BackgroundBehavior background = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var pad = InputSystem.AddDevice<Gamepad>();
            IEnumerator Press(GamepadButton button)
            {
                InputSystem.QueueStateEvent(pad, new GamepadState(button));
                yield return null;
                yield return null;
                InputSystem.QueueStateEvent(pad, new GamepadState());
                yield return null;
                yield return null;
            }
            try
            {
                yield return SceneManager.LoadSceneAsync(MenuScenePath, LoadSceneMode.Single);
                yield return null;
                DMOutGameUI ui = DMOutGameUI.Instance;
                VisualElement root = ui.GetComponent<UIDocument>().rootVisualElement;
                VisualElement Focused() => root.focusController.focusedElement as VisualElement;
                // UI Toolkit makes this of the pad's cross, but not in the editor without a window: DMPadCheck presses the real one in the built game.
                void Down()
                {
                    using NavigationMoveEvent move = NavigationMoveEvent.GetPooled(NavigationMoveEvent.Direction.Down);
                    move.target = Focused() ?? root.panel.visualTree;
                    root.panel.visualTree.SendEvent(move);
                }
                ui.Show(DMOutGameScreen.Menu);
                yield return null;
                Assert.IsNull(Focused(), "with the mouse nothing is chosen");
                Assert.AreEqual("solo", ui.MenuTag.Chosen?.name, "but the label is on the first line");
                Down();
                Assert.IsNotNull(Focused(), "the first press chooses a button");
                Assert.AreEqual("create-room", Focused().name, "the one after the marked line, not the name field");
                Down();
                Assert.AreEqual("join-room", Focused().name, "the next press moves on");

                ui.ShowPopup("제목", "글", "예", null, "아니요");
                yield return null;
                Down();
                Assert.AreEqual("popup-cancel", Focused()?.name, "a question starts on the answer that changes nothing");
                yield return Press(GamepadButton.East);
                Assert.IsFalse(ui.PopupOpen, "B goes back");
                Assert.AreEqual(DMOutGameScreen.Menu, ui.Current);

                ui.Show(DMOutGameScreen.Settings);
                ui.SettingsView.Open();
                yield return null;
                string tab = ui.SettingsView.ShownTab;
                yield return Press(GamepadButton.RightShoulder);
                Assert.AreNotEqual(tab, ui.SettingsView.ShownTab, "the shoulder turns the page");
                yield return Press(GamepadButton.East);
                Assert.AreEqual(DMOutGameScreen.Menu, ui.Current);
            }
            finally
            {
                InputSystem.RemoveDevice(pad);
                InputSystem.settings.editorInputBehaviorInPlayMode = editorInput;
                InputSystem.settings.backgroundBehavior = background;
                LogAssert.ignoreFailingMessages = false;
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

                DMMenuCamera view = Camera.main.GetComponent<DMMenuCamera>();
                Quaternion straight = view.transform.rotation;
                view.Pointed = new Vector2(1f, 0f);
                yield return new WaitForSecondsRealtime(1.5f);
                Assert.Greater((Quaternion.Inverse(straight) * view.transform.rotation).eulerAngles.y, 1f, "the camera looks toward the mouse");
                Assert.Less(Quaternion.Angle(straight, view.transform.rotation), 5f, "but only a little");
                DMSettings.Current.reduceMotion = true;
                yield return new WaitForSecondsRealtime(2.5f);
                Assert.Less(Quaternion.Angle(straight, view.transform.rotation), 0.1f, "not with less movement in the settings");
                DMSettings.Current.reduceMotion = false;
                view.Pointed = null;

                ui.Show(DMOutGameScreen.Menu);
                Assert.IsFalse(string.IsNullOrEmpty(DMSettings.Current.nickname), "a nickname is picked on first visit");
                ui.Show(DMOutGameScreen.Settings);
                ui.SettingsView.Open();
                ui.SettingsView.ShowTab("controls");
                ui.SettingsView.StepTab(1);
                Assert.AreEqual("voice", ui.SettingsView.ShownTab, "E: the next page");
                ui.SettingsView.StepTab(-1);
                ui.SettingsView.StepTab(-1);
                ui.SettingsView.StepTab(-1);
                ui.SettingsView.StepTab(-1);
                Assert.AreEqual(DMSettingsScreen.Tabs[^1], ui.SettingsView.ShownTab, "Q: back past the first page to the last");
                VisualElement about = ui.GetComponent<UIDocument>().rootVisualElement.Q("settings-screen").Q("about");
                Assert.AreEqual("credits", ui.SettingsView.ShownTab);
                Assert.AreEqual(DisplayStyle.None, about.style.display.value, "the credits have no rows to tell about");
                ui.SettingsView.ShowTab("voice");
                ui.SettingsView.Mic.Start(DMVoiceBackends.Pretend(() => Time.realtimeSinceStartupAsDouble));
                yield return new WaitForSecondsRealtime(0.5f);
                Assert.Greater(ui.SettingsView.Mic.Shown, 0.1f, "the bar moves with the voice");
                ui.SettingsView.ShowTab("accessibility");
                Assert.IsFalse(ui.SettingsView.Mic.Test.IsOn, "another page: nobody records any more");
                VisualElement screen = ui.GetComponent<UIDocument>().rootVisualElement.Q("settings-screen");
                screen.Query(className: "field").ForEach(row => Assert.IsFalse(string.IsNullOrEmpty(row.tooltip), $"'{row.name}' says what it is for"));
                Assert.AreEqual(screen.Q($"page-{ui.SettingsView.ShownTab}").Query(className: "field").First().tooltip, screen.Q<Label>("about-text").text, "about the first row of the page");
                ui.CloseSettings();
                Assert.AreEqual(DMOutGameScreen.Menu, ui.Current);
                Assert.IsTrue(File.Exists(settingsPath), "closing settings saves");

                // Play alone: the game scene loads and this machine hosts a room nobody else can join.
                // (Rooms with friends go through Steam, which batch runs do not start.)
                ui.PlaySolo(true);
                yield return WaitFor(() => NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer, 30f);
                Assert.IsTrue(NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer, "hosting after play alone");
                Assert.IsTrue(DMSession.IsSolo, "solo room");
                Assert.AreEqual(1, DMSession.MaxPlayers, "room for one");
                Assert.AreEqual(DMConnection.Address, DMSession.Connection, "no Steam needed alone");
                Assert.AreEqual("127.0.0.1", NetworkManager.Singleton.GetComponent<Unity.Netcode.Transports.UTP.UnityTransport>().ConnectionData.ServerListenAddress, "listens on this PC only");

                // Every room opens in the waiting room: a doll to walk around, no map, no timer, nothing to pick first.
                Assert.AreEqual(DMSession.RoomScene, SceneManager.GetActiveScene().name, "room opens in the waiting room");
                yield return WaitFor(() => DMDoll.Local != null && DMMyLook.CanChange && !DMOutGameUI.Instance.LoadingVisible, 30f);
                Assert.AreEqual(DMOutGameScreen.None, DMOutGameUI.Instance.Current, "no screen in the way");
                Assert.IsTrue(DMMyLook.TryGetLocal(out DMPlayerEntry first) && first.Look.Equals(DMSettings.Current.look) && DMSettings.Current.lookPicked, "in the saved clothes from the start");

                // The wardrobe: walk up to it, press the interact key.
                DMOutfitWardrobe wardrobe = Object.FindAnyObjectByType<DMOutfitWardrobe>();
                Assert.IsNotNull(wardrobe, "the waiting room has a wardrobe");
                Vector3 stand = wardrobe.transform.position + wardrobe.transform.forward * 1.2f;
                DMDoll.Local.OwnerTeleport(new Vector3(stand.x, DMDoll.Local.transform.position.y, stand.z), wardrobe.transform.eulerAngles.y + 180f);
                yield return new WaitForSeconds(0.3f);
                Assert.IsNotNull(DMOutfitWardrobe.InReach(DMDoll.Local), "standing at the wardrobe, facing it");
                Assert.IsTrue(DMMyLook.CanChange, "clothes can change in the waiting room");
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
                DMWardrobeData all = DMWardrobeData.Current;
                DMLook wanted = new DMLook(DMMyLook.Wrap(first.Look.costume + 2, all.costumes.Count), DMMyLook.Wrap(first.Look.color - 1, all.colors.Count), DMMyLook.Wrap(first.Look.hat + 1, all.hats.Count));
                // Quick presses add up before the room has answered.
                DMMyLook.Step(1, 0, 0);
                DMMyLook.Step(1, 0, 0);
                DMMyLook.Step(0, -1, 0);
                DMMyLook.Step(0, 0, 1);
                Assert.IsTrue(DMMyLook.Rename("  새 이름  "));
                Assert.IsFalse(DMMyLook.Rename("   "), "an empty name changes nothing");
                yield return WaitFor(() => DMMyLook.TryGetLocal(out DMPlayerEntry now) && now.Look.Equals(wanted) && now.Name.ToString() == "새 이름", 5f);
                Assert.IsTrue(DMMyLook.TryGetLocal(out DMPlayerEntry worn));
                Assert.AreEqual(wanted, worn.Look, "clothes, color and hat change on their own");
                Assert.AreEqual("새 이름", worn.Name.ToString(), "the name over the head");
                // Straight to the server: something that is not in the wardrobe.
                DMGameState.Instance.WearRpc(new DMLook(250, 0, 0));
                yield return null;
                yield return null;
                Assert.IsTrue(DMMyLook.TryGetLocal(out worn) && worn.Look.Equals(wanted), "the server takes only what is there");
                // The second page: what they have can be put on here, what they do not have cannot.
                DMOutfitView outfit = DMOutGameUI.Instance.OutfitView;
                List<DMCosmetic> cosmetics = DMCosmeticDatabase.Current.cosmetics;
                DMCollection.Add(cosmetics[0], DMCosmeticWay.Dream);
                outfit.Show(DMOutfitPage.Cosmetics);
                List<Button> tiles = outfit.Collection.Query<Button>("tile").ToList();
                Assert.AreEqual(cosmetics.Count, tiles.Count, "everything is on the page, owned or not");
                Assert.IsTrue(tiles[0].enabledSelf && !tiles[1].enabledSelf, "only what they have can be pressed");
                Assert.AreEqual("???", tiles[1].Q<Label>("tile-name").text);
                outfit.Collection.Press(cosmetics[1]);
                outfit.Collection.Press(cosmetics[0]);
                int slot = DMCosmeticDatabase.Current.slots.IndexOf(cosmetics[0].slot);
                wanted.extras = wanted.extras.With(slot, 1);
                yield return WaitFor(() => DMMyLook.TryGetLocal(out DMPlayerEntry now) && now.Look.Equals(wanted), 5f);
                Assert.IsTrue(DMMyLook.TryGetLocal(out worn) && worn.Look.Equals(wanted), "worn for the whole room");
                outfit.Collection.StepTab(-1);
                Assert.AreEqual(0, outfit.Collection.Query<Button>("tile").ToList().Count, "around to the challenges");
                DMOutGameUI.Instance.CloseOutfit();
                Assert.AreEqual(0, DMCollection.FreshCount, "seen now");
                yield return null;
                Assert.AreEqual(DMOutGameScreen.None, DMOutGameUI.Instance.Current, "done closes the outfit screen");
                yield return null; // the dressing room follows the screen at the end of a frame
                Assert.IsFalse(DMDressingRoom.Instance.Showing, "back from the dressing room to the doll's own view");
                Assert.IsNotNull(DMOutfitWardrobe.InReach(DMDoll.Local), "facing the wardrobe again, so the next press opens it (not the dream)");
                Assert.AreEqual(wanted, DMSettings.Current.look, "the clothes are remembered for the next room");
                Assert.AreEqual("새 이름", DMSettings.Current.nickname);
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

        [Test]
        public void QualityIsRememberedByName()
        {
            string before = DMSettings.Current.quality;
            int level = QualitySettings.GetQualityLevel();
            foreach (string name in DMGraphicsQuality.Names)
            {
                DMGraphicsQuality.Apply(name);
                Assert.AreEqual(name, QualitySettings.names[QualitySettings.GetQualityLevel()]);
            }
            Assert.DoesNotThrow(() => DMGraphicsQuality.Apply("a level that is gone"));
            Assert.That(DMGraphicsQuality.Names, Does.Contain(QualitySettings.names[QualitySettings.GetQualityLevel()]));
            Assert.AreEqual(before, DMSettings.Current.quality, "trying a level does not save it");
            QualitySettings.SetQualityLevel(level);
        }
    }
}
