using UnityEngine;
using UnityEngine.InputSystem;

namespace DreamMovers
{
    /// <summary>
    /// Shakes the gamepad when this player is caught and when something breaks near them, and at nothing else. Only while the gamepad is
    /// what they play with. How strong and how long: <see cref="DMPadSettings"/>; on or off and how much of it: <see cref="DMSettings"/>.
    /// </summary>
    public static class DMPadRumble
    {
        static DMRumble shake;
        static float share;
        static float startedAt;
        /// <summary>The gamepad that is shaking, null when none is.</summary>
        static Gamepad pad;

        /// <summary>How strong the stronger motor runs right now, 0..1.</summary>
        public static float Strength { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Stop();
            InputSystem.onAfterUpdate -= Run;
            InputSystem.onAfterUpdate += Run;
            Application.quitting -= Stop;
            Application.quitting += Stop;
            Application.focusChanged -= OnFocus;
            Application.focusChanged += OnFocus;
        }

        /// <summary>This player was caught.</summary>
        public static void Caught() => Play(DMPadSettings.Current.caught, 1f);

        /// <summary>Something broke here: the nearer, the stronger.</summary>
        public static void Broke(Vector3 at)
        {
            if (DMDoll.Local != null)
            {
                float far = Vector3.Distance(DMDoll.Local.transform.position, at);
                Play(DMPadSettings.Current.broke, 1f - far / DMPadSettings.Current.brokeRange);
            }
        }

        /// <summary>Shakes with this share (0..1) of the strength. A weaker one never cuts a stronger one short.</summary>
        static void Play(DMRumble next, float part)
        {
            DMSettings settings = DMSettings.Current;
            part = settings.padRumble ? Mathf.Clamp01(part) * settings.padRumbleStrength : 0f;
            float strength = Mathf.Max(next.low, next.high) * part;
            if (!DMLastInput.IsPad || Gamepad.current == null || next.seconds <= 0f || strength <= Strength)
            {
                return;
            }
            if (pad != Gamepad.current)
            {
                Stop();
            }
            pad = Gamepad.current;
            shake = next;
            share = part;
            startedAt = Time.unscaledTime;
            Run();
        }

        static void Run()
        {
            if (pad == null)
            {
                return;
            }
            float left = 1f - (Time.unscaledTime - startedAt) / shake.seconds;
            if (left <= 0f || !pad.added || !DMLastInput.IsPad)
            {
                Stop();
                return;
            }
            Strength = Mathf.Max(shake.low, shake.high) * share * left;
            pad.SetMotorSpeeds(shake.low * share * left, shake.high * share * left);
        }

        /// <summary>A motor runs on until it is told to stop, also after the game is closed.</summary>
        static void Stop()
        {
            if (pad != null && pad.added)
            {
                pad.SetMotorSpeeds(0f, 0f);
            }
            pad = null;
            Strength = 0f;
        }

        static void OnFocus(bool focused)
        {
            if (!focused)
            {
                Stop();
            }
        }
    }
}
