using System;
using System.Collections.Generic;
using ProcLevelGen;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Part: the ground a dream takes place on. It knows where things may lie, where the monsters begin and when one can walk
    /// on it; <see cref="DMGameMode"/> and what fills the dream (<see cref="DMLevelFiller"/>) know only this. One in a scene,
    /// standing on the floor of the entrance and facing in (+Z): what the tasks need lies around it. A house from the generator
    /// (<see cref="DMGroundFromGenerator"/>) or a place built by hand, also out of doors (<see cref="DMGroundByHand"/>).
    /// </summary>
    public abstract class DMDreamGround : MonoBehaviour
    {
        /// <summary>The one of the dream we are in, on every machine; null elsewhere.</summary>
        public static DMDreamGround Current { get; private set; }

        /// <summary>Server: it stands (or could not be made).</summary>
        public event Action<bool> Built;

        /// <summary>Everything drawn by lot in this dream comes from it.</summary>
        public abstract int Seed { get; }
        /// <summary>There are floors to stand on.</summary>
        public abstract bool IsStanding { get; }

        /// <summary>Server: makes it stand and says so with <see cref="Built"/>. Null: any seed will do.</summary>
        public abstract void Build(int? seed);

        /// <summary>Every spot for this, in an order that is always the same.</summary>
        public abstract List<DMSpot> SpotsFor(DMSpotKind kind);

        /// <summary>Where the butler passes on its round, beginning where it starts. Empty: there is no place for one.</summary>
        public abstract List<Vector3> ButlerRound(bool toAttic);

        /// <summary>The key of the room at this point (<see cref="DMRoomNames"/>), or null.</summary>
        public abstract string RoomAt(Vector3 point);

        /// <summary>Server: monsters can walk everywhere they should.</summary>
        public abstract bool IsNavigationReady(out string why);

        /// <summary>For what lies where. The same seed gives the same numbers.</summary>
        public virtual PLGRandomStream ContentDice() => new PLGRandomStream(Seed);

        protected void Stands(bool succeeded) => Built?.Invoke(succeeded);

        protected virtual void OnEnable() => Current = this;

        protected virtual void OnDisable()
        {
            if (Current == this)
            {
                Current = null;
            }
        }
    }
}
