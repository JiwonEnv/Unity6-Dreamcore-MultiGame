using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// The bell horse while nothing disturbs it: it walks from place to place, stops to listen, and goes to see what made a
    /// faint sound. One without roaming numbers stands at its post instead.
    /// </summary>
    public class DMBellHorseWander
    {
        readonly DMBellHorse horse;
        /// <summary>Null for one that stays at its post.</summary>
        readonly DMRoamSettings settings;
        readonly DMRoaming roaming;
        /// <summary>When it set off for where it is walking now.</summary>
        float walksSince;
        /// <summary>Standing still to listen until it has been idle this long (s).</summary>
        float listensFor;

        public DMBellHorseWander(DMBellHorse horse, DMRoamSettings settings)
        {
            this.horse = horse;
            this.settings = settings;
            roaming = settings != null ? new DMRoaming(settings) : null;
        }

        /// <summary>It has the whole house to walk through, not a post to go back to.</summary>
        public bool Roams => roaming != null;

        /// <summary>The faint sound it turned its head to; it goes to see once it has listened.</summary>
        public Vector3? CuriousAt { get; set; }

        /// <summary>Every frame, whatever it is doing: where it has been lately.</summary>
        public void Note() => roaming?.Note(horse.transform.position, horse.AreaMask, Time.time);

        public void StandAndListen()
        {
            listensFor = settings != null ? Random.Range(settings.stopSeconds.x, settings.stopSeconds.y) : 0f;
            horse.StopMoving();
            horse.SetState(DMMonsterState.Idle);
        }

        /// <summary>Tests: until something disturbs it.</summary>
        public void StandForGood()
        {
            StandAndListen();
            listensFor = float.PositiveInfinity;
        }

        /// <summary>Every frame it stands.</summary>
        public void ThinkStanding()
        {
            if (roaming != null && horse.StateAge > listensFor)
            {
                WalkOn();
            }
        }

        /// <summary>Every frame it walks.</summary>
        public void ThinkWalking()
        {
            if (!horse.IsMoveDone() && Time.time - walksSince < settings.longestWalk)
            {
                return;
            }
            if (Random.value < settings.stopChance)
            {
                StandAndListen();
            }
            else
            {
                WalkOn();
            }
        }

        /// <summary>To a faint sound it has not looked into yet, otherwise to the next place.</summary>
        public void WalkOn()
        {
            Transform body = horse.transform;
            if (!roaming.IsReady)
            {
                roaming.Begin(body.position, horse.AreaMask);
            }
            Vector3 goal;
            if (CuriousAt.HasValue && settings.checksFaintSounds)
            {
                goal = horse.ReachablePoint(CuriousAt.Value);
            }
            else if (!roaming.TryNext(body.position, body.forward, horse.AreaMask, Time.time, out goal))
            {
                StandAndListen();
                return;
            }
            CuriousAt = null;
            walksSince = Time.time;
            horse.SetState(DMMonsterState.Patrol);
            horse.MoveTo(goal, settings.speed);
        }
    }
}
