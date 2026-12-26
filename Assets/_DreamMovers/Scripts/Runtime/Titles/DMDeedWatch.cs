using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>Server, on the room's state: counts what dolls do all the time (walk, carry, hide, emotes) into <see cref="DMDeeds"/>.</summary>
    public class DMDeedWatch : MonoBehaviour
    {
        const float Every = 0.25f;
        /// <summary>Further than this in one step (m) was no walk: it was put there.</summary>
        const float LongestStep = 3f;

        struct Seen
        {
            public Vector3 At;
            public DMEmote Emote;
            public bool Hidden;
        }

        readonly Dictionary<DMDoll, Seen> before = new Dictionary<DMDoll, Seen>();
        float next;

        void Update()
        {
            if (Time.time < next)
            {
                return;
            }
            next = Time.time + Every;
            DMGameState state = DMGameState.Instance;
            if (state == null || !state.IsServer || state.RoundState != DMRoundState.Playing)
            {
                before.Clear();
                return;
            }
            foreach (DMDoll doll in DMDoll.All)
            {
                var now = new Seen { At = doll.transform.position, Emote = doll.Emote != null ? doll.Emote.Current : null, Hidden = doll.IsHiding };
                if (before.TryGetValue(doll, out Seen last))
                {
                    Count(doll, last, now);
                }
                before[doll] = now;
            }
        }

        static void Count(DMDoll doll, in Seen last, in Seen now)
        {
            ulong who = doll.OwnerClientId;
            if (now.Hidden)
            {
                DMDeeds.Add(who, DMDeed.Hid, Every);
            }
            if (now.Emote != null && now.Emote != last.Emote)
            {
                DMDeeds.Add(who, DMDeed.Emoted);
            }
            Vector3 way = now.At - last.At;
            way.y = 0f;
            if (now.Hidden || last.Hidden || way.magnitude > LongestStep)
            {
                return;
            }
            DMDeeds.Add(who, DMDeed.Walked, way.magnitude);
            DMValuable held = doll.Grab.HeldValuable;
            if (held != null && held.ShowsPrice)
            {
                DMDeeds.Add(who, DMDeed.Carried, way.magnitude);
            }
        }
    }
}
