using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>One is sent away; the rest leave together.</summary>
    public class DMCrewLeaving : DMCrewPart
    {
        public DMCrewLeaving(DMCrewTest test) : base(test)
        {
        }

        public IEnumerator SendAwayHolding(ulong leaver, int targetBefore)
        {
            Transform hall = DMGameMode.Instance.Generator.transform;
            DMDoll doll = DMDoll.ForClient(leaver);
            doll.ServerTeleport(hall.TransformPoint(new Vector3(0f, 0.05f, 0.2f)), hall.eulerAngles.y);
            DMValuable item = DMValuable.All.Where(v => v.CanExtract && !(v is DMCottonBall) && v.MassKg <= 5f).OrderBy(v => v.CurrentValue).First();
            Put(item, hall.TransformPoint(new Vector3(0f, 0.8f, 1.6f)));
            yield return new WaitForSeconds(1f);
            Check(doll.Grab.ServerGrab(item, item.GetComponentInChildren<Collider>().ClosestPoint(doll.EyePosition)) && item.NumHolders == 1, "friend_holds_an_antique", item.DisplayName);
            yield return new WaitForSeconds(1f);
            Check(DMDoorkeeper.Kick(leaver), "friend_is_sent_away");
            yield return Expect(() => DMDoll.All.Count == Crew - 1 && State.Players.Count == Crew - 1, 10f, "friend_is_gone", () => $"{DMDoll.All.Count} dolls, {State.Players.Count} players");
            yield return new WaitForSeconds(1f);
            Check(item != null && item.IsSpawned && item.NumHolders == 0, "antique_is_let_go");
            Check(DMCottonBall.ForClient(leaver) == null, "nothing_left_of_the_friend");
            Check(Target == Promised(Crew - 1) && Target <= targetBefore, "target_fits_one_less", $"{targetBefore} -> {Target}");
        }

        public IEnumerator LeaveTogether()
        {
            Vector3 middle = DMEscapePoint.Instance.transform.position - Vector3.up * 0.9f;
            yield return Expect(() => State.EscapeNeeded == Crew - 1 && State.EscapeInside == 0, 5f, "waits_for_all_of_them", () => $"{State.EscapeInside} of {State.EscapeNeeded}");
            // The host's own doll last: it takes the pictures.
            List<DMDoll> dolls = DMDoll.All.OrderBy(d => d.IsOwner).ToList();
            for (int i = 0; i < dolls.Count; i++)
            {
                dolls[i].ServerTeleport(middle + new Vector3(-0.8f + 0.8f * i, 0f, 0f), 0f);
                if (i < dolls.Count - 1)
                {
                    int inside = i + 1;
                    yield return Expect(() => State.EscapeInside == inside, 5f, "counts_" + inside, () => $"{State.EscapeInside} of {State.EscapeNeeded}");
                    yield return new WaitForSeconds(1.5f);
                    Check(IsPlaying, "round_waits_with_" + inside);
                    if (inside == dolls.Count - 1)
                    {
                        yield return Shoot("04_last_one_out");
                    }
                }
            }
            yield return Expect(() => State.RoundState == DMRoundState.Success, 5f, "leaving_together_wins", () => State.RoundState.ToString());
            yield return new WaitForSeconds(0.5f);
            Check(DMResultView.IsShowing, "result_shows");
            CheckTitles(Crew - 1);
            yield return new WaitForSeconds(2.5f);
            yield return Snap("09_result");
        }
    }
}
