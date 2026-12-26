using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>Everything on the list of the dream until the way out opens.</summary>
    public class DMCrewTasks : DMCrewPart
    {
        public DMCrewTasks(DMCrewTest test) : base(test)
        {
        }

        public IEnumerator Deliver()
        {
            int delivered = 0;
            DMStainField stains = DMStainField.Instance;
            for (int i = 0; stains != null && i < stains.Count; i++)
            {
                stains.ServerScrub(i, float.MaxValue, DMCleaningToolKind.Mop);
            }
            yield return DriveOff();
            yield return Purify();
            while (IsPlaying && !State.EscapeOpen)
            {
                DMValuable item = DMValuable.All.FirstOrDefault(v => State.Wants(v) && v.CanExtract && !v.IsExtracted);
                if (item == null)
                {
                    break;
                }
                int before = State.CollectedValue;
                Put(item, DMExtractionZone.Instance.transform.position);
                float until = Time.time + 3f;
                while (State.CollectedValue == before && Time.time < until)
                {
                    yield return null;
                }
                delivered++;
                yield return new WaitForSeconds(0.6f);
            }
            Check(IsPlaying && State.EscapeOpen, "way_out_opens", $"{delivered} antiques, worth {State.CollectedValue}, {Tasks()}, {Time.timeSinceLevelLoad:0} s in the dream");
        }

        /// <summary>When the list asks for it: a friend goes for the first monster with the needle, the host shoots the second.</summary>
        IEnumerator DriveOff()
        {
            if (!State.TryGetObjective(DMObjectiveKind.Defeat, out DMObjectiveProgress line))
            {
                yield break;
            }
            List<DMWeapon> weapons = DMValuable.All.OfType<DMWeapon>().ToList();
            Check(weapons.Count == 3, "weapons_beside_the_starts", $"{weapons.Count} for {Crew}");
            DMDoll friend = DMDoll.All.First(d => !d.IsOwner);
            DMMonster[] monsters = DMMonster.All.Where(m => m.Health != null && !m.Health.IsDefeated).Take(line.Target).ToArray();
            for (int i = 0; i < monsters.Length; i++)
            {
                DMDoll fighter = i == 0 ? friend : DMDoll.Local;
                DMWeapon weapon = weapons.First(w => w is DMRangedWeapon == i > 0);
                yield return DMFightCheck.StandBefore(fighter, monsters[i], i == 0 ? 1.4f : 3f);
                if (i == 0)
                {
                    // Watched from a few steps further back.
                    yield return DMFightCheck.StandBefore(DMDoll.Local, monsters[i], 3f);
                }
                Check(DMFightCheck.Take(fighter, weapon), "takes_" + weapon.Data.name);
                yield return new WaitForSeconds(0.5f);
                fighter.Grab.ServerUseTool(DMFightCheck.AimAt(fighter, monsters[i]));
                yield return new WaitForSeconds(0.15f);
                yield return Snap($"11_fight_{i}");
                yield return DMFightCheck.StrikeUntilGone(fighter, monsters[i]);
                yield return Snap($"12_gone_{i}");
                Check(monsters[i].Health.IsDefeated, "drives_off_" + monsters[i].name, $"{monsters[i].Health.Left} of {monsters[i].Health.Max} left");
                if (i > 0)
                {
                    fighter.Grab.ServerDropHeld();
                }
            }
            // A friend draws and shoots with their own button, from their own machine.
            Check(DMFightCheck.Take(friend, weapons.First(w => w is DMRangedWeapon)), "friend_takes_the_slingshot");
            int shots = State.ShotsLeft;
            yield return Expect(() => State.ShotsLeft == shots - 1, 8f, "friend_shoots", () => $"{State.ShotsLeft} of {shots} left");
            yield return new WaitForSeconds(0.1f);
            Check(Object.FindObjectsByType<DMWeaponShot>(FindObjectsSortMode.None).Length > 0, "their_button_flies_here");
            yield return Pockets(friend);
            StepAway();
            yield return new WaitForSeconds(1f);
        }

        /// <summary>One frightened antique breaks: stains, and it is back elsewhere. Then all of them are calmed, a friend and the host together.</summary>
        IEnumerator Purify()
        {
            if (!State.TryGetObjective(DMObjectiveKind.Purify, out DMObjectiveProgress line))
            {
                yield break;
            }
            List<DMPurifier> boxes = DMValuable.All.OfType<DMPurifier>().ToList();
            // One who left asks for less, but what lies in the dream stays.
            int frightened = DMFear.Scared.Count;
            Check(boxes.Count == 2 && frightened >= line.Target, "frightened_antiques", $"{frightened}, {line.Target} to calm, {boxes.Count} boxes for {Crew}");
            DMFear first = DMFear.Scared[0];
            int stains = DMStainField.Instance.Count;
            var breakable = first.GetComponent<DMBreakable>();
            yield return new WaitForSeconds(1f);
            for (int i = breakable.MaxCracks; i > 0 && first.IsSpawned; i--)
            {
                breakable.ServerCrack(10f);
            }
            Check(DMFear.Scared.Count == frightened - 1 && DMStainField.Instance.Count > stains, "fear_leaves_stains", $"{DMStainField.Instance.Count - stains} more");
            yield return Expect(() => DMFear.Scared.Count == frightened, 15f, "it_is_back", () => $"{DMFear.Scared.Count} of {frightened}");
            DMDoll friend = DMDoll.All.First(d => !d.IsOwner);
            var dolls = new[] { friend, DMDoll.Local };
            Transform hall = DMGameMode.Instance.Generator.transform;
            for (int i = 0; i < 2; i++)
            {
                dolls[i].ServerTeleport(hall.TransformPoint(new Vector3(-0.6f + i * 1.2f, 0.05f, 0.2f)), hall.eulerAngles.y + 25f - i * 50f);
                yield return new WaitForSeconds(0.5f);
                boxes[i].ServerPlace(dolls[i].EyePosition + dolls[i].ViewRotation * Vector3.forward * 0.6f, dolls[i].ViewRotation);
                Check(dolls[i].Grab.ServerGrab(boxes[i], boxes[i].transform.position), "takes_a_lullaby_box");
                boxes[i].ServerHold(true);
            }
            while (DMFear.Scared.Count > 0)
            {
                DMFear fear = DMFear.Scared[0];
                fear.Item.Body.isKinematic = true;
                fear.Item.ServerPlace(friend.EyePosition + hall.forward * 1.3f + hall.right * 0.6f, Quaternion.identity);
                float until = Time.time + 12f;
                yield return new WaitForSeconds(2f);
                yield return Snap("13_soothing");
                while (fear.IsScared && Time.time < until)
                {
                    yield return null;
                }
                Check(!fear.IsScared, "purified", $"{fear.Item.DisplayName}, {until - Time.time:0.0} s to spare");
                fear.Item.Body.isKinematic = false;
                if (fear.IsScared)
                {
                    yield break;
                }
            }
            foreach (DMDoll doll in dolls)
            {
                doll.Grab.ServerDropHeld();
            }
            yield return new WaitForSeconds(0.5f);
        }

        /// <summary>A friend's tool goes away and a small antique beside it; then all of it on the floor again.</summary>
        IEnumerator Pockets(DMDoll friend)
        {
            DMValuable tool = friend.Grab.HeldValuable;
            DMValuable small = DMValuable.All.First(v => !(v is IDMHandTool) && !v.IsPocketed && v.NumHolders == 0 && friend.Pocket.Settings.Fits(v));
            Put(small, friend.EyePosition + friend.ViewRotation * Vector3.forward);
            Check(friend.Pocket.ServerStore(small, small.GetComponentInChildren<Collider>().ClosestPoint(friend.EyePosition)), "friend_pockets", small.DisplayName);
            friend.Pocket.ServerPutAway();
            Check(tool.IsPocketed && small.IsPocketed && friend.Grab.HeldValuable == null, "friend_has_free_hands");
            // Long enough for the others to look (see WatchPockets).
            yield return new WaitForSeconds(1.5f);
            friend.Pocket.ServerEmpty();
            yield return new WaitForSeconds(0.5f);
            Check(!tool.IsPocketed && !small.IsPocketed && !tool.Body.isKinematic, "friend_empties_the_pocket");
        }
    }
}
