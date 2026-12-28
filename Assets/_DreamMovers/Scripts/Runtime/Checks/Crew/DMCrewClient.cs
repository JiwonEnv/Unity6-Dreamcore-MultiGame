using System.Collections;
using System.Linq;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>Everyone but the host: they only look, and each checks what fits.</summary>
    public class DMCrewClient : DMCrewPart
    {
        public DMCrewClient(DMCrewTest test) : base(test)
        {
        }

        public IEnumerator Play()
        {
            // Sent away, or part of the crew to the end: each hears what fits.
            bool won = false;
            bool openSeen = false;
            int monstersAsked = 0;
            int monstersGone = 0;
            bool shot = false;
            int hidden = 0;
            int fears = 0;
            bool allCalm = true;
            bool askedToPurify = false;
            bool backAgain = false;
            bool emoteSeen = false;
            bool heardHost = false;
            bool caughtOnce = false;
            float until = Time.realtimeSinceStartup + 180f;
            while (DMSession.LastLeaveReason == null && Time.realtimeSinceStartup < until)
            {
                won |= State != null && State.RoundState == DMRoundState.Success;
                openSeen |= State != null && State.EscapeOpen;
                if (IsPlaying && State.TryGetObjective(DMObjectiveKind.Defeat, out DMObjectiveProgress line))
                {
                    monstersAsked = line.Target;
                    monstersGone = DMMonster.All.Count(m => m.Health.IsDefeated);
                }
                DMDoll host = DMDoll.ForClient(NetworkManager.ServerClientId);
                heardHost |= DMQuickTalk.Instance != null && DMQuickTalk.Instance.Said.Any(s => s.Who == NetworkManager.ServerClientId && s.Words == DMQuickTalk.Instance.Set.At(0));
                emoteSeen |= host != null && host.Emote.Current != null;
                if (!caughtOnce && DMViewCamera.Instance != null && DMViewCamera.Instance.FollowedBall != null)
                {
                    caughtOnce = true;
                    yield return WatchAndReturn();
                }
                fears = Mathf.Max(fears, DMFear.Scared.Count);
                askedToPurify |= IsPlaying && State.TryGetObjective(DMObjectiveKind.Purify, out _);
                if (IsPlaying)
                {
                    allCalm = DMFear.Scared.Count == 0;
                }
                // In a friend's pocket: seen by nobody, in the way of nobody.
                int inside = DMValuable.All.Count(v => v.IsPocketed && !v.GetComponentsInChildren<Renderer>().Any(r => r.enabled) && !v.GetComponentsInChildren<Collider>().Any(c => c.enabled));
                backAgain |= hidden >= 2 && inside == 0 && DMValuable.All.All(v => !v.IsPocketed);
                hidden = Mathf.Max(hidden, inside);
                if (won && InOpenWorkshop)
                {
                    break;
                }
                if (!shot && DMDoll.Local != null && DMDoll.Local.Grab.HeldTool is DMRangedWeapon weapon)
                {
                    shot = true;
                    yield return ShootOnce(weapon);
                }
                yield return null;
            }
            if (DMSession.LastLeaveReason != null)
            {
                Check(DMSession.LastLeaveReason == DMConnectionMessages.Kicked, "told_it_was_sent_away", DMSession.LastLeaveReason);
                yield break;
            }
            Check(emoteSeen, "saw_the_hosts_emote");
            Check(heardHost, "read_what_the_caught_host_said");
            Check(DMHudMoments.SawDelivery, "read_about_the_deliveries");
            // Only a quest with monsters to drive off shows it. The needle from the fight may be in there, too.
            Check(monstersAsked == 0 || (hidden >= 2 && backAgain), "saw_the_pocket", $"{hidden} hidden, back {backAgain}");
            // One swing may drive off two that stand together.
            Check(monstersGone >= monstersAsked, "saw_the_monsters_go", $"{monstersGone} of {monstersAsked}");
            Check(!askedToPurify || (fears > 0 && allCalm), "saw_the_fear_go", $"{fears} frightened");
            Check(openSeen && won, "saw_the_way_out_and_the_win", $"open {openSeen}, won {won}");
            yield return Expect(() => InOpenWorkshop && DMDoll.All.Count == Crew - 1 && State.Players.Count == Crew - 1, 30f, "back_in_workshop", () => $"{DMDoll.All.Count} dolls");
            Check(DMWorkshop.Instance.LastRound.IsSet && DMWorkshop.Instance.LastRound.Success, "sees_the_settlement", $"money {DMWorkshop.Instance.Money}");
            CheckTitles(Crew - 1);
            int known = DMAntiqueBook.CountKnown(DMAntiqueBook.All(DMWorkshop.Instance.Rules));
            yield return Expect(() => Object.FindAnyObjectByType<DMPatchworkWall>() is DMPatchworkWall wall && DMWorkshop.Instance != null && wall.ShownCount == DMWorkshop.Instance.Patches.Count && wall.ShownCount > 0, 15f, "sees_the_new_patch",
                () => DMWorkshop.Instance != null ? $"{DMWorkshop.Instance.Patches.Count} patches" : "the room has closed");
            if (DMWorkshop.Instance == null)
            {
                yield break;
            }
            Check(DMWorkshop.Instance.LastRound.LootCount == 0 || known > 0, "wrote_in_the_antique_book", $"{known} kinds");
            Check(monstersAsked == 0 || DMMonsterBook.MetCount > 0, "wrote_in_the_monster_notebook", $"{DMMonsterBook.MetCount} met");
            yield return Expect(() => DMSession.LastLeaveReason != null, 30f, "told_the_room_closed", () => DMSession.LastLeaveReason);
        }

        /// <summary>With the button: drawn all the way and let go. The own shot is there at once, and only once when the server's word comes.</summary>
        IEnumerator ShootOnce(DMRangedWeapon weapon)
        {
            DMDoll doll = DMDoll.Local;
            doll.ScriptedInput = new DMDollInput { GrabPressed = true };
            yield return null;
            doll.ScriptedInput = new DMDollInput();
            yield return new WaitForSeconds(((DMRangedWeaponData)weapon.Data).drawSeconds + 0.1f);
            Check(weapon.Draw >= 1f, "own_slingshot_is_drawn", $"{weapon.Draw:0.00}");
            yield return Snap("13_client_draws");
            int flying = Object.FindObjectsByType<DMWeaponShot>(FindObjectsSortMode.None).Length;
            doll.ScriptedInput = new DMDollInput { GrabReleased = true };
            yield return null;
            doll.ScriptedInput = new DMDollInput();
            yield return null;
            Check(Object.FindObjectsByType<DMWeaponShot>(FindObjectsSortMode.None).Length == flying + 1, "own_shot_at_once");
            yield return new WaitForSeconds(0.5f);
            Check(Object.FindObjectsByType<DMWeaponShot>(FindObjectsSortMode.None).Length == flying + 1, "own_shot_only_once");
            doll.ScriptedInput = null;
        }

        /// <summary>Caught: the first friend's screen, then home, before anyone comes to help.</summary>
        IEnumerator WatchAndReturn()
        {
            DMSpectator spectator = DMViewCamera.Instance.Spectator;
            spectator.Turn(1);
            yield return new WaitForSeconds(0.6f);
            if (spectator.Watched == null)
            {
                // Brought back, or that friend was caught meanwhile.
                yield break;
            }
            float away = Vector3.Distance(spectator.Watched.EyePosition, DMViewCamera.Instance.transform.position);
            Check(away < 0.3f, "looks_out_of_a_friends_eyes", $"{away:0.00} m off");
            spectator.GoHome();
            yield return new WaitForSeconds(0.2f);
            Check(DMViewCamera.Instance.FollowedBall != null || DMDoll.Local != null, "back_at_the_own_ball");
        }
    }
}
