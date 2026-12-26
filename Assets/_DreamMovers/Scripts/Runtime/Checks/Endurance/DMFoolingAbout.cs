using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;

namespace DreamMovers
{
    /// <summary>
    /// This machine's own doll does things at random, as a player would who tries every key: walks about, grabs, throws,
    /// hides, talks, takes pictures. The same dice give the same doings.
    /// </summary>
    public class DMFoolingAbout
    {
        readonly System.Random dice;
        readonly Action<string> fail;

        /// <summary>For the log, when something goes wrong meanwhile.</summary>
        public string Doing { get; private set; } = "";

        public DMFoolingAbout(System.Random dice, Action<string> fail)
        {
            this.dice = dice;
            this.fail = fail;
        }

        static DMDoll Doll => DMDoll.Local;

        public bool Chance(double of) => dice.NextDouble() < of;

        public float Between(float least, float most) => Mathf.Lerp(least, most, (float)dice.NextDouble());

        /// <summary>One thing, whatever it is; over within a few seconds.</summary>
        public IEnumerator DoSomething()
        {
            if (Doll == null)
            {
                yield break;
            }
            if (Doll.IsHiding)
            {
                Doing = "climbing out of a wardrobe";
                yield return new WaitForSeconds(Between(0.2f, 2f));
                yield return Press(new DMDollInput { Interact = true });
                yield break;
            }
            switch (dice.Next(12))
            {
                case 0 when DMHidingSpot.All.Count > 0:
                    DMHidingSpot spot = DMHidingSpot.All[dice.Next(DMHidingSpot.All.Count)];
                    GoTo(spot.transform.position + spot.transform.forward * 1.2f, spot.transform.position);
                    Doing = "climbing into a wardrobe";
                    yield return Press(new DMDollInput { Interact = true });
                    break;
                case 1:
                    yield return Press(new DMDollInput { Pocket = dice.Next(1, 5) });
                    break;
                case 2:
                    yield return Press(new DMDollInput { UseSlot = dice.Next(1, 3) });
                    break;
                case 3:
                    yield return Press(new DMDollInput { Drop = true });
                    break;
                case 9:
                    yield return Press(new DMDollInput { Point = true });
                    break;
                case 10:
                    Doing = "talking or an emote";
                    if (Chance(0.5))
                    {
                        DMQuickTalk.Instance.Say(dice.Next(DMQuickTalk.Instance.Set.phrases.Count));
                    }
                    else if (Doll.Emote.Set != null && Doll.Emote.Set.emotes.Count > 0)
                    {
                        Doll.Emote.Play(dice.Next(Doll.Emote.Set.emotes.Count));
                    }
                    yield return new WaitForSeconds(Between(0.1f, 1f));
                    break;
                case 11:
                    Doing = "flying the camera for a picture";
                    yield return FlyCamera();
                    break;
                case 4 when Doll.Grab.HeldValuable != null:
                    Doing = "throwing";
                    yield return Press(new DMDollInput { ThrowPressed = true });
                    yield return new WaitForSeconds(Between(0f, 1f));
                    yield return Press(new DMDollInput { ThrowReleased = true });
                    break;
                default:
                    if (Doll.Grab.HeldValuable == null && DMValuable.All.Count > 0)
                    {
                        DMValuable item = DMValuable.All[dice.Next(DMValuable.All.Count)];
                        if (!item.IsPocketed && !item.IsExtracted)
                        {
                            GoTo(item.transform.position + Quaternion.Euler(0f, Between(0f, 360f), 0f) * Vector3.forward * (item.Size.z * 0.5f + 0.7f), item.transform.position);
                            yield return Press(Chance(0.3) ? new DMDollInput { Interact = true } : new DMDollInput { GrabPressed = true });
                        }
                    }
                    if (Doll == null)
                    {
                        break;
                    }
                    Doing = "walking about with " + (Doll.Grab.HeldValuable != null ? Doll.Grab.HeldValuable.name : "nothing");
                    yield return Wander(Between(0.8f, 3f));
                    if (Doll != null && Chance(0.6))
                    {
                        yield return Press(Chance(0.5) ? new DMDollInput { GrabPressed = true } : new DMDollInput { GrabReleased = true });
                    }
                    break;
            }
        }

        /// <summary>From the pause screen and back into play, which stands still meanwhile.</summary>
        IEnumerator FlyCamera()
        {
            DMOutGameUI ui = DMOutGameUI.Instance;
            DMPhotoCamera camera = DMViewCamera.Instance.Photo;
            ui.OpenPause();
            ui.Show(DMOutGameScreen.Photo);
            camera.Scripted = new DMPhotoInput { Move = new Vector2(Between(-1f, 1f), Between(-1f, 1f)), Rise = Between(-1f, 1f), Look = new Vector2(Between(-3f, 3f), 0f), Fast = Chance(0.5) };
            yield return new WaitForSecondsRealtime(Between(0.2f, 1f));
            if (ui == null || camera == null)
            {
                // The room ended meanwhile, and the scene with it.
                yield break;
            }
            camera.Scripted = null;
            ui.Resume();
            yield return null;
            yield return null;
            if (camera != null && ui != null && (Time.timeScale != 1f || camera.IsOpen))
            {
                fail($"play did not go on after a picture: time {Time.timeScale}, camera {(camera.IsOpen ? "still away" : "back")}");
            }
        }

        static void GoTo(Vector3 place, Vector3 lookAt)
        {
            if (!NavMesh.SamplePosition(place, out NavMeshHit free, 1.5f, NavMesh.AllAreas))
            {
                return;
            }
            Vector3 to = lookAt - (free.position + Vector3.up * 0.9f);
            Doll.OwnerTeleport(free.position + Vector3.up * 0.05f, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
            Doll.OwnerSetPitch(-Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg);
        }

        public static IEnumerator Press(DMDollInput input)
        {
            yield return new WaitForSeconds(0.15f);
            if (Doll == null)
            {
                yield break;
            }
            Doll.ScriptedInput = input;
            yield return null;
            if (Doll != null)
            {
                Doll.ScriptedInput = new DMDollInput();
            }
            yield return new WaitForSeconds(0.15f);
        }

        IEnumerator Wander(float time)
        {
            var move = new Vector2(Between(-0.5f, 0.5f), 1f);
            float turn = Between(-120f, 120f);
            bool sprint = Chance(0.5);
            bool crouch = !sprint && Chance(0.3);
            bool rotate = Chance(0.2);
            float reach = Between(-1f, 1f);
            for (float until = Time.time + time; Time.time < until && Doll != null;)
            {
                Doll.ScriptedInput = new DMDollInput
                {
                    Move = move, Look = new Vector2(turn * Time.deltaTime, 0f), Sprint = sprint, Crouch = crouch, Rotate = rotate,
                    HoldDistance = reach * Time.deltaTime, Jump = Chance(0.02)
                };
                yield return null;
            }
            if (Doll != null)
            {
                Doll.ScriptedInput = new DMDollInput();
            }
        }
    }
}
