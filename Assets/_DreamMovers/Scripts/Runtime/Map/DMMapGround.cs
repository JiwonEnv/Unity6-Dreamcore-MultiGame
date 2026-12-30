using System;
using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Part: what a map of this place shows under the signs, and which piece of the world that is. One in a scene; whatever
    /// reads the map (<see cref="DMMapView"/>) knows only this. A generated house draws its own (<see cref="DMMapFromLayout"/>),
    /// a place built by hand has a picture (<see cref="DMMapFromPicture"/>).
    /// </summary>
    public abstract class DMMapGround : MonoBehaviour
    {
        /// <summary>Written on the map at this place.</summary>
        [Serializable]
        public struct Name
        {
            [Tooltip("월드에서의 자리.")]
            public Vector3 at;
            public string text;
        }

        const float LooksAroundEvery = 0.25f;

        DMMapMemory memory;
        float nextLook;

        /// <summary>The one of the place we are in, or null: there is no map of it.</summary>
        public static DMMapGround Current { get; private set; }

        /// <summary>The world it covers, from above: x and z in meters.</summary>
        public abstract Rect Area { get; }
        public virtual int Floors => 1;
        /// <summary>Which floor somebody at this height is on.</summary>
        public virtual int FloorAt(float height) => 0;
        public abstract Texture PictureOf(int floor);
        /// <summary>The place that comes to be known all at once: a room or a square. Below 0: nowhere.</summary>
        public abstract int CellAt(Vector3 at);
        /// <summary>From above: x and z in meters.</summary>
        public abstract Rect CellArea(int cell);
        public virtual IReadOnlyList<Name> Names => Array.Empty<Name>();

        /// <summary>Where somebody has been by now.</summary>
        public DMMapMemory Memory => memory ??= new DMMapMemory(this);

        protected virtual void OnEnable() => Current = this;

        protected virtual void OnDisable()
        {
            if (Current == this)
            {
                Current = null;
            }
        }

        protected virtual void OnDestroy() => memory?.Dispose();

        void Update()
        {
            if (Time.time < nextLook)
            {
                return;
            }
            nextLook = Time.time + LooksAroundEvery;
            foreach (DMDoll doll in DMDoll.All)
            {
                Memory.Visit(doll.transform.position);
            }
        }
    }
}
