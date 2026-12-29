using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// -dmmotionshot=FOLDER (dev builds and the editor only): every frame of the screens' movements, a folder each, named by
    /// the milliseconds since the start. For looking at timing and for moving pictures; run it in a small window.
    /// </summary>
    public class DMMotionShots : MonoBehaviour
    {
        string folder;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartIfAsked()
        {
            if (DMArgs.TryGet("dmmotionshot=", out string path))
            {
                Directory.CreateDirectory(path);
                DMSettings.PathOverride = Path.Combine(path, "settings.json");
                DMSettings.Reload();
                DMCosmeticExchange.Luck = 0f;
                Application.runInBackground = true;
                var shots = new GameObject("DM Motion Shots").AddComponent<DMMotionShots>();
                shots.folder = path;
                DontDestroyOnLoad(shots.gameObject);
            }
        }

        IEnumerator Start()
        {
            yield return new WaitUntil(() => DMOutGameUI.Instance != null);
            DMOutGameUI ui = DMOutGameUI.Instance;
            ui.Show(DMOutGameScreen.Title);
            DMMenuCamera view = Camera.main.GetComponent<DMMenuCamera>();
            view.Pointed = new Vector2(-1f, -1f);
            yield return new WaitForSecondsRealtime(3f);
            view.Pointed = new Vector2(1f, 1f);
            yield return Record("0_title_mouse_to_the_right", 2f);
            view.Pointed = new Vector2(-1f, -1f);
            yield return Record("0_title_mouse_to_the_left", 2f);
            view.Pointed = null;
            yield return new WaitForSecondsRealtime(2f);
            ui.Show(DMOutGameScreen.Menu);
            yield return Record("1_menu", 3f);
            VisualElement buttons = ui.GetComponent<UIDocument>().rootVisualElement;
            buttons.Q<Button>("solo").Focus();
            yield return Record("1b_pin", 0.8f);
            foreach (string passed in new[] { "create-room", "join-room", "settings" })
            {
                buttons.Q<Button>(passed).Focus();
                yield return new WaitForSecondsRealtime(0.03f);
            }
            yield return Record("1c_pin_after_three_lines", 0.8f);
            ui.Show(DMOutGameScreen.CreateRoom);
            yield return Record("2_create_room", 0.5f);
            ui.Show(DMOutGameScreen.Menu);
            yield return new WaitForSecondsRealtime(0.5f);
            ui.ShowPopup(DMText.Of("종료"), DMText.Of("게임을 끌까요?"), DMText.Of("끄기"), null, DMText.Of("취소"), null);
            yield return Record("3_popup_opens", 0.5f);
            ui.ClosePopup(false);
            yield return Record("4_popup_closes", 0.3f);
            ui.PlaySolo(true);
            yield return new WaitUntil(() => DMWaitingRoom.Instance != null && DMWaitingRoom.Instance.CanStart && DMDoll.Local != null);
            DMDoll.Local.ServerInteract();
            yield return new WaitUntil(() => DMRoomFlow.InWorkshop && DMWorkshop.Instance != null && DMWorkshop.Instance.IsOpen && DMDoll.Local != null && !DMOutGameUI.Instance.LoadingVisible);
            yield return new WaitForSecondsRealtime(1f);
            DMWorkshop workshop = DMWorkshop.Instance;
            DMStationScreens.Instance.Panel.Open(new DMQuestBoardPage(workshop));
            yield return Record("5_quest_board", 0.5f);
            DMStationScreens.Instance.Panel.Close();
            yield return new WaitForSecondsRealtime(0.5f);
            workshop.DebugBook.Save.money += 850;
            workshop.DebugCommit();
            yield return Record("6_money", 0.9f);
            DMHandShots.ChooseDream(workshop);
            workshop.Depart(0);
            yield return new WaitUntil(() => DMGameState.Instance != null && DMGameState.Instance.RoundState == DMRoundState.Playing && DMDoll.Local != null && !DMOutGameUI.Instance.LoadingVisible);
            yield return Record("7_dream_begins", 0.8f);
            foreach (DMMonster monster in DMMonster.All)
            {
                monster.ThinkPaused = true;
            }
            yield return new WaitForSecondsRealtime(1f);
            DMValuable item = DMValuable.All.Where(v => v.CanExtract && !(v is DMCottonBall)).OrderBy(v => v.MassKg).First();
            DMDoll doll = DMDoll.Local;
            Transform box = DMExtractionZone.Instance.transform;
            Vector3 stand = box.position + box.forward * 3f;
            stand.y = DMGameMode.Instance.Generator.transform.position.y + 0.05f;
            doll.OwnerTeleport(stand, Quaternion.LookRotation(box.position - stand).eulerAngles.y);
            doll.OwnerSetPitch(18f);
            yield return new WaitForSecondsRealtime(0.5f);
            item.ServerPlace(doll.EyePosition + doll.ViewRotation * Vector3.forward, Quaternion.identity);
            doll.Grab.ServerHold(item);
            doll.Grab.ServerSetHoldDistance(1f);
            yield return new WaitForSecondsRealtime(0.8f);
            doll.Grab.ServerSetHoldDistance(2.4f);
            yield return Record("8_over_the_music_box", 1f);
            doll.Grab.ServerDropHeld();
            yield return Record("8_delivered", 1f);
            yield return DMHandShots.All(doll, Record);
            DMGameMode.Instance.SoloGetUp.Left = 1;
            doll.Down();
            yield return new WaitUntil(() => DMDoll.Local == null);
            yield return new WaitUntil(() => DMDoll.Local != null);
            yield return Record("8_up_again", 0.8f);
            DMGameMode.Instance.SoloGetUp.Left = 0;
            DMDoll.Local.Down();
            yield return new WaitUntil(() => DMResultView.IsShowing);
            yield return Record("9_result", 1.6f);
            Application.Quit(0);
        }

        IEnumerator Record(string name, float seconds) => DMFrameRecorder.Record(Path.Combine(folder, name), seconds);
    }
}
