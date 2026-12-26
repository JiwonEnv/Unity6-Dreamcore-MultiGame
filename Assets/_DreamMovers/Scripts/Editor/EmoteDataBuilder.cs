using UnityEngine;

namespace DreamMovers.Editor
{
    /// <summary>
    /// Eight stand-ins for the emote wheel (Data/Emotes): which emotes there will be is not decided yet, so they are only
    /// numbered and move in simple ways. As with the other data, an asset that exists is never touched.
    /// </summary>
    public static class EmoteDataBuilder
    {
        const string Folder = GameDataBuilder.Folder + "/Emotes";

        public static DMEmoteSet Set() => GameDataBuilder.Get<DMEmoteSet>(Folder + "/DMEmoteSet_Default.asset", set =>
        {
            set.emotes.Add(Emote(1, 1.2f, false, Move(DMEmotePart.HeadPitch, 26f, 0f, 1f, 0f, 1f, 0f)));
            set.emotes.Add(Emote(2, 1.2f, false, Move(DMEmotePart.HeadTurn, 34f, 0f, 1f, -1f, 1f, -1f, 0f)));
            set.emotes.Add(Emote(3, 1.2f, false, Move(DMEmotePart.Lift, 0.35f, 0f, 1f, 0f, 1f, 0f)));
            set.emotes.Add(Emote(4, 1f, false, Move(DMEmotePart.Turn, 360f, 0f, 1f)));
            set.emotes.Add(Emote(5, 1.4f, true, Move(DMEmotePart.Lean, 16f, 0f, 1f, 0f, -1f, 0f)));
            set.emotes.Add(Emote(6, 1.8f, false, Move(DMEmotePart.Bow, 42f, 0f, 1f, 1f, 0f)));
            set.emotes.Add(Emote(7, 0.24f, true, Move(DMEmotePart.Lean, 4f, 0f, 1f, 0f, -1f, 0f)));
            set.emotes.Add(Emote(8, 2.2f, false, Move(DMEmotePart.Lean, 82f, 0f, 1f, 1f, 1f, 0f)));
        });

        static DMEmote Emote(int number, float seconds, bool loops, params DMEmoteMove[] moves) =>
            GameDataBuilder.Get<DMEmote>($"{Folder}/DMEmote_{number}.asset", emote =>
            {
                emote.displayName = $"몸짓 {number}";
                emote.seconds = seconds;
                emote.loops = loops;
                emote.moves.AddRange(moves);
            });

        /// <summary>Through these values, evenly spread over the emote.</summary>
        static DMEmoteMove Move(DMEmotePart part, float amount, params float[] values)
        {
            var curve = new AnimationCurve();
            for (int i = 0; i < values.Length; i++)
            {
                // Flat at every value: slow there, fast in between.
                curve.AddKey(new Keyframe(i / (values.Length - 1f), values[i], 0f, 0f));
            }
            return new DMEmoteMove { part = part, amount = amount, curve = curve };
        }
    }
}
