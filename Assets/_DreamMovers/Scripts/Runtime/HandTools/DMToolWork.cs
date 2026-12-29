using System;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Part: what a tool in the hand does. <see cref="DMHandTool"/> is the thing itself (taking it, holding it, putting it
    /// down) and asks this one when the button goes down, comes up or is held. Another work on the same tool, with the numbers
    /// it asks for, makes another tool: <see cref="DMMeleeWeapon"/>, <see cref="DMRangedWeapon"/>, <see cref="DMPurifier"/>.
    /// </summary>
    [RequireComponent(typeof(DMHandTool)), DefaultExecutionOrder(50)] // With the tool, after the camera.
    public abstract class DMToolWork : NetworkBehaviour
    {
        /// <summary>The thing in the hand that does this.</summary>
        public DMHandTool Tool { get; private set; }

        /// <summary>The numbers this work asks for.</summary>
        public abstract Type DataType { get; }

        protected Transform Look => Tool.Look;
        protected DMDoll Holder => Tool.Holder;
        protected DMUses Uses => Tool.Uses;
        protected bool HasUsesLeft => Uses == null || Uses.HasLeft;

        /// <summary>Once, as soon as the tool has its look.</summary>
        internal void SetUp(DMHandTool tool)
        {
            Tool = tool;
            OnSetUp();
        }

        protected virtual void OnSetUp() { }

        // ---- Its button, see IDMHandTool ----

        public virtual float ServerPower => 1f;
        public abstract bool OwnerPress(DMDoll by);

        public virtual bool OwnerRelease(DMDoll by, Vector3 aim, out float power)
        {
            power = 0f;
            return false;
        }

        public virtual void OwnerCancel() { }
        public virtual void ServerHold(bool on) { }
        public virtual void ServerUse(DMDoll by, Vector3 aim, float power) { }

        /// <summary>Server: out of the hand (put down, caught, gone).</summary>
        public virtual void OnLetGo() { }

        // ---- What it shows ----

        public abstract DMToolHudState HudState { get; }

        /// <summary>Every machine, every frame: where the look is in the hand.</summary>
        public abstract void PoseInHand(Vector3 eye, Quaternion view);

        /// <summary>Every machine, every frame it lies around.</summary>
        public virtual void PoseLoose() { }
    }
}
