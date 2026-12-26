using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Reaches for a doll that is close enough and, a moment later, catches it only if it is still there. A player's doll is
    /// seen by the server a moment late (0.3 to 0.7 m on a remote player), so an instant grab could land on someone who had
    /// already stepped away on their own screen; the reach gives them that moment back and shows the grab coming. Whether
    /// it caught anyone or not, the monster is open for a moment afterwards.
    /// It only goes on while the brain keeps calling <see cref="Watch"/>: a state that does not catch drops it.
    /// </summary>
    public class DMCatchAbility : DMMonsterAbility
    {
        const ulong Nobody = ulong.MaxValue;

        /// <summary>Whose doll it is reaching for, so that player gets the warning on screen.</summary>
        readonly NetworkVariable<ulong> reachingFor = new NetworkVariable<ulong>(Nobody);
        readonly List<Vector3> exposed = new List<Vector3>();
        DMDoll target;
        int watchedFrame = -1;

        DMCatchSettings Own => (DMCatchSettings)Settings;

        public bool IsReaching => Phase == DMAbilityPhase.Windup;

        public bool IsReachingFor(ulong clientId) => IsReaching && reachingFor.Value == clientId;

        /// <summary>Server, every frame the monster may catch: reaches for the first doll within reach.</summary>
        public void Watch()
        {
            watchedFrame = Time.frameCount;
            if (IsBusy)
            {
                return;
            }
            for (int i = DMDoll.All.Count - 1; i >= 0; --i)
            {
                if (CanCatch(DMDoll.All[i]) && Begin())
                {
                    target = DMDoll.All[i];
                    reachingFor.Value = target.OwnerClientId;
                    return;
                }
            }
        }

        protected override bool WindUp(float deltaTime)
        {
            // Downed by another monster, or the player left.
            if (watchedFrame != Time.frameCount || target == null || !target.IsSpawned)
            {
                return false;
            }
            Monster.TurnToward(target.transform.position, Own.turnSpeed, deltaTime);
            return true;
        }

        protected override void Execute()
        {
            DMDoll doll = target;
            if (CanCatch(doll))
            {
                doll.Down(new DMCaughtCause(Monster, doll));
                Monster.OnCaught();
            }
        }

        protected override void Ended()
        {
            target = null;
            reachingFor.Value = Nobody;
        }

        /// <summary>
        /// Close enough (the reach beyond both capsules, similar height) and nothing static in between: a line from the top
        /// of the monster to the doll must not cross a wall, a tabletop or a wardrobe. Carried antiques and other
        /// characters do not shield anyone.
        /// </summary>
        public bool CanCatch(DMDoll doll)
        {
            if (doll == null || doll.IsDowned || doll.IsHiding || doll.IsSpared || DMSafeZone.Contains(doll.Center))
            {
                return false;
            }
            Vector3 delta = doll.transform.position - transform.position;
            float reach = Monster.Radius + DMDoll.Radius + Own.reach;
            if (new Vector2(delta.x, delta.z).sqrMagnitude > reach * reach || Mathf.Abs(delta.y) >= 1.5f)
            {
                return false;
            }
            // Reaching down from above: a wall or the top of a desk the doll crawled under is in the way.
            Vector3 from = transform.position + Vector3.up * (Monster.Height * 0.95f);
            doll.GetExposedPoints(exposed, false);
            // The middle of the body, or any part sticking out from under cover.
            exposed.Insert(0, doll.Center);
            foreach (Vector3 point in exposed)
            {
                if (!DMPhysics.StaticLinecast(from, point, transform, doll.transform))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
