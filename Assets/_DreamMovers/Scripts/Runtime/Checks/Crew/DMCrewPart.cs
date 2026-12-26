using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>One part of what a full room goes through (<see cref="DMCrewTest"/>), with what the parts share.</summary>
    public abstract class DMCrewPart
    {
        protected DMCrewPart(DMCrewTest test) => Test = test;

        protected DMCrewTest Test { get; }
        protected int Crew => Test.Crew;

        protected void Check(bool passed, string name, string detail = "") => Test.Check(passed, name, detail);

        protected IEnumerator Expect(System.Func<bool> condition, float seconds, string name, System.Func<string> detail = null) => Test.Expect(condition, seconds, name, detail);

        protected static NetworkManager Net => NetworkManager.Singleton;

        protected static DMGameState State => DMGameState.Instance;

        protected static bool IsPlaying => State != null && State.RoundState == DMRoundState.Playing;

        protected static bool InOpenWorkshop => DMRoomFlow.InWorkshop && DMWorkshop.Instance != null && DMWorkshop.Instance.IsOpen && DMDoll.Local != null;

        /// <summary>All the antiques asked for.</summary>
        protected static int Target => Lines().Where(line => line.Kind == DMObjectiveKind.Carry).Sum(line => line.Target);

        protected static int Promised(int players) =>
            DMWorkshop.Instance.ActiveQuest.DrawTasks(DMWorkshop.Instance.ActiveSeed).Where(task => task.Item != null).Sum(task => task.AmountFor(players));

        protected static string Tasks() => string.Join(", ", Lines().Select(line => line.Label));

        protected static IEnumerable<DMObjectiveProgress> Lines()
        {
            for (int i = 0; i < State.Objectives.Count; i++)
            {
                yield return State.Objectives[i];
            }
        }

        /// <summary>Steps back and looks at the friends, all of them in the picture.</summary>
        protected static IEnumerator Shoot(string name)
        {
            List<Vector3> friends = DMDoll.All.Where(d => !d.IsOwner).Select(d => d.transform.position).ToList();
            if (DMDoll.Local == null || friends.Count == 0)
            {
                yield break;
            }
            Vector3 to = friends.Aggregate((a, b) => a + b) / friends.Count - DMDoll.Local.transform.position;
            DMDoll.Local.OwnerTeleport(DMDoll.Local.transform.position, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
            DMDoll.Local.OwnerSetPitch(5f);
            yield return new WaitForSeconds(0.5f);
            yield return Snap(name);
        }

        /// <summary>The picture as it is.</summary>
        protected static IEnumerator Snap(string name)
        {
            if (!DMArgs.TryGet("dmnetshots=", out string folder))
            {
                yield break;
            }
            System.IO.Directory.CreateDirectory(folder);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder, name + ".png"));
            yield return new WaitForSeconds(0.3f);
        }

        protected static void Put(DMValuable item, Vector3 place)
        {
            item.Body.linearVelocity = Vector3.zero;
            item.Body.angularVelocity = Vector3.zero;
            item.Body.position = place;
            item.transform.position = place;
            Physics.SyncTransforms();
        }

        /// <summary>Everyone out of the way out, into the hall.</summary>
        protected static void StepAway()
        {
            Transform hall = DMGameMode.Instance.Generator.transform;
            int spot = 0;
            foreach (DMDoll doll in DMDoll.All.ToList())
            {
                doll.ServerTeleport(hall.TransformPoint(new Vector3(-1.2f + 1.2f * spot++, 0.05f, 2.5f)), hall.eulerAngles.y);
            }
        }

        /// <summary>Every cotton ball onto the music box.</summary>
        protected IEnumerator BringBack()
        {
            foreach (DMCottonBall ball in DMCottonBall.Balls.ToList())
            {
                Put(ball, DMExtractionZone.Instance.transform.position);
                yield return new WaitForSeconds(1f);
            }
        }

        protected void CheckTitles(int people)
        {
            var titles = State.GetComponent<DMTitles>();
            var had = new HashSet<DMTitle>();
            for (int i = 0; i < State.Players.Count; i++)
            {
                if (titles.TryGet(State.Players[i].ClientId, out DMTitle title, out _))
                {
                    had.Add(title);
                }
            }
            Check(titles.Count == people && had.Count == people, "a_title_for_everyone", string.Join(", ", had.Select(title => title.displayName)));
        }
    }
}
