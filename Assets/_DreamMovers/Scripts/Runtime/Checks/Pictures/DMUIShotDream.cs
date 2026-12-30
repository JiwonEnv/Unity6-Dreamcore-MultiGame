using System.Collections;
using System.Linq;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>Pictures of playing: what the screen says in a dream.</summary>
    public class DMUIShotDream : DMUIShotPart
    {
        public DMUIShotDream(DMUIShots uishots) : base(uishots)
        {
        }

        /// <summary>A dream with a long list of tasks, a tool in the hand, something to look at and news.</summary>
        public IEnumerator Dream()
        {
            DMWorkshop workshop = DMWorkshop.Instance;
            const string Quest = "DMQuest_ShallowSleep";
            workshop.DebugBook.Save.reputation = 100;
            workshop.DebugBook.Save.offers[0].quest = Quest;
            workshop.DebugBook.Save.offers[0].seed = DMTaskSeed.With(workshop.Rules.questBoard.Quests.First(q => q.name == Quest), DMObjectiveKind.Defeat, DMObjectiveKind.Purify, DMObjectiveKind.Carry);
            workshop.DebugCommit();
            yield return null;
            // One wrapped cosmetic lies there.
            DMCosmeticExchange.Luck = 1000f;
            workshop.Depart(0);
            yield return new WaitUntil(() => DMOutGameUI.Instance != null && DMOutGameUI.Instance.LoadingVisible);
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(shots.Folder, "10g_loading_dream.png"));
            yield return new WaitUntil(() => DMGameState.Instance != null && DMGameState.Instance.RoundState == DMRoundState.Playing && DMDoll.Local != null);
            foreach (DMMonster monster in DMMonster.All)
            {
                monster.ThinkPaused = true;
            }
            yield return new WaitForSecondsRealtime(1f);
            yield return Capture("10h_dream");
            yield return WeatherLooks();
            var pad = new DMPadCheck();
            yield return pad.Play(DMOutGameUI.Instance);
            Report(pad.Problems);
            DMWheel.Instance.Scripted = new Vector2(80f, 0f);
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Capture("10o_emotes");
            DMWheel.Instance.Scripted = null;
            yield return null;
            yield return QuickTalk();
            DMDoll doll = DMDoll.Local;
            doll.Emote.Play(doll.Emote.Set.emotes.FindIndex(e => e != null && e.loops));
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Capture("10r_own_emote");
            doll.Emote.Stop();
            yield return new WaitForSecondsRealtime(0.6f);
            DMCosmeticPickup bundle = DMValuable.All.OfType<DMCosmeticPickup>().First();
            Vector3 home = bundle.transform.position;
            bundle.Body.isKinematic = true;
            bundle.ServerPlace(doll.EyePosition + doll.ViewRotation * Vector3.forward * 1.1f, doll.ViewRotation * Quaternion.Euler(-20f, 30f, 0f));
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("10n_bundle");
            bundle.ServerPlace(home, Quaternion.identity);
            yield return WindUp(doll);
            yield return PointOut(doll);
            yield return LastStanding(doll);
            yield return Quirks(doll);
            yield return Views(doll);
            yield return Captions(doll);
            yield return Learned(doll);
            yield return new DMUIShotRooms(shots).Rooms(doll);
            yield return Map(doll);
            DMPurifier box = DMHandTool.All<DMPurifier>().First();
            box.Tool.ServerPlace(doll.EyePosition + doll.ViewRotation * Vector3.forward * 0.7f, doll.ViewRotation);
            yield return Tap(new DMDollInput { Interact = true });
            DMValuable scared = DMFear.Scared[0].Item;
            Vector3 place = doll.EyePosition + doll.ViewRotation * Vector3.forward * 1.4f;
            scared.Body.isKinematic = true;
            scared.Body.position = place;
            scared.transform.position = place;
            Physics.SyncTransforms();
            // With news of a cosmetic beside it.
            DMCollection.Add(DMCosmeticDatabase.Current.cosmetics[3], DMCosmeticWay.Dream);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("10i_tool_and_card");
            // The tool in the hand and a wardrobe to hide in: two lines about keys at once.
            Vector3 before = doll.transform.position;
            float facing = doll.transform.eulerAngles.y;
            DMHidingSpot wardrobe = DMHidingSpot.All[0];
            doll.OwnerTeleport(wardrobe.transform.TransformPoint(new Vector3(0f, 0.05f, wardrobe.Size.z * 0.5f + 0.6f)), wardrobe.transform.eulerAngles.y + 180f);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("10j_hide_with_tool");
            doll.OwnerTeleport(before, facing);
            yield return new WaitForSecondsRealtime(0.5f);
        }

        /// <summary>The map machine down in the hand, held up, and with only the known rooms on it.</summary>
        IEnumerator Map(DMDoll doll)
        {
            var prefab = Unity.Netcode.NetworkManager.Singleton.NetworkConfig.Prefabs.Prefabs.First(p => p.Prefab.GetComponent<DMMapDevice>() != null).Prefab;
            var tool = Object.Instantiate(prefab, doll.EyePosition, Quaternion.identity).GetComponent<DMHandTool>();
            tool.NetworkObject.Spawn(true);
            doll.Grab.ServerGrab(tool, tool.transform.position);
            yield return new WaitForSecondsRealtime(0.6f);
            yield return Capture("10z_map_in_hand");
            doll.ScriptedInput = new DMDollInput { GrabPressed = true };
            yield return null;
            doll.ScriptedInput = new DMDollInput();
            yield return new WaitForSecondsRealtime(0.6f);
            yield return Capture("10z_map_open");
            DMMapSettings settings = DMGameState.Instance.Settings.map;
            settings.reveal = ScriptableObject.CreateInstance<DMMapRevealVisited>();
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Capture("10z_map_visited");
            settings.reveal = null;
            doll.Grab.ServerDropHeld();
            yield return new WaitForSecondsRealtime(0.2f);
            tool.NetworkObject.Despawn(true);
        }

        /// <summary>The same place in every weather there is.</summary>
        IEnumerator WeatherLooks()
        {
            foreach (DMDreamWeather weather in Weathers)
            {
                DMGameState.Instance.SetWeather(weather);
                yield return new WaitForSecondsRealtime(0.5f);
                yield return Capture($"10t_{weather.name}");
                yield return new WaitForSecondsRealtime(5.2f);
            }
            DMGameState.Instance.SetWeather(null);
        }

        /// <summary>The wheel of things to say, then the longest of them.</summary>
        IEnumerator QuickTalk()
        {
            DMWheel wheel = DMWheel.Instance;
            wheel.ScriptedPage = 1;
            wheel.Scripted = new Vector2(80f, 0f);
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Capture("10v_talk_wheel");
            wheel.Scripted = Vector2.zero;
            yield return null;
            wheel.Scripted = null;
            wheel.ScriptedPage = 0;
            yield return null;
            DMPhraseSet set = DMQuickTalk.Instance.Set;
            DMQuickTalk.Instance.Say(Enumerable.Range(0, set.phrases.Count).OrderByDescending(i => (set.At(i) ?? "").Length).First());
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Capture("10w_said");
        }

        /// <summary>The longest name there is among the antiques, pointed at.</summary>
        IEnumerator PointOut(DMDoll doll)
        {
            DMValuable item = DMValuable.All.Where(v => v.CanExtract).OrderByDescending(v => v.Title.Length).First();
            Vector3 home = item.transform.position;
            Quaternion turned = item.transform.rotation;
            item.ServerPlace(doll.EyePosition + doll.ViewRotation * Vector3.forward * 1.8f, doll.transform.rotation);
            item.Body.isKinematic = true;
            Physics.SyncTransforms();
            yield return Tap(new DMDollInput { Point = true });
            yield return Capture("10u_point");
            item.Body.isKinematic = false;
            item.ServerPlace(home, turned);
        }

        /// <summary>The last one up: the notice, a caught friend's place, and with the friend in the arms the way to the music box.</summary>
        IEnumerator LastStanding(DMDoll doll)
        {
            DMGameMode.Instance.Dolls.SpawnCottonBall(ulong.MaxValue - 1, doll.EyePosition + doll.transform.forward * 5f + doll.transform.right * 3.5f, 0f, default);
            DMLastStanding.Forced = true;
            yield return new WaitForSecondsRealtime(0.6f);
            yield return Capture("10y_last_standing");
            DMLastStanding.Forced = false;
            DMCottonBall ball = DMCottonBall.Balls[0];
            Vector3 before = doll.transform.position;
            float facing = doll.transform.eulerAngles.y;
            doll.OwnerTeleport(DMExtractionZone.Instance.transform.position + doll.transform.forward * 4f, facing);
            yield return new WaitForSecondsRealtime(0.3f);
            ball.ServerPlace(doll.EyePosition + doll.ViewRotation * Vector3.forward * 1.4f, Quaternion.identity);
            Physics.SyncTransforms();
            doll.Grab.ServerGrab(ball, ball.transform.position);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("10z_carry_friend");
            doll.Grab.ServerDropHeld();
            ball.NetworkObject.Despawn(true);
            doll.OwnerTeleport(before, facing);
            yield return new WaitForSecondsRealtime(0.5f);
        }

        /// <summary>One that shines in the hand (the longest card there is without a weight), another on the floor.</summary>
        IEnumerator Quirks(DMDoll doll)
        {
            DMValuable held = DMValuable.All.First(v => v.CanThrow && v.CanExtract && !v.IsScared && v.MassKg < doll.Grab.MaxLiftKg && v.GetComponent<DMQuirky>() != null);
            var quirky = held.GetComponent<DMQuirky>();
            Vector3 home = held.transform.position;
            Quaternion turned = held.transform.rotation;
            held.ServerPlace(doll.EyePosition + doll.ViewRotation * Vector3.forward * 1.4f, doll.transform.rotation);
            doll.Grab.ServerGrab(held, held.transform.position);
            foreach (DMQuirk quirk in quirky.Set.quirks)
            {
                quirky.ServerChange(quirk);
                yield return new WaitForSecondsRealtime(0.4f);
                yield return Capture($"10w_{quirk.name.ToLowerInvariant()}");
            }
            quirky.ServerChange(null);
            doll.Grab.ServerDropHeld();
            held.ServerPlace(home, turned);
            yield return new WaitForSecondsRealtime(0.3f);
        }

        /// <summary>Something too heavy for one on the thread, about to be thrown: the longest card, the ring and the dotted path.</summary>
        IEnumerator WindUp(DMDoll doll)
        {
            DMValuable heavy = DMValuable.All.First(v => v.CanThrow && v.CanExtract && v.MassKg > doll.Grab.MaxLiftKg);
            Vector3 home = heavy.transform.position;
            Quaternion turned = heavy.transform.rotation;
            heavy.ServerPlace(doll.transform.position + doll.transform.forward * 1.8f + Vector3.up * (heavy.Size.y * 0.5f + 0.05f), doll.transform.rotation);
            doll.Grab.ServerGrab(heavy, heavy.GetComponentInChildren<Collider>().ClosestPoint(doll.EyePosition));
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Tap(new DMDollInput { ThrowPressed = true });
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("10s_throw");
            doll.Grab.ServerDropHeld();
            heavy.ServerPlace(home, turned);
            yield return new WaitForSecondsRealtime(0.3f);
        }

        /// <summary>The widest and the narrowest view there is to choose.</summary>
        IEnumerator Views(DMDoll doll)
        {
            float was = DMSettings.Current.fieldOfView;
            foreach (float degrees in new[] { DMScreenSettings.Current.widestView, DMScreenSettings.Current.narrowestView })
            {
                DMSettings.Current.fieldOfView = degrees;
                yield return null;
                yield return Capture($"10x_view_{degrees:0}");
            }
            DMSettings.Current.fieldOfView = was;
        }

        /// <summary>As many sound captions as fit at once, from all sides.</summary>
        IEnumerator Captions(DMDoll doll)
        {
            bool was = DMSettings.Current.soundCaptions;
            DMSettings.Current.soundCaptions = true;
            Vector3 eye = doll.EyePosition;
            DMSounds.Play(DMSoundCue.BumpHeavy, eye - doll.transform.forward * 5f);
            DMSounds.Play(DMSoundCue.Break, eye - doll.transform.right * 5f);
            DMSounds.Play(DMSoundCue.HorseStep, eye + (doll.transform.forward + doll.transform.right) * 4f);
            DMSounds.Play(DMSoundCue.MonsterDoubt, eye + doll.transform.forward * 5f);
            yield return Capture("10v_captions");
            DMSettings.Current.soundCaptions = was;
        }

        /// <summary>The monsters catch on to a trick.</summary>
        IEnumerator Learned(DMDoll doll)
        {
            for (int i = 0; i < 20 && DMLearning.Level(DMTrick.Striking) == 0; i++)
            {
                DMLearning.Saw(DMTrick.Striking, doll.transform.position);
            }
            yield return Capture("10w_learned");
            // Knowing them all, and wearing what goes with it.
            foreach (DMLesson lesson in DMLearning.Instance.Settings.lessons)
            {
                float rest = lesson.restSeconds;
                lesson.restSeconds = 0f;
                for (int i = 0; i < 20 && DMLearning.Level(lesson.trick) == 0; i++)
                {
                    DMLearning.Saw(lesson.trick, doll.transform.position);
                }
                lesson.restSeconds = rest;
            }
            DMMonster butler = DMMonster.All.OfType<DMButler>().First();
            DMMonster horse = DMMonster.All.OfType<DMBellHorse>().First();
            Vector3 horseHome = horse.transform.position;
            Vector3 before = doll.transform.position;
            float facing = doll.transform.eulerAngles.y;
            // In the butler's own room: the entrance is out of bounds for it.
            Transform stage = butler.transform;
            horse.ServerPlace(stage.position + stage.right * 1.7f, stage.eulerAngles.y - 50f);
            doll.OwnerTeleport(stage.position + stage.forward * 2.8f + stage.right * 0.8f, stage.eulerAngles.y + 180f);
            yield return new WaitForSecondsRealtime(1f);
            yield return Capture("10x_worn");
            yield return Noticed(doll, butler);
            doll.OwnerTeleport(before, facing);
            horse.ServerPlace(horseHome, facing);
            yield return new WaitForSecondsRealtime(0.3f);
        }

        /// <summary>The butler behind the doll is about to spot it: which way that is, around the crosshair.</summary>
        IEnumerator Noticed(DMDoll doll, DMMonster butler)
        {
            doll.OwnerTeleport(doll.transform.position, butler.transform.eulerAngles.y + 50f);
            Vector3 toward = doll.transform.position - butler.transform.position;
            butler.ServerPlace(butler.transform.position, Quaternion.LookRotation(toward).eulerAngles.y);
            yield return new WaitForSecondsRealtime(0.3f);
            butler.ThinkPaused = false;
            float until = Time.realtimeSinceStartup + 6f;
            yield return new WaitUntil(() => butler.NoticeOf(doll.OwnerClientId) > 0.4f || Time.realtimeSinceStartup > until);
            butler.ThinkPaused = true;
            yield return Capture("10x_noticed");
            // It forgets about it again, or its mark stays in every picture from here on.
            Vector3 stood = butler.transform.position;
            float faced = butler.transform.eulerAngles.y;
            doll.OwnerTeleport(DMGameMode.Instance.Generator.transform.position + Vector3.up * 0.05f, 0f);
            butler.ThinkPaused = false;
            until = Time.realtimeSinceStartup + 40f;
            yield return new WaitUntil(() => (butler.State == DMMonsterState.Patrol && ((DMButler)butler).Suspicion <= 0f) || Time.realtimeSinceStartup > until);
            butler.ThinkPaused = true;
            butler.ServerPlace(stood, faced);
        }
    }
}
