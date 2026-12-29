using System;
using System.Collections;
using System.Linq;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>The part of <see cref="DMMotionShots"/> that is about the hands: calming, scrubbing, striking, shooting, lifting and throwing.</summary>
    public static class DMHandShots
    {
        /// <summary>A dream where all of that lies about.</summary>
        public static void ChooseDream(DMWorkshop workshop)
        {
            const string Quest = "DMQuest_ShallowSleep";
            workshop.DebugBook.Save.reputation = 100;
            workshop.DebugBook.Save.offers[0].quest = Quest;
            workshop.DebugBook.Save.offers[0].seed = DMTaskSeed.With(workshop.Rules.questBoard.Quests.First(q => q.name == Quest), DMObjectiveKind.Defeat, DMObjectiveKind.Purify, DMObjectiveKind.Clean);
            workshop.DebugCommit();
        }

        public static IEnumerator All(DMDoll doll, Func<string, float, IEnumerator> record)
        {
            yield return Calm(doll, record);
            yield return Scrub(doll, record);
            yield return Shoot(doll, record);
            yield return LiftAndThrow(doll, record);
            yield return Strike(doll, record);
            yield return BeNoticed(doll, record);
            yield return BeSearchedFor(doll, record);
            yield return Hide(doll, record);
        }

        /// <summary>It looks for a doll it lost, and the crouching doll half shows: it stops, looks again and comes.</summary>
        static IEnumerator BeSearchedFor(DMDoll doll, Func<string, float, IEnumerator> record)
        {
            DMButler butler = DMMonster.All.OfType<DMButler>().First();
            butler.ServerResumePatrol();
            butler.Perception.Reset();
            yield return DMFightCheck.StandBefore(doll, butler, 3.5f);
            doll.ScriptedInput = new DMDollInput { Crouch = true };
            butler.ServerSearchFrom(butler.transform.position, butler.transform.forward * 2f);
            butler.ThinkPaused = false;
            // Not long enough to be caught: the rest is still to be recorded.
            yield return record("15_looks_again", 1.8f);
            butler.ThinkPaused = true;
            butler.ServerResumePatrol();
            doll.ScriptedInput = new DMDollInput();
        }

        /// <summary>Into a wardrobe and out again.</summary>
        static IEnumerator Hide(DMDoll doll, Func<string, float, IEnumerator> record)
        {
            DMHidingSpot spot = DMHidingSpot.All[0];
            doll.OwnerTeleport(spot.transform.TransformPoint(new Vector3(0f, 0.05f, spot.Size.z * 0.5f + 0.7f)), spot.transform.eulerAngles.y + 180f);
            doll.OwnerSetPitch(0f);
            yield return new WaitForSecondsRealtime(0.5f);
            doll.ServerInteract();
            yield return record("16_hide", 0.8f);
            // Writing the frames down took a while: not into the next ones.
            yield return new WaitForSecondsRealtime(0.5f);
            doll.ServerInteract();
            yield return record("16_come_out", 0.8f);
        }

        static IEnumerator Calm(DMDoll doll, Func<string, float, IEnumerator> record)
        {
            doll.OwnerSetPitch(10f);
            yield return null;
            doll.Grab.ServerHold(DMValuable.All.OfType<DMPurifier>().First());
            DMFear fear = DMFear.Scared[0];
            fear.Item.Body.isKinematic = true;
            fear.Item.ServerPlace(doll.EyePosition + doll.ViewRotation * Vector3.forward * 1.6f, Quaternion.identity);
            yield return new WaitForSecondsRealtime(0.5f);
            doll.Grab.UseTool();
            yield return record("10_lullaby", 1.5f);
            // The box soothes it too, so one more counts for less.
            for (int i = 0; i < 3; i++)
            {
                fear.ServerSoothe(1f);
            }
            yield return record("10_calm", 0.8f);
            doll.Grab.Release();
            doll.Grab.ServerDropHeld();
            // Calm above the music box, it has been delivered by now.
            if (fear != null)
            {
                fear.Item.ServerPlace(fear.transform.position + Vector3.up * 30f, Quaternion.identity);
            }
        }

        static IEnumerator Scrub(DMDoll doll, Func<string, float, IEnumerator> record)
        {
            DMStainField field = DMStainField.Instance;
            doll.OwnerSetPitch(35f);
            yield return new WaitForSecondsRealtime(0.3f);
            if (field == null || !DMPhysics.Linecast(doll.EyePosition, doll.EyePosition + doll.ViewRotation * Vector3.forward * 5f, doll.transform, out RaycastHit floor))
            {
                yield break;
            }
            int stain = field.ServerAdd(floor.point, floor.normal, 0.9f, 0, DMStainOrigin.Placed);
            yield return record("11_stain", 0.1f);
            while (field[stain].Remaining > 3)
            {
                field.ServerScrub(stain, 1f, DMCleaningToolKind.Mop);
            }
            yield return record("11_nearly_clean", 0.1f);
            field.ServerScrub(stain, float.MaxValue, DMCleaningToolKind.Mop);
            yield return record("11_clean", 0.6f);
            yield return Mop(doll, field, floor, record);
        }

        /// <summary>The mop, picked up by its middle from the floor, wiping a stain to and fro; then carried.</summary>
        static IEnumerator Mop(DMDoll doll, DMStainField field, RaycastHit floor, Func<string, float, IEnumerator> record)
        {
            DMMop mop = DMValuable.All.OfType<DMMop>().FirstOrDefault();
            if (mop == null)
            {
                yield break;
            }
            foreach (DMPurifier box in DMValuable.All.OfType<DMPurifier>())
            {
                // Out of the picture.
                box.ServerPlace(box.transform.position + Vector3.up * 30f, Quaternion.identity);
            }
            field.ServerAdd(floor.point, floor.normal, 0.9f, 0, DMStainOrigin.Placed);
            mop.ServerPlace(floor.point + Vector3.up * 0.1f, Quaternion.Euler(90f, doll.Yaw + 70f, 0f));
            doll.Grab.ServerHold(mop);
            yield return record("11_mop_picked_up", 0.8f);
            Coroutine wiping = doll.StartCoroutine(LookToAndFro(doll, 4f));
            yield return record("11_mop_wipes", 3f);
            yield return wiping;
            doll.OwnerSetPitch(0f);
            yield return record("11_mop_carried", 0.6f);
            doll.Grab.ServerDropHeld();
            mop.ServerPlace(mop.transform.position + Vector3.up * 30f, Quaternion.identity);
        }

        static IEnumerator LookToAndFro(DMDoll doll, float seconds)
        {
            float yaw = doll.Yaw;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                doll.OwnerTeleport(doll.transform.position, yaw + 14f * Mathf.Sin(t * 5f));
                yield return null;
            }
            doll.OwnerTeleport(doll.transform.position, yaw);
        }

        static IEnumerator Strike(DMDoll doll, Func<string, float, IEnumerator> record)
        {
            DMMonster butler = DMMonster.All.OfType<DMButler>().First();
            yield return DMFightCheck.StandBefore(doll, butler, 1.5f);
            DMFightCheck.Take(doll, DMValuable.All.OfType<DMMeleeWeapon>().First());
            yield return new WaitForSecondsRealtime(0.3f);
            doll.Grab.UseTool();
            yield return record("12_strike", 0.8f);
            doll.Grab.ServerDropHeld();
        }

        static IEnumerator Shoot(DMDoll doll, Func<string, float, IEnumerator> record)
        {
            // Away from the music box, where the hall is open.
            doll.OwnerTeleport(doll.transform.position, doll.Yaw + 180f);
            doll.OwnerSetPitch(5f);
            yield return null;
            Report("the slingshot", DMFightCheck.Take(doll, DMValuable.All.OfType<DMRangedWeapon>().First()));
            yield return new WaitForSecondsRealtime(0.3f);
            doll.Grab.UseTool();
            yield return record("13_draw", 0.9f);
            doll.Grab.Release();
            yield return record("13_release", 0.4f);
            doll.Grab.ServerDropHeld();
            // It falls through the view: not in front of the next thing.
            yield return new WaitForSecondsRealtime(0.5f);
        }

        static IEnumerator LiftAndThrow(DMDoll doll, Func<string, float, IEnumerator> record)
        {
            DMValuable item = DMValuable.All.Where(v => v.CanThrow && v.CanExtract && v.MassKg < 6f).OrderByDescending(v => v.MassKg).First();
            item.ServerPlace(doll.EyePosition + doll.ViewRotation * Vector3.forward * 2f, Quaternion.identity);
            yield return null;
            Report(item.name, doll.Grab.ServerGrab(item, item.GetComponentInChildren<Collider>().ClosestPoint(doll.EyePosition)));
            yield return record("14_cast", 0.3f);
            yield return new WaitForSecondsRealtime(0.5f);
            doll.ScriptedInput = new DMDollInput { ThrowPressed = true };
            yield return null;
            doll.ScriptedInput = new DMDollInput();
            yield return record("14_wind_up", 0.9f);
            doll.ScriptedInput = new DMDollInput { ThrowReleased = true };
            yield return null;
            doll.ScriptedInput = new DMDollInput();
            yield return record("14_throw", 0.4f);

            // Knocked against something in the hand: nearly cracked, then cracked.
            item.ServerPlace(doll.EyePosition + doll.ViewRotation * Vector3.forward * 1.6f, Quaternion.identity);
            yield return null;
            Report(item.name, doll.Grab.ServerGrab(item, item.GetComponentInChildren<Collider>().ClosestPoint(doll.EyePosition)));
            yield return new WaitForSecondsRealtime(0.8f);
            DMBreakable breakable = item.GetComponent<DMBreakable>();
            item.GetComponent<DMImpactSensor>().ServerKnock(breakable.CrackSpeed * 0.9f, item.transform.position);
            yield return record("14_bump", 0.5f);
            item.GetComponent<DMImpactSensor>().ServerKnock(breakable.CrackSpeed * 1.05f, item.transform.position);
            yield return record("14_crack", 0.5f);
            doll.Grab.ServerDropHeld();

            // Caught on something while the doll walks away.
            item.ServerPlace(doll.EyePosition + doll.ViewRotation * Vector3.forward * 1.6f, Quaternion.identity);
            yield return null;
            Report(item.name, doll.Grab.ServerGrab(item, item.GetComponentInChildren<Collider>().ClosestPoint(doll.EyePosition)));
            item.Body.isKinematic = true;
            yield return new WaitForSecondsRealtime(0.3f);
            doll.ScriptedInput = new DMDollInput { Move = Vector2.down };
            yield return record("14_snap", 1.2f);
            doll.ScriptedInput = new DMDollInput();
            item.Body.isKinematic = false;
        }

        static void Report(string what, bool taken)
        {
            if (!taken)
            {
                Debug.LogError($"[DMMotionShots] could not take {what}: its frames show empty hands");
            }
        }

        /// <summary>The candle while the butler makes up its mind.</summary>
        static IEnumerator BeNoticed(DMDoll doll, Func<string, float, IEnumerator> record)
        {
            DMMonster butler = DMMonster.All.OfType<DMButler>().First();
            yield return DMFightCheck.StandBefore(doll, butler, 5f);
            butler.ThinkPaused = false;
            yield return record("15_noticed", 2.5f);
            butler.ThinkPaused = true;
        }
    }
}
