using System;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>How a doll's body stands at one moment, against standing straight: what walking, speaking and emotes add up to.</summary>
    [Serializable]
    public struct DMDollPose
    {
        /// <summary>Degrees, down is positive.</summary>
        public float headPitch;
        /// <summary>Degrees, right is positive.</summary>
        public float headTurn;
        /// <summary>Degrees the whole body leans to a side.</summary>
        public float lean;
        /// <summary>Degrees the whole body tips forward.</summary>
        public float bow;
        /// <summary>Degrees the whole body turns on the spot.</summary>
        public float turn;
        /// <summary>Metres off the floor.</summary>
        public float lift;

        public static DMDollPose operator +(DMDollPose a, DMDollPose b) => new DMDollPose
        {
            headPitch = a.headPitch + b.headPitch,
            headTurn = a.headTurn + b.headTurn,
            lean = a.lean + b.lean,
            bow = a.bow + b.bow,
            turn = a.turn + b.turn,
            lift = a.lift + b.lift
        };

        public static DMDollPose operator *(DMDollPose a, float share) => new DMDollPose
        {
            headPitch = a.headPitch * share,
            headTurn = a.headTurn * share,
            lean = a.lean * share,
            bow = a.bow * share,
            turn = a.turn * share,
            lift = a.lift * share
        };
    }
}
