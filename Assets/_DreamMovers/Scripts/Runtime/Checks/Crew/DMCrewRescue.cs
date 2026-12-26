using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>Caught, watching the friends, brought back.</summary>
    public class DMCrewRescue : DMCrewPart
    {
        public DMCrewRescue(DMCrewTest test) : base(test)
        {
        }

        /// <summary>One friend is caught, then all of them: what the last one standing is told. Then they are brought back.</summary>
        public IEnumerator CatchEveryone(ulong victim, int target)
        {
            DMDoll.ForClient(victim).Down(new DMCaughtCause(DMMonster.All[0], DMDoll.ForClient(victim)));
            yield return Expect(() => DMCottonBall.ForClient(victim) != null && DMDoll.All.Count == Crew - 1, 5f, "caught_friend_is_a_cotton_ball");
            yield return new WaitForSeconds(1f);
            yield return Snap("07_friend_caught");
            yield return new WaitForSeconds(2f);
            Check(IsPlaying && Target == target, "caught_friend_still_counts", $"target {Target}");
            // Where they stand they would lie on the music box and be up again at once.
            DMExtractionZone.Instance.enabled = false;
            foreach (DMDoll friend in DMDoll.All.Where(d => !d.IsOwner).ToList())
            {
                friend.Down();
            }
            yield return Expect(() => DMCottonBall.Balls.Count == Crew - 1, 5f, "every_friend_is_caught");
            for (int i = 0; i < DMCottonBall.Balls.Count; i++)
            {
                Put(DMCottonBall.Balls[i], DMDoll.Local.EyePosition + DMDoll.Local.transform.forward * (4f + i) + DMDoll.Local.transform.right * (i - 1f));
            }
            yield return Expect(() => DMRescueMarks.Instance.ShownCount == Crew - 1 && DMPrompts.Instance.WordsAt("headline") == "혼자 남았다!", 3f, "last_one_standing_is_told", () => $"{DMRescueMarks.Instance.ShownCount} marks");
            yield return new WaitForSeconds(0.5f);
            yield return Snap("07b_last_one_standing");
            DMExtractionZone.Instance.enabled = true;
            yield return BringBack();
            yield return Expect(() => DMDoll.ForClient(victim) != null && DMCottonBall.Balls.Count == 0, 10f, "caught_friend_is_back");
        }

        /// <summary>The host does an emote, is caught, looks out of every friend's eyes in turn and goes home. The others check what they see of it (<see cref="DMCrewClient"/>).</summary>
        public IEnumerator WatchFriends()
        {
            StepAway();
            yield return new WaitForSeconds(0.5f);
            Check(DMDoll.Local.Emote.Play(DMDoll.Local.Emote.Set.emotes.FindIndex(e => e != null && e.loops)), "host_does_an_emote");
            yield return new WaitForSeconds(2f);
            DMSpectator spectator = DMViewCamera.Instance.Spectator;
            DMDoll.Local.Down(new DMCaughtCause(DMMonster.All[0], DMDoll.Local));
            yield return Expect(() => spectator.HasFriends, 5f, "caught_host_can_watch");
            var seen = new HashSet<ulong>();
            for (int i = 1; i < Crew; i++)
            {
                spectator.Turn(1);
                yield return new WaitForSeconds(0.7f);
                DMDoll friend = spectator.Watched;
                float away = friend != null ? Vector3.Distance(friend.EyePosition, DMViewCamera.Instance.transform.position) : -1f;
                Check(friend != null && seen.Add(friend.OwnerClientId) && away < 0.1f, "looks_out_of_a_friends_eyes", $"{away:0.00} m off");
                yield return Snap($"14_friends_screen_{i}");
            }
            spectator.GoHome();
            yield return new WaitForSeconds(0.5f);
            Check(DMViewCamera.Instance.FollowedBall != null, "back_at_the_own_ball");
            Check(DMQuickTalk.Instance.Say(0) && !DMQuickTalk.Instance.Say(1), "caught_host_says_something_once");
            yield return Expect(() => DMQuickTalk.Instance.Said.Count == 1, 3f, "and_reads_it");
            yield return Snap("15_own_place");
            yield return BringBack();
            yield return Expect(() => DMDoll.Local != null && spectator.Watched == null, 10f, "host_is_back");
        }
    }
}
