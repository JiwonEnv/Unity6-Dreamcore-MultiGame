using System.Collections;
using System.Linq;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>What was taken along, used in the dream.</summary>
    public class DMPlaythroughGear : DMPlaythroughPart
    {
        public DMPlaythroughGear(DMPlaythrough playthrough) : base(playthrough)
        {
        }

        public IEnumerator UseEquipment()
        {
            DMDoll doll = DMDoll.Local;
            foreach (DMMonster monster in DMMonster.All)
            {
                monster.ThinkPaused = true;
            }
            Transform start = DMGameMode.Instance.Generator.transform;
            doll.OwnerTeleport(start.TransformPoint(new Vector3(0f, 0.05f, 0.2f)), start.eulerAngles.y);
            doll.OwnerSetPitch(15f);
            yield return new WaitForSeconds(0.3f);
            int lamp = doll.Equipment.Item(0).effect is DMLampEffect ? 1 : 2;
            yield return UseSlot(lamp);
            Check(doll.GetComponent<DMDollLamp>().IsShining, "lamp_shines");
            yield return Capture("lamp");
            yield return UseSlot(3 - lamp);
            DMCart cart = DMValuable.All.OfType<DMCart>().FirstOrDefault();
            Check(cart != null, "cart_stands_there");
            if (cart != null)
            {
                DMValuable load = DMValuable.All.Where(v => v.CanExtract && v.MassKg <= 1f).First();
                load.Body.linearVelocity = Vector3.zero;
                load.Body.position = cart.transform.position + Vector3.up * 0.3f;
                load.transform.position = load.Body.position;
                Physics.SyncTransforms();
                yield return new WaitForSeconds(0.6f);
                Check(cart.LoadCount == 1, "cart_holds_the_load");
                yield return Capture("cart");
            }
            AddToStock(Gear<DMDecoyEffect>());
            DMLoadouts.Instance.ServerToggle(doll.OwnerClientId, Gear<DMLampEffect>());
            DMLoadouts.Instance.ServerToggle(doll.OwnerClientId, Gear<DMDecoyEffect>());
            yield return UseSlot(lamp);
            Check(Object.FindFirstObjectByType<DMDecoy>() != null, "decoy_is_thrown");
            yield return Capture("decoy");
        }

        public static void TakeOldThings()
        {
            ulong me = DMDoll.Local.OwnerClientId;
            for (int slot = 0; slot < DMLoadout.Slots; slot++)
            {
                int item = DMLoadouts.Instance.Of(me)[slot];
                if (item >= 0)
                {
                    DMLoadouts.Instance.ServerToggle(me, item);
                }
            }
            DMLoadouts.Instance.ServerToggle(me, Old("OldMop"));
            DMLoadouts.Instance.ServerToggle(me, Old("OldSlingshot"));
        }

        public IEnumerator UseOldMop()
        {
            Transform start = DMGameMode.Instance.Generator.transform;
            DMDoll.Local.OwnerTeleport(start.TransformPoint(new Vector3(0f, 0.05f, 0.2f)), start.eulerAngles.y);
            DMDoll.Local.OwnerSetPitch(20f);
            yield return new WaitForSeconds(0.3f);
            int before = DMValuable.All.Count(v => v is DMMop);
            yield return UseSlot(1);
            Check(DMValuable.All.Count(v => v is DMMop) == before + 1, "own_mop_stands_there");
            yield return Capture("own_mop");
        }

        public static int Old(string key) => Goods.FindIndex(g => g.name == "DMEquipment_" + key);
    }
}
