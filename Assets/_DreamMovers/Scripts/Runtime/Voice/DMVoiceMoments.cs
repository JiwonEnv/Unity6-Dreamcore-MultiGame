using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Host: reads the moment a doll is in, and says how alike two moments are. With it a monster can say what was said at
    /// a time like this one. Rules, no learning: MIMESIS uses a trained network for the same choice.
    /// </summary>
    public static class DMVoiceMoments
    {
        const int Kinds = 3;

        public static DMVoiceMoment Of(DMDoll doll, float closeMeters)
        {
            DMVoiceMoment moment = DMVoiceMoment.Alone;
            foreach (DMDoll other in DMDoll.All)
            {
                if (other != doll && !other.IsDowned && IsClose(other.transform, doll.transform, closeMeters))
                {
                    moment = DMVoiceMoment.None;
                    break;
                }
            }
            if (doll.Grab.HeldValuable != null)
            {
                moment |= DMVoiceMoment.Carrying;
            }
            foreach (DMMonster monster in DMMonster.All)
            {
                if ((monster.State == DMMonsterState.Chase || monster.State == DMMonsterState.Charge) && IsClose(monster.transform, doll.transform, closeMeters))
                {
                    moment |= DMVoiceMoment.Hunted;
                    break;
                }
            }
            return moment;
        }

        /// <summary>How many things are the same in both.</summary>
        public static int Alike(DMVoiceMoment a, DMVoiceMoment b)
        {
            int alike = Kinds;
            for (int different = (int)(a ^ b); different != 0; different &= different - 1)
            {
                alike--;
            }
            return alike;
        }

        static bool IsClose(Transform a, Transform b, float meters) => (a.position - b.position).sqrMagnitude <= meters * meters;
    }
}
