using System.Collections;
using System.IO;
using System.Linq;
using ProcLevelGen;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// -dmmonstershot=FOLDER (dev builds and the editor only): what each monster can do, the thread
    /// under strain, and the pieces that fly at a crack, a delivery and a catch, seen by a doll in the start room, a folder of frames each. For looking at the warnings and for moving pictures.
    /// </summary>
    public class DMMonsterShots : MonoBehaviour
    {
        const string Quest = "DMQuest_QuietManor";
        const int Seed = 535117761;

        string folder;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartIfAsked()
        {
            if (DMArgs.TryGet("dmmonstershot=", out string path))
            {
                Directory.CreateDirectory(path);
                DMSettings.PathOverride = Path.Combine(path, "settings.json");
                DMSettings.Reload();
                // Put a settings.json in the folder to look at another graphics quality.
                DMSettings.Current.Apply();
                Application.runInBackground = true;
                var shots = new GameObject("DM Monster Shots").AddComponent<DMMonsterShots>();
                shots.folder = path;
                DontDestroyOnLoad(shots.gameObject);
            }
        }

        static Vector3 Plan(float x, float y) => DMGameMode.Instance.Generator.transform.TransformPoint(PLGSpace.ToUnity(new Vector3(x, y, 0f)));
        static float Yaw(float degrees) => DMGameMode.Instance.Generator.transform.eulerAngles.y + degrees;
        static void Stand(float x, float y, float yaw) => DMDoll.Local.OwnerTeleport(Plan(x, y) + Vector3.up * 0.05f, Yaw(yaw));

        IEnumerator Start()
        {
            yield return new WaitUntil(() => DMOutGameUI.Instance != null);
            DMOutGameUI.Instance.PlaySolo(true);
            yield return new WaitUntil(() => DMWaitingRoom.Instance != null && DMWaitingRoom.Instance.CanStart && DMDoll.Local != null);
            DMDoll.Local.ServerInteract();
            yield return new WaitUntil(() => DMRoomFlow.InWorkshop && DMWorkshop.Instance != null && DMWorkshop.Instance.IsOpen && DMDoll.Local != null);
            DMWorkshop.Instance.DebugDepart(Quest, Seed);
            // The start room is the stage: monsters may come in.
            yield return new WaitUntil(() => FindAnyObjectByType<DMSafeZone>() != null);
            FindAnyObjectByType<DMSafeZone>().gameObject.SetActive(false);
            yield return new WaitUntil(() => DMGameState.Instance != null && DMGameState.Instance.RoundState == DMRoundState.Playing && DMDoll.Local != null);
            DMGameMode.Instance.IgnoreAllDown = true;
            foreach (DMMonster monster in DMMonster.All)
            {
                monster.ThinkPaused = true;
            }
            DMButler butler = DMMonster.All.OfType<DMButler>().First();
            DMBellHorse horse = DMMonster.All.OfType<DMBellHorse>().First();
            yield return new WaitForSeconds(3f);

            // Hears something faint behind its shoulder and turns to it, neck first; then goes home on foot.
            Stand(-50f, -330f, 90f);
            horse.ServerPlace(Plan(0f, 150f), Yaw(0f));
            yield return new WaitForSeconds(0.5f);
            horse.ThinkPaused = false;
            DMNoise.Report(Plan(-40f, -140f), 5f, null);
            yield return Record("0_listens", 1.6f);
            horse.ServerPark();
            horse.ThinkPaused = true;

            // Rears, runs across the room, stands winded.
            Stand(-50f, -330f, 90f);
            horse.ServerPlace(Plan(-250f, 150f), Yaw(0f));
            yield return new WaitForSeconds(0.5f);
            horse.ThinkPaused = false;
            DMNoise.Report(Plan(250f, 150f), 30f, null);
            yield return Record("1_charge", 3f);
            horse.ThinkPaused = true;
            horse.ServerPark();

            // Raises the bell and rings it.
            Stand(100f, 0f, 180f);
            butler.ServerPlace(Plan(-420f, 0f), Yaw(0f));
            yield return new WaitForSeconds(0.5f);
            butler.ThinkPaused = false;
            // It walks up as it grows sure: back to where the whole of it is in view.
            yield return new WaitUntil(() => butler.State == DMMonsterState.Chase);
            Stand(400f, 0f, 180f);
            yield return Record("2_bell", 1.6f);
            butler.ThinkPaused = true;

            // Reaches; the doll steps back in time.
            Stand(0f, 0f, 180f);
            butler.ServerPlace(Plan(-90f, 0f), Yaw(0f));
            yield return new WaitForSeconds(0.5f);
            butler.ThinkPaused = false;
            DMDoll.Local.ScriptedInput = new DMDollInput { Move = Vector2.down, Sprint = true };
            yield return Record("3_reach", 1.6f);
            butler.ThinkPaused = true;
            butler.ServerPlace(Plan(-420f, 400f), Yaw(0f));

            // Holds something with ease; it gets stuck, the doll walks off, the thread snaps.
            DMDoll doll = DMDoll.Local;
            doll.ScriptedInput = new DMDollInput();
            Stand(150f, 0f, 180f);
            doll.OwnerSetPitch(0f);
            yield return new WaitForSeconds(0.5f);
            DMValuable item = DMValuable.All.First(v => v.CanExtract && !(v is DMCottonBall) && v.MassKg > 5f && v.MassKg <= doll.Grab.MaxLiftKg);
            Vector3 at = doll.EyePosition + doll.ViewRotation * Vector3.forward * 1.8f;
            item.Body.position = at;
            item.transform.position = at;
            Physics.SyncTransforms();
            doll.Grab.ServerGrab(item, item.GetComponentInChildren<Collider>().ClosestPoint(doll.EyePosition));
            yield return Record("4_thread_easy", 0.6f);
            item.Body.isKinematic = true;
            doll.ScriptedInput = new DMDollInput { Move = Vector2.down };
            yield return Record("5_thread_snaps", 1.6f);
            doll.ScriptedInput = new DMDollInput();
            item.Body.isKinematic = false;
            yield return Moments(doll, item);
            Application.Quit(0);
        }

        /// <summary>A hard drop cracks it, it is handed over, the doll is caught.</summary>
        IEnumerator Moments(DMDoll doll, DMValuable item)
        {
            Stand(150f, 0f, 180f);
            doll.OwnerSetPitch(20f);
            yield return new WaitForSeconds(0.6f);
            item.ServerPlace(Plan(-60f, 0f) + Vector3.up * 1.6f, Quaternion.Euler(0f, 30f, 0f));
            item.Body.linearVelocity = Vector3.down * 8f;
            yield return Record("6_crack", 1.4f);
            yield return new WaitForSeconds(0.5f);
            StartCoroutine(After(0.2f, item.Extract));
            yield return Record("7_delivery", 1.4f);
            StartCoroutine(After(0.2f, () => doll.Down(new DMCaughtCause(DMMonster.All.OfType<DMButler>().First(), doll))));
            yield return Record("8_caught", 1.6f);
        }

        static IEnumerator After(float seconds, System.Action act)
        {
            yield return new WaitForSeconds(seconds);
            act();
        }

        IEnumerator Record(string name, float seconds) => DMFrameRecorder.Record(Path.Combine(folder, name), seconds);
    }
}
