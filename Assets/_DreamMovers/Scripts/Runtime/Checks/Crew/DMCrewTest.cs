using System.Collections;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// -dmcrew=N on one host (-dmhost) and N - 1 clients (-dmclient), dev builds and the editor only: a full room plays one
    /// dream to the end. Everyone walks about with the monsters awake; one is caught and brought back; one is sent away
    /// while holding an antique; the rest deliver until the way out opens, and only when all of them stand there the round
    /// is won and they go back to the workshop. Every side logs "[DMCrew] PASS/FAIL" lines and its frame times, then
    /// quits (exit code 1 on any failure). -dmnetshots=FOLDER on a side with a window: pictures of the crew.
    /// -dmcrewquest=NAME on the host: this quest (DMQuest_ShallowSleep) and not the quiet manor.
    /// The parts: <see cref="DMCrewGathering"/>, <see cref="DMCrewHost"/>, <see cref="DMCrewClient"/>.
    /// </summary>
    public class DMCrewTest : MonoBehaviour
    {
        /// <summary>How many play, the host too.</summary>
        public int Crew { get; private set; }
        public int Failures { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartIfAsked()
        {
            if (DMArgs.TryGet("dmcrew=", out string text) && int.TryParse(text, out int size) && size >= 3)
            {
                // Never the player's own settings or save.
                DMSettings.PathOverride = System.IO.Path.Combine(Application.temporaryCachePath, $"settings_crew_{System.Guid.NewGuid():N}.json");
                DMSettings.Reload();
                // Nothing lies in a dream or the carriage by chance.
                DMCosmeticExchange.Luck = 0f;
                Application.runInBackground = true;
                var test = new GameObject("DM Crew Test").AddComponent<DMCrewTest>();
                test.Crew = size;
                DontDestroyOnLoad(test.gameObject);
            }
        }

        public void Check(bool passed, string name, string detail = "")
        {
            Failures += passed ? 0 : 1;
            Debug.Log($"[DMCrew] {(passed ? "PASS" : "FAIL")} {name}{(string.IsNullOrEmpty(detail) ? "" : ": " + detail)}");
        }

        /// <summary>Waits for it, then checks it.</summary>
        public IEnumerator Expect(System.Func<bool> condition, float seconds, string name, System.Func<string> detail = null)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (!condition() && Time.realtimeSinceStartup < until)
            {
                yield return null;
            }
            Check(condition(), name, detail?.Invoke());
        }

        IEnumerator Start()
        {
            yield return new WaitUntil(() => NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening);
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            bool host = NetworkManager.Singleton.IsServer;
            var gathering = new DMCrewGathering(this);
            yield return gathering.Gather(host);
            if (Failures == 0)
            {
                yield return gathering.WalkAbout();
                yield return host ? new DMCrewHost(this).Play() : new DMCrewClient(this).Play();
            }
            if (host && NetworkManager.Singleton != null)
            {
                DMSession.Leave();
                yield return Expect(() => !DMSession.IsClosing && NetworkManager.Singleton == null, 10f, "host_closed_room");
            }
            Debug.Log($"[DMCrew] {(Failures == 0 ? "ALL PASSED" : "FAILED")}, {Failures} failure(s)");
            yield return new WaitForSeconds(1f);
            Application.Quit(Failures == 0 ? 0 : 1);
        }
    }
}
