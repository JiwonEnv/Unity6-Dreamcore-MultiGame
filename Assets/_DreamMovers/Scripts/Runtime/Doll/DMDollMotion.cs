using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// What friends see of a doll: the head looks where its player looks and tips back as they speak, the body rocks from
    /// foot to foot as it walks. Every machine works it out from what it has already (the synced view, the position, the
    /// voice it plays), so it sends nothing. A stand-in until the real model brings its own walk.
    /// </summary>
    public class DMDollMotion
    {
        /// <summary>Slower than this it is being nudged, not walking (m/s).</summary>
        const float Walking = 0.3f;
        const float EasePerSecond = 14f;
        /// <summary>A voice opens at once and dies away slower, or the head only trembles.</summary>
        const float VoiceFallPerSecond = 6f;

        readonly Transform doll;
        readonly DMDollBody body;
        readonly DMDollSettings settings;
        readonly DMStride steps;
        bool leftFoot;
        float swing;
        float look;
        float voice;
        /// <summary>How far it has popped up since it appeared, 0..1.</summary>
        float popped;

        /// <summary>Degrees the head is tipped, down is positive (tests).</summary>
        public float HeadPitch { get; private set; }
        /// <summary>Degrees the body leans to a side (tests).</summary>
        public float Rock { get; private set; }

        /// <summary>How big it is while it pops up, then 1 (tests).</summary>
        public float Size { get; private set; } = 1f;

        /// <summary>It is there from now on: it pops up from the floor.</summary>
        public void Appear()
        {
            popped = settings.popSeconds > 0f ? 0f : 1f;
            Grow();
        }

        /// <summary>Quickly past its size and back to it.</summary>
        void Grow()
        {
            float left = popped - 1f;
            Size = 1f + (settings.popSpring + 1f) * left * left * left + settings.popSpring * left * left;
            body.Grow(Mathf.Max(Size, 0.01f));
        }

        public DMDollMotion(Transform doll, DMDollBody body, DMDollSettings settings)
        {
            this.doll = doll;
            this.body = body;
            this.settings = settings;
            steps = new DMStride(settings.rockStride);
            popped = 1f;
        }

        /// <param name="viewPitch">Where its player looks, down is positive.</param>
        /// <param name="loudness">How loud its player speaks, 0..1.</param>
        /// <param name="emote">On top of it, from what its player plays.</param>
        public void Move(float viewPitch, float loudness, in DMDollPose emote, float deltaTime)
        {
            if (popped < 1f)
            {
                popped = Mathf.Min(1f, popped + deltaTime / settings.popSeconds);
                Grow();
            }
            if (steps.Step(doll.position, deltaTime))
            {
                leftFoot = !leftFoot;
            }
            float ease = 1f - Mathf.Exp(-EasePerSecond * deltaTime);
            swing = Mathf.Lerp(swing, steps.Speed > Walking ? Mathf.Clamp01(steps.Speed / settings.walkSpeed) : 0f, ease);
            look = Mathf.Lerp(look, Mathf.Clamp(viewPitch, -settings.headUp, settings.headDown), ease);
            voice = Mathf.Max(loudness, Mathf.Lerp(voice, loudness, 1f - Mathf.Exp(-VoiceFallPerSecond * deltaTime)));

            float step = Mathf.Sin(steps.Phase * Mathf.PI) * swing;
            HeadPitch = look - voice * settings.talkTip;
            Rock = (leftFoot ? step : -step) * settings.rock;
            body.Pose(new DMDollPose { headPitch = HeadPitch, lean = Rock, lift = step * settings.hop } + emote);
        }
    }
}
