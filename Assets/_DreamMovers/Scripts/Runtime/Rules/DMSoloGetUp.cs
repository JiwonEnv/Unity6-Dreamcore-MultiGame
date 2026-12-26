using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace DreamMovers
{
    /// <summary>
    /// Server: someone alone in the dream has nobody to carry their cotton ball, so they get up by themselves after a while,
    /// a set number of times a dream, and monsters leave them alone for a moment. Numbers in <see cref="DMRoundSettings"/>.
    /// </summary>
    public class DMSoloGetUp
    {
        /// <summary>How far from the ball there may be room to stand (m).</summary>
        const float Reach = 3f;

        readonly DMRoundSettings settings;
        DMCottonBall waiting;
        float risesAt;

        public DMSoloGetUp(DMRoundSettings settings) => this.settings = settings;

        /// <summary>How many times it still happens in this dream (tests set it).</summary>
        public int Left { get; set; }
        /// <summary>Until they get up, or null when nobody is about to.</summary>
        public float? SecondsLeft => waiting != null ? Mathf.Max(0f, risesAt - Time.time) : (float?)null;

        /// <summary>A new dream.</summary>
        public void Begin()
        {
            Left = settings.soloGetUps;
            waiting = null;
        }

        /// <summary>Everyone in the dream is caught. True when that is one player who gets up; asked every frame, it does so when it is time.</summary>
        public bool Takes(IReadOnlyList<ulong> players)
        {
            DMCottonBall ball = players.Count == 1 && Left > 0 ? DMCottonBall.ForClient(players[0]) : null;
            if (ball != waiting)
            {
                waiting = ball;
                risesAt = Time.time + settings.soloGetUpSeconds;
            }
            if (ball == null)
            {
                return false;
            }
            if (Time.time >= risesAt && ball.ServerReviveAt(RoomToStand(ball)))
            {
                waiting = null;
                Left--;
                DMDoll doll = DMDoll.ForClient(players[0]);
                doll.ServerSpare(settings.soloSpareSeconds);
                doll.ServerTellOwner(DMText.Key("다시 일어났다! 잠깐은 몬스터가 알아채지 못한다"));
            }
            return true;
        }

        /// <summary>Where the ball lies, or the nearest floor with headroom when that is under a table or against a wall.</summary>
        static Vector3 RoomToStand(DMCottonBall ball)
        {
            Vector3 feet = ball.transform.position + Vector3.down * (ball.Size.y * 0.5f - 0.05f);
            return !DMDollMover.FitsAt(feet) && NavMesh.SamplePosition(feet, out NavMeshHit floor, Reach, NavMesh.AllAreas) ? floor.position + Vector3.up * 0.05f : feet;
        }
    }
}
