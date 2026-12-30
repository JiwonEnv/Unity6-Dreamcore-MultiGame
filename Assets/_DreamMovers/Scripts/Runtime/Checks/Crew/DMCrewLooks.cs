using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>What stands on the screen beside things and friends.</summary>
    public class DMCrewLooks : DMCrewPart
    {
        public DMCrewLooks(DMCrewTest test) : base(test)
        {
        }

        /// <summary>Two friends beside each other: two names. One behind the other: only the nearer one's. Needs a window.</summary>
        public IEnumerator LookAtNames()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                yield break;
            }
            Transform hall = DMGameMode.Instance.Generator.transform;
            var names = Object.FindAnyObjectByType<DMNameTags>();
            List<DMDoll> friends = DMDoll.All.Where(d => !d.IsOwner).ToList();
            DMDoll.Local.ServerTeleport(hall.TransformPoint(new Vector3(0f, 0.05f, 0f)), hall.eulerAngles.y);
            for (int i = 0; i < friends.Count; i++)
            {
                friends[i].ServerTeleport(hall.TransformPoint(new Vector3(-0.7f + 1.4f * i, 0.05f, 2.8f)), hall.eulerAngles.y + 180f);
            }
            yield return new WaitForSeconds(1f);
            Check(names.ShownCount == friends.Count, "names_side_by_side", $"{names.ShownCount} of {friends.Count}");
            yield return Shoot("05_names_side_by_side");
            for (int i = 0; i < friends.Count; i++)
            {
                friends[i].ServerTeleport(hall.TransformPoint(new Vector3(0f, 0.05f, 2.8f + 0.8f * i)), hall.eulerAngles.y + 180f);
            }
            yield return new WaitForSeconds(1f);
            yield return Shoot("06_names_in_a_row");
            Check(names.ShownCount == 1, "nearer_name_only", $"{names.ShownCount}");
            yield return LookAtTagBehind(friends[0], hall);
            StepAway();
            yield return new WaitForSeconds(1f);
        }

        /// <summary>An antique behind a friend keeps its name to itself until the friend steps aside. Needs a window.</summary>
        IEnumerator LookAtTagBehind(DMDoll friend, Transform hall)
        {
            var hud = Object.FindAnyObjectByType<DMHudView>();
            // One the dream asks for: the others have no tag (their worth is not told). The smallest: a tall one stands under the
            // crosshair, and what is aimed at has the card instead.
            DMValuable item = DMValuable.All.Where(v => State.Wants(v) && v.CanExtract && v.NumHolders == 0).OrderBy(v => v.Size.y).First();
            item.Body.position = hall.TransformPoint(new Vector3(0f, item.Size.y * 0.5f + 0.02f, 2.6f));
            item.Body.linearVelocity = Vector3.zero;
            friend.ServerTeleport(hall.TransformPoint(new Vector3(0f, 0.05f, 1.6f)), hall.eulerAngles.y + 180f);
            yield return new WaitForSeconds(0.7f);
            Check(!hud.HasTag(item), "no_tag_through_a_friend");
            yield return Shoot("07_tag_behind_friend");
            friend.ServerTeleport(hall.TransformPoint(new Vector3(-1.1f, 0.05f, 2.2f)), hall.eulerAngles.y + 180f);
            yield return new WaitForSeconds(0.7f);
            Check(hud.HasTag(item), "tag_beside_a_friend");
            yield return Shoot("08_tag_beside_friend");
        }

        /// <summary>The host carries one antique onto the music box and lets go, with another cracking beside it: what the HUD says.</summary>
        public IEnumerator HandOverByHand()
        {
            Transform box = DMExtractionZone.Instance.transform;
            Transform hall = DMGameMode.Instance.Generator.transform;
            DMDoll host = DMDoll.Local;
            Vector3 stand = box.position + box.forward * 3f;
            stand.y = hall.position.y + 0.05f;
            Vector3 to = box.position - stand;
            host.ServerTeleport(stand, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
            yield return new WaitForSeconds(0.5f);
            List<DMValuable> small = DMValuable.All.Where(v => v.CanExtract && !(v is DMCottonBall) && v.MassKg <= 5f && !v.IsSturdy).OrderBy(v => v.CurrentValue).Take(2).ToList();
            DMValuable item = small[0];
            Vector3 ahead = host.ViewRotation * Vector3.forward;
            Put(item, host.EyePosition + ahead);
            Check(host.Grab.ServerGrab(item, item.GetComponentInChildren<Collider>().ClosestPoint(host.EyePosition)), "host_holds_an_antique", item.DisplayName);
            host.Grab.ServerSetHoldDistance(1f);
            yield return new WaitForSeconds(0.5f);
            yield return Snap("08_in_hand");
            host.Grab.ServerSetHoldDistance(2.4f);
            yield return Expect(() => DMExtractionZone.Instance.Contains(item.transform.position), 5f, "held_over_the_music_box");
            yield return new WaitForSeconds(0.3f);
            yield return Snap("09_let_go");
            int before = State.CollectedValue;
            host.Grab.ServerDropHeld();
            yield return Expect(() => State.CollectedValue > before, 5f, "delivered_by_letting_go");
            Vector3 side = Vector3.Cross(Vector3.up, ahead);
            Put(small[1], stand + ahead * 1.6f + side * 1.2f + Vector3.up * 0.9f);
            yield return null;
            small[1].GetComponent<DMBreakable>().ServerCrack(small[1].GetComponent<DMBreakable>().CrackSpeed);
            yield return new WaitForSeconds(0.4f);
            yield return Snap("10_delivered_and_cracked");
            StepAway();
        }
    }
}
