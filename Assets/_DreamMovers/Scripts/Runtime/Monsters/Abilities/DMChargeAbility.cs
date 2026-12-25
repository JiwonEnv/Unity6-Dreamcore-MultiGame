using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Rears up turning to a place, runs there faster than a doll can sprint, and stands winded for a moment. While it runs
    /// it can be drawn elsewhere (<see cref="Redirect"/>).
    /// </summary>
    public class DMChargeAbility : DMMonsterAbility
    {
        Vector3 goal;

        DMChargeSettings Own => (DMChargeSettings)Settings;

        /// <summary>Server: false while it is still busy with the last one.</summary>
        public bool TryCharge(Vector3 at)
        {
            if (!Begin())
            {
                return false;
            }
            goal = at;
            Monster.StopMoving();
            return true;
        }

        /// <summary>Server: running or about to, it goes there instead. False: it is not charging any more.</summary>
        public bool Redirect(Vector3 at)
        {
            if (Phase != DMAbilityPhase.Windup && Phase != DMAbilityPhase.Active)
            {
                return false;
            }
            goal = at;
            if (Phase == DMAbilityPhase.Active)
            {
                Monster.MoveTo(goal, Own.speed);
            }
            return true;
        }

        protected override bool WindUp(float deltaTime)
        {
            Monster.TurnToward(goal, Own.turnSpeed, deltaTime);
            return true;
        }

        protected override void Execute() => Monster.MoveTo(goal, Own.speed);

        protected override bool IsDone() => Monster.IsMoveDone();

        protected override void Ended() => Monster.StopMoving();
    }
}
