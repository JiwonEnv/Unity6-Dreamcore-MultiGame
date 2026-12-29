using System.Collections;
using ProcLevelGen;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>Pictures of what is special about some rooms.</summary>
    public class DMUIShotRooms : DMUIShotPart
    {
        public DMUIShotRooms(DMUIShots uishots) : base(uishots)
        {
        }

        /// <summary>A desk as one stands before it, and the room from under it.</summary>
        IEnumerator UnderDesk(DMDoll doll)
        {
            PLGGenerator map = DMLevelSync.Map;
            int room = map.Layout.Modules.FindIndex(m => !m.Removed && map.Modules[m.Def].Desks.Count > 0);
            if (room < 0)
            {
                yield break;
            }
            Pose at = map.GetModulePose(room);
            PLGDesk desk = map.Modules[map.Layout.Modules[room].Def].Desks[0];
            Vector3 front = at.position + at.rotation * PLGSpace.ToUnity(desk.Center + new Vector2(0f, desk.Size.y * 0.5f + 120f));
            Vector3 under = at.position + at.rotation * PLGSpace.ToUnity(desk.Center);
            float toward = Quaternion.LookRotation(under - front).eulerAngles.y;
            doll.OwnerTeleport(front + Vector3.up * 0.05f, toward);
            yield return new WaitForSecondsRealtime(0.6f);
            yield return Capture("10z_desk");
            DMDollInput? before = doll.ScriptedInput;
            doll.ScriptedInput = new DMDollInput { Crouch = true };
            yield return new WaitForSecondsRealtime(0.4f);
            doll.OwnerTeleport(under + Vector3.up * 0.05f, toward + 180f);
            yield return new WaitForSecondsRealtime(0.6f);
            yield return Capture("10z_under_desk");
            doll.OwnerTeleport(front + Vector3.up * 0.05f, toward);
            doll.ScriptedInput = before;
            yield return new WaitForSecondsRealtime(0.4f);
        }

        /// <summary>The carousel, and a room that says something under its name. The doll comes back afterwards.</summary>
        public IEnumerator Rooms(DMDoll doll)
        {
            Vector3 before = doll.transform.position;
            float facing = doll.transform.eulerAngles.y;
            Transform carousel = DMCarousel.Current.transform;
            doll.OwnerTeleport(carousel.position + carousel.rotation * new Vector3(6.2f, 0.05f, 2f), carousel.eulerAngles.y - 108f);
            yield return new WaitForSecondsRealtime(3.5f);
            yield return Capture("10y_carousel");
            DMPlaces.TryFindRoom(DMLevelSync.Map, "GlassGallery", out Pose gallery);
            doll.OwnerTeleport(gallery.position + Vector3.up * 0.05f, facing);
            yield return new WaitForSecondsRealtime(1f);
            yield return Capture("10z_room_note");
            DMPlaces.TryFindRoom(DMLevelSync.Map, "Chapel", out Pose chapel);
            doll.OwnerTeleport(chapel.position + chapel.rotation * new Vector3(-2.5f, 0.05f, -2.5f), chapel.rotation.eulerAngles.y + 45f);
            yield return new WaitForSecondsRealtime(1f);
            yield return Capture("10z_room_dark");
            DMPlaces.TryFindRoom(DMLevelSync.Map, "ClockStudy", out Pose study);
            doll.OwnerTeleport(study.position + study.rotation * new Vector3(0f, 0.05f, 0f), study.rotation.eulerAngles.y + 20f);
            yield return new WaitForSecondsRealtime(1f);
            yield return Capture("10z_room_study");
            DMClockRoomSettings usual = DMGameState.Instance.Settings.clockRoom;
            DMClockRoomSettings striking = Object.Instantiate(usual);
            striking.seconds = striking.every;
            DMClockRoom.PutIn(DMLevelSync.Map, striking);
            yield return new WaitForSecondsRealtime(1f);
            yield return Capture("10z_room_striking");
            DMClockRoom.PutIn(DMLevelSync.Map, usual);
            Object.Destroy(striking);
            DMPlaces.TryFindRoom(DMLevelSync.Map, "TeacupParlor", out Pose parlor);
            doll.OwnerTeleport(parlor.position + parlor.rotation * new Vector3(-2f, 0.05f, -2f), parlor.rotation.eulerAngles.y + 45f);
            yield return new WaitForSecondsRealtime(1f);
            yield return Capture("10z_room_parlor");
            yield return UnderDesk(doll);
            DMPlaces.TryFindRoom(DMLevelSync.Map, "AtticBedroom", out Pose attic);
            doll.OwnerTeleport(attic.position + attic.rotation * new Vector3(-2f, 0.05f, -3f), attic.rotation.eulerAngles.y + 45f);
            yield return new WaitForSecondsRealtime(1f);
            yield return Capture("10z_room_attic");
            if (DMWallWords.Current != null && DMWallWords.Current.Written.Count > 0)
            {
                Transform words = DMWallWords.Current.Written[0].transform;
                Vector3 stand = words.position - words.forward * 2.2f;
                doll.OwnerTeleport(new Vector3(stand.x, words.position.y - DMGameState.Instance.Settings.wallWords.height + 0.05f, stand.z), words.eulerAngles.y);
                yield return new WaitForSecondsRealtime(1f);
                yield return Capture("10z_wall_words");
            }
            doll.OwnerTeleport(before, facing);
            yield return new WaitForSecondsRealtime(3.5f);
        }
    }
}
