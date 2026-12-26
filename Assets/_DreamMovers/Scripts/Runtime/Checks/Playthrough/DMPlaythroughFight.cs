using System.Collections;
using System.Linq;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>The tasks with a tool: monsters driven off, frightened antiques calmed, and what the pocket does with it all.</summary>
    public class DMPlaythroughFight : DMPlaythroughPart
    {
        public DMPlaythroughFight(DMPlaythrough playthrough) : base(playthrough)
        {
        }

        /// <summary>The weapon taken and swung with the buttons, the blows that follow on the server.</summary>
        public IEnumerator DriveOff()
        {
            DMDoll doll = DMDoll.Local;
            Check(State.TryGetObjective(DMObjectiveKind.Defeat, out DMObjectiveProgress line), "a_monster_to_drive_off");
            Transform start = DMGameMode.Instance.Generator.transform;
            doll.OwnerTeleport(start.TransformPoint(new Vector3(-1.6f, 0.05f, -0.9f)), start.eulerAngles.y - 90f);
            doll.OwnerSetPitch(30f);
            yield return new WaitForSeconds(0.5f);
            yield return Capture("weapons");
            for (int i = 0; i < DMMonster.All.Count && i < 2; i++)
            {
                DMMonster monster = DMMonster.All[i];
                bool ranged = i > 0;
                DMWeapon weapon = DMValuable.All.OfType<DMWeapon>().First(w => w is DMRangedWeapon == ranged);
                yield return DMFightCheck.StandBefore(doll, monster, ranged ? 5f : 1.6f);
                weapon.transform.SetPositionAndRotation(doll.EyePosition + doll.ViewRotation * Vector3.forward * 0.7f, doll.ViewRotation);
                weapon.Body.position = weapon.transform.position;
                Physics.SyncTransforms();
                // The second one with the needle in the hand: its button would swing that, the pocket's key takes the new one.
                doll.ScriptedInput = ranged ? new DMDollInput { Interact = true } : new DMDollInput { GrabPressed = true };
                yield return null;
                doll.ScriptedInput = new DMDollInput { GrabReleased = !ranged };
                yield return null;
                doll.ScriptedInput = new DMDollInput();
                yield return new WaitForSeconds(0.4f);
                Check(doll.Grab.HeldValuable == weapon, "weapon_in_hand", weapon.DisplayName);
                yield return Capture($"weapon_{i}");
                doll.ScriptedInput = new DMDollInput { GrabPressed = true };
                yield return null;
                doll.ScriptedInput = new DMDollInput();
                // In the middle of the swing, right across the crosshair.
                yield return new WaitForSeconds(weapon.Data is DMMeleeWeaponData needle ? needle.windupSeconds + needle.swingSeconds * 0.45f : 0.1f);
                yield return Capture($"strike_{i}");
                if (ranged)
                {
                    yield return DrawAndShoot(doll);
                }
                yield return new WaitForSeconds(DMFightCheck.SecondsToLand(weapon));
                Check(monster.Health.Left < monster.Health.Max, "blow_lands", $"{monster.name} {monster.Health.Left} of {monster.Health.Max}");
                yield return new WaitForSeconds(weapon.Data.cooldown);
                yield return DMFightCheck.StrikeUntilGone(doll, monster);
                yield return Capture($"gone_{i}");
                Check(monster.Health.IsDefeated, "monster_gone", monster.name);
                if (ranged)
                {
                    yield return RunOut(doll);
                }
                if (ranged)
                {
                    yield return FillPocket(doll);
                }
            }
            Check(State.TryGetObjective(DMObjectiveKind.Defeat, out line) && line.IsComplete, "monster_task_done", line.Label.ToString());
        }

        /// <summary>Both weapons are in the pocket by now: two small antiques beside them, then the slingshot on the floor.</summary>
        IEnumerator FillPocket(DMDoll doll)
        {
            DMValuable[] small = DMValuable.All.Where(v => !(v is IDMHandTool) && !v.IsPocketed && !State.Wants(v) && doll.Pocket.Settings.Fits(v)).Take(2).ToArray();
            for (int i = 0; i < small.Length; i++)
            {
                yield return TakeInHall(small[i], 0.6f, false);
                yield return Capture($"small_antique_{i}");
                yield return Tap(new DMDollInput { Interact = true });
                Check(small[i].IsPocketed && doll.Pocket.SlotOf(small[i]) == 2 + i, "into_the_pocket", small[i].DisplayName);
            }
            yield return Capture("pocket_full");
            yield return Tap(new DMDollInput { Pocket = 3 });
            Check(doll.Pocket.InHand == small[0], "small_antique_in_hand");
            yield return Capture("pocket_antique");
            yield return Tap(new DMDollInput { Pocket = 1 });
            Check(doll.Grab.HeldTool is DMMeleeWeapon, "needle_by_its_key");
            yield return Capture("pocket_needle");
            yield return OtherScreens();
            yield return Tap(new DMDollInput { Drop = true });
            Check(doll.Grab.HeldValuable == null && doll.Pocket.Item(0) == null, "weapon_put_down");
        }

        /// <summary>The lullaby box taken and played with the button: at nothing, at the frightened antique, stopped too early, then to the end.</summary>
        public IEnumerator Purify()
        {
            DMDoll doll = DMDoll.Local;
            Check(State.TryGetObjective(DMObjectiveKind.Purify, out DMObjectiveProgress line) && DMFear.Scared.Count == line.Target, "something_is_frightened", line.Label);
            DMPurifier box = DMValuable.All.OfType<DMPurifier>().First();
            yield return Tap(new DMDollInput { Pocket = 1 });
            while (DMFear.Scared.Count > 0)
            {
                DMFear fear = DMFear.Scared[0];
                yield return TakeInHall(fear.Item, 0.4f, false);
                yield return Capture("frightened");
                if (doll.Grab.HeldTool == null)
                {
                    box.ServerPlace(doll.EyePosition + doll.ViewRotation * Vector3.forward * 0.7f, doll.ViewRotation);
                    yield return Tap(new DMDollInput { Interact = true });
                    Check(ReferenceEquals(doll.Grab.HeldTool, box), "lullaby_box_in_hand", box.DisplayName);
                }
                doll.ScriptedInput = new DMDollInput { GrabPressed = true };
                yield return null;
                doll.ScriptedInput = new DMDollInput();
                yield return new WaitForSeconds(3f);
                yield return Capture("soothing");
                doll.ScriptedInput = new DMDollInput { GrabReleased = true };
                yield return null;
                float reached = fear.Calm;
                yield return new WaitForSeconds(fear.Settings.holdSeconds + 2f);
                Check(fear.Calm < reached && fear.Calm > 0f, "calm_slips_away", $"{reached:P0} to {fear.Calm:P0}");
                doll.ScriptedInput = new DMDollInput { GrabPressed = true };
                yield return null;
                doll.ScriptedInput = new DMDollInput();
                DMValuable item = fear.Item;
                yield return WaitFor(() => !item.IsScared, 12f);
                yield return Capture("purified");
                Check(!item.IsScared && item.CanExtract, "purified", item.DisplayName);
                doll.ScriptedInput = new DMDollInput { GrabReleased = true };
                yield return null;
            }
            Check(State.TryGetObjective(DMObjectiveKind.Purify, out line) && line.IsComplete, "purify_task_done", line.Label);
            yield return Tap(new DMDollInput { Drop = true });
        }

        /// <summary>The same picture on a larger, a wide and a small screen.</summary>
        IEnumerator OtherScreens()
        {
            Vector2Int usual = new Vector2Int(Screen.width, Screen.height);
            foreach (Vector2Int size in new[] { new Vector2Int(2560, 1440), new Vector2Int(3440, 1440), new Vector2Int(1280, 800) })
            {
                Screen.SetResolution(size.x, size.y, FullScreenMode.Windowed);
                yield return new WaitForSecondsRealtime(0.5f);
                // Chosen again, so its line is up.
                yield return Tap(new DMDollInput { Pocket = 2 });
                yield return Capture($"screen_{size.x}x{size.y}");
                yield return Tap(new DMDollInput { Pocket = 1 });
            }
            Screen.SetResolution(usual.x, usual.y, FullScreenMode.Windowed);
            yield return new WaitForSecondsRealtime(0.5f);
        }

        /// <summary>Drawn half and all the way, then let go, with the button; after that the last buttons one by one on the counter.</summary>
        IEnumerator DrawAndShoot(DMDoll doll)
        {
            var data = (DMRangedWeaponData)((DMWeapon)doll.Grab.HeldTool).Data;
            yield return new WaitForSeconds(data.drawSeconds * 0.4f);
            yield return Capture("draw_half");
            yield return new WaitForSeconds(data.drawSeconds);
            yield return Capture("draw_full");
            int shots = State.ShotsLeft;
            doll.ScriptedInput = new DMDollInput { GrabReleased = true };
            yield return null;
            doll.ScriptedInput = new DMDollInput();
            Check(State.ShotsLeft == shots - 1, "button_shot", $"{State.ShotsLeft} of {State.ShotsTotal} left");
            yield return Capture("shot");
        }

        /// <summary>What the screen says with few and with no buttons left.</summary>
        IEnumerator RunOut(DMDoll doll)
        {
            while (State.ShotsLeft > 0)
            {
                doll.Grab.ServerUseTool(doll.ViewRotation * new Vector3(0.3f, 0.1f, 1f));
                yield return new WaitForSeconds(0.45f);
                if (State.ShotsLeft == 3)
                {
                    yield return Capture("few_left");
                }
            }
            doll.ScriptedInput = new DMDollInput { GrabPressed = true };
            yield return null;
            doll.ScriptedInput = new DMDollInput { GrabReleased = true };
            yield return null;
            doll.ScriptedInput = new DMDollInput();
            yield return Capture("none_left");
        }
    }
}
