using System;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Owner: which button does what with what the doll holds, has in its pocket and stands in front of. The parts do the
    /// work themselves; a doll without one of them leaves its buttons out. Moving and looking stay in <see cref="DMDoll"/>.
    /// </summary>
    public class DMDollActions
    {
        readonly DMDoll doll;
        /// <summary>The use key, when the server has to decide what it means.</summary>
        readonly Action askServer;

        public DMDollActions(DMDoll doll, Action askServer)
        {
            this.doll = doll;
            this.askServer = askServer;
        }

        public void Do(DMDollInput input)
        {
            if (input.GrabPressed && !doll.IsHiding)
            {
                if (doll.Grab.HeldTool != null)
                {
                    doll.Grab.UseTool();
                }
                else if (doll.Pocket != null && doll.Pocket.InHand != null)
                {
                    doll.Pocket.TakeOutRpc();
                }
                else
                {
                    doll.Grab.TryGrab();
                }
            }
            if (doll.Throw != null)
            {
                doll.Throw.Step(input);
            }
            if (doll.Pointer != null)
            {
                doll.Pointer.Step(input);
            }
            if (input.GrabReleased)
            {
                doll.Grab.Release(input.GrabCancelled);
            }
            if (input.Turn != 0 || Mathf.Abs(input.HoldDistance) > 0.01f)
            {
                if (doll.Pocket == null || (doll.Grab.HeldValuable != null && doll.Grab.HeldTool == null))
                {
                    doll.Grab.AdjustHoldDistance(input.Turn != 0 ? input.Turn : input.HoldDistance);
                }
                else
                {
                    doll.Pocket.Scroll(input.Turn != 0 ? input.Turn : input.HoldDistance > 0f ? -1 : 1);
                }
            }
            if (input.Pocket > 0 && doll.Pocket != null)
            {
                doll.Pocket.Choose(input.Pocket - 1);
            }
            if (input.Drop && doll.Pocket != null)
            {
                doll.Pocket.DropRpc();
            }
            if (input.UseSlot > 0 && doll.Equipment != null)
            {
                doll.Equipment.UseRpc((byte)(input.UseSlot - 1));
            }
            if (input.Interact && !DMOutGameUI.BlocksGameInput)
            {
                // In front of the waiting room's wardrobe the key changes clothes (this machine only); otherwise the
                // server decides (wardrobes in the dream, the host's "into the dream" in the waiting room).
                if (doll.Grab.HeldTool != null && doll.Pocket == null)
                {
                    doll.Grab.PutDown();
                }
                else if (DMOutfitWardrobe.InReach(doll) != null && DMMyLook.CanChange && DMOutGameUI.Instance != null)
                {
                    DMOutGameUI.Instance.OpenOutfit();
                }
                else if (DMInteractable.InReach(doll) is DMInteractable usable)
                {
                    usable.Use();
                }
                else if (doll.IsHiding || doll.Pocket == null || DMWaitingRoom.Instance != null || (doll.Grab.HeldValuable == null && DMHidingSpot.FindReachable(doll) != null) || !doll.Pocket.TryStore())
                {
                    askServer();
                }
            }
        }
    }
}
