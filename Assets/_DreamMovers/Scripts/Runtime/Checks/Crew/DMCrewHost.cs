using System.Collections;
using System.Linq;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>What the host does to the others and checks, in order.</summary>
    public class DMCrewHost : DMCrewPart
    {
        public DMCrewHost(DMCrewTest test) : base(test)
        {
        }

        public IEnumerator Play()
        {
            var rescue = new DMCrewRescue(Test);
            var looks = new DMCrewLooks(Test);
            var tasks = new DMCrewTasks(Test);
            var leaving = new DMCrewLeaving(Test);
            foreach (DMMonster monster in DMMonster.All)
            {
                monster.ThinkPaused = true;
            }
            // The others stop walking a moment later; whoever the monsters got is brought back first.
            yield return new WaitForSeconds(3f);
            Debug.Log($"[DMCrew] caught while walking: {DMCottonBall.Balls.Count}");
            yield return BringBack();
            yield return Expect(() => DMDoll.All.Count == Crew, 10f, "everyone_up", () => $"{DMDoll.All.Count} dolls");
            if (Test.Failures > 0)
            {
                yield break;
            }

            ulong[] friends = Net.ConnectedClientsIds.Where(id => id != NetworkManager.ServerClientId).ToArray();
            ulong victim = friends[friends.Length - 1];
            int target = Target;
            yield return rescue.CatchEveryone(victim, target);
            yield return rescue.WatchFriends();
            yield return leaving.SendAwayHolding(friends[0], target);
            // Whoever was brought back still stands where they leave: with everyone there it would be over at once.
            StepAway();
            yield return new WaitForSeconds(1f);
            yield return looks.LookAtNames();
            yield return looks.HandOverByHand();
            yield return tasks.Deliver();
            if (Test.Failures == 0)
            {
                yield return leaving.LeaveTogether();
            }
            if (Test.Failures > 0)
            {
                yield break;
            }

            yield return Expect(() => InOpenWorkshop && DMWaitingRoom.Instance.CanStart && DMDoll.All.Count == Crew - 1, 60f, "back_in_workshop", () => $"{DMDoll.All.Count} dolls");
            // The others watch the new patch being sewn before the room closes.
            DMPatchworkSettings quilt = DMWorkshop.Instance.Rules.Quilt;
            yield return new WaitForSeconds(3f + (quilt != null ? quilt.waitSeconds + quilt.sewSeconds : 0f));
        }
    }
}
