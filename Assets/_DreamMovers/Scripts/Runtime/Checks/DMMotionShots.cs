using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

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
            yield return new WaitForSecondsRealtime(1f);
            ui.Show(DMOutGameScreen.Menu);
            yield return Record("1_menu", 0.5f);
            ui.Show(DMOutGameScreen.CreateRoom);
            yield return Record("2_create_room", 0.5f);
            ui.Show(DMOutGameScreen.Menu);
            yield return new WaitForSecondsRealtime(0.5f);
            ui.ShowPopup("종료", "게임을 끌까요?", "끄기", null, "취소", null);
            yield return Record("3_popup_opens", 0.5f);
            ui.ClosePopup(false);
            yield return Record("4_popup_closes", 0.3f);
            ui.PlaySolo();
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
            workshop.Depart(0);
            yield return new WaitUntil(() => DMGameState.Instance != null && DMGameState.Instance.RoundState == DMRoundState.Playing && DMDoll.Local != null && !DMOutGameUI.Instance.LoadingVisible);
            yield return Record("7_dream_begins", 0.8f);
            foreach (DMMonster monster in DMMonster.All)
            {
                monster.ThinkPaused = true;
            }
            yield return new WaitForSecondsRealtime(1f);
            DMValuable item = DMValuable.All.Where(v => v.CanExtract && !(v is DMCottonBall)).OrderBy(v => v.MassKg).First();
            item.ServerPlace(DMExtractionZone.Instance.transform.position + Vector3.up * (item.Size.y * 0.5f + 0.1f), Quaternion.identity);
            int banked = DMGameState.Instance.CollectedValue;
            float until = Time.time + 5f;
            yield return new WaitUntil(() => DMGameState.Instance.CollectedValue > banked || Time.time > until);
            yield return Record("8_delivered", 1f);
            DMDoll.Local.Down();
            yield return new WaitUntil(() => DMResultView.IsShowing);
            yield return Record("9_result", 1.6f);
            Application.Quit(0);
        }

        IEnumerator Record(string name, float seconds)
        {
            var frames = new List<(int Ms, Texture2D Picture)>();
            float from = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - from < seconds)
            {
                yield return new WaitForEndOfFrame();
                frames.Add((Mathf.RoundToInt((Time.realtimeSinceStartup - from) * 1000f), ScreenCapture.CaptureScreenshotAsTexture()));
            }
            string into = Path.Combine(folder, name);
            Directory.CreateDirectory(into);
            foreach ((int ms, Texture2D picture) in frames)
            {
                File.WriteAllBytes(Path.Combine(into, $"{ms:0000}.png"), picture.EncodeToPNG());
                Destroy(picture);
            }
        }
    }
}
