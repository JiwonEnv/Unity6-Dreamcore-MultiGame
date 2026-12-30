using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>One part of the run that plays itself (<see cref="DMPlaythrough"/>), with what the parts share.</summary>
    public abstract class DMPlaythroughPart
    {
        protected readonly DMPlaythrough run;

        protected DMPlaythroughPart(DMPlaythrough run) => this.run = run;

        protected void Check(bool passed, string name, string detail = "") => run.Check(passed, name, detail);

        protected IEnumerator Capture(string name) => run.Capture(name);

        protected static DMGameState State => DMGameState.Instance;

        protected static bool InState(DMRoundState state) => State != null && State.RoundState == state;

        public static IEnumerator WaitFor(System.Func<bool> done, float seconds)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (!done() && Time.realtimeSinceStartup < until)
            {
                yield return null;
            }
        }

        protected static bool WorkshopReady() => DMRoomFlow.InWorkshop && DMWorkshop.Instance != null && DMWorkshop.Instance.IsOpen
            && DMWaitingRoom.Instance != null && DMWaitingRoom.Instance.CanStart && DMDoll.Local != null;

        protected IEnumerator StandAt(DMWorkshopStation station) => StandAt(station.Interactable);

        protected IEnumerator StandAt(DMInteractable spot)
        {
            Vector3 to = spot.transform.position - spot.Front;
            DMDoll.Local.OwnerTeleport(spot.Front + Vector3.up * 0.05f, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
            DMDoll.Local.OwnerSetPitch(0f);
            yield return new WaitForSecondsRealtime(0.4f);
            Check(DMInteractable.InReach(DMDoll.Local) == spot, "reach_" + spot.name);
        }

        protected static IEnumerator Press()
        {
            DMDoll.Local.ScriptedInput = new DMDollInput { Interact = true };
            yield return null;
            DMDoll.Local.ScriptedInput = new DMDollInput();
            yield return new WaitForSecondsRealtime(0.3f);
        }

        protected static IEnumerator Tap(DMDollInput input)
        {
            DMDoll.Local.ScriptedInput = input;
            yield return null;
            DMDoll.Local.ScriptedInput = new DMDollInput();
            yield return new WaitForSeconds(0.4f);
        }

        /// <summary>Stands the doll in front of an antique placed in the entrance hall and takes hold of it with the grab button.</summary>
        protected IEnumerator TakeInHall(DMValuable item, float height, bool grab = true)
        {
            DMDoll doll = DMDoll.Local;
            Transform start = DMGameMode.Instance.Ground.transform;
            // On the far side from the delivery spot: anything lying there is banked at once.
            doll.OwnerTeleport(start.TransformPoint(new Vector3(0f, 0.05f, 0.2f)), start.eulerAngles.y);
            Vector3 place = start.TransformPoint(new Vector3(0f, Mathf.Max(item.Size.y * 0.5f + 0.02f, height), 2f));
            item.Body.linearVelocity = Vector3.zero;
            item.Body.angularVelocity = Vector3.zero;
            item.Body.position = place;
            item.Body.rotation = Quaternion.identity;
            item.transform.SetPositionAndRotation(place, Quaternion.identity);
            Physics.SyncTransforms();
            yield return new WaitForSeconds(0.3f);
            // Something flat is only hit when it is aimed at where it comes to lie.
            yield return WaitFor(() => item.Body.linearVelocity.sqrMagnitude < 0.01f, 1f);
            Vector3 to = item.transform.position - doll.EyePosition;
            doll.OwnerSetPitch(-Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg);
            yield return null;
            if (!grab)
            {
                yield return new WaitForSeconds(0.2f);
                yield break;
            }
            doll.ScriptedInput = new DMDollInput { GrabPressed = true };
            yield return null;
            doll.ScriptedInput = new DMDollInput();
            yield return new WaitForSeconds(0.3f);
        }

        public static List<DMEquipmentData> Goods => DMWorkshop.Instance.Rules.equipment.items;

        public static int Gear<T>() where T : DMEquipmentEffect => Goods.FindIndex(g => g.effect is T);

        public static int Stock(int item) => DMWorkshop.Instance.CountOf(Goods[item]);

        protected static void AddToStock(int item)
        {
            DMWorkshop.Instance.DebugBook.Save.equipment.Add(new DMSavedEquipment { key = Goods[item].name, count = 1 });
            DMWorkshop.Instance.DebugCommit();
        }

        protected static IEnumerator UseSlot(int slot)
        {
            DMDoll.Local.ScriptedInput = new DMDollInput { UseSlot = slot };
            yield return null;
            DMDoll.Local.ScriptedInput = new DMDollInput();
            yield return new WaitForSeconds(0.6f);
        }
    }
}
