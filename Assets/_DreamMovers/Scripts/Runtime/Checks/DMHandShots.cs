using System;
using System.Collections;
using System.Linq;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>The part of <see cref="DMMotionShots"/> that is about the hands: calming, scrubbing and striking.</summary>
    public static class DMHandShots
    {
        /// <summary>A dream where all of that lies about.</summary>
        public static void ChooseDream(DMWorkshop workshop)
        {
            const string Quest = "DMQuest_ShallowSleep";
            workshop.DebugBook.Save.reputation = 100;
            workshop.DebugBook.Save.offers[0].quest = Quest;
            workshop.DebugBook.Save.offers[0].seed = DMTaskSeed.With(workshop.Rules.questBoard.Quests.First(q => q.name == Quest), DMObjectiveKind.Defeat, DMObjectiveKind.Purify);
            workshop.DebugCommit();
        }

        public static IEnumerator All(DMDoll doll, Func<string, float, IEnumerator> record)
        {
            yield return Calm(doll, record);
            yield return Scrub(doll, record);
            yield return Strike(doll, record);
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
    }
}
