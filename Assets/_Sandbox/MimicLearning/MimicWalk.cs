using System;
using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers.Sandbox
{
    /// <summary>Lets somebody walk about in a room and writes down what they saw and did, and how it looks from outside.</summary>
    public class MimicWalk
    {
        const float Radius = 0.3f;

        public readonly List<float[]> Inputs = new List<float[]>();
        public readonly List<MimicStep> Steps = new List<MimicStep>();
        public int Bumps { get; private set; }
        readonly float[] turns = new float[MimicStep.Turns.Length];
        int stops;
        int still;
        float meters;

        public float Minutes => Steps.Count * MimicStep.Seconds / 60f;
        public float StillPart => (float)still / Steps.Count;
        /// <summary>How long they stand still at a time.</summary>
        public float StopSeconds => stops > 0 ? still * MimicStep.Seconds / stops : 0f;
        public float MetersPerMinute => meters / Minutes;
        public float BumpsPerMinute => Bumps / Minutes;

        /// <summary>Steps in a room; decide is given what they sense, where they are and where they face.</summary>
        public void Go(MimicRoom room, int steps, System.Random random, Func<float[], Vector2, float, MimicStep> decide)
        {
            var senses = new MimicSenses();
            Vector2 at = room.FreePlace(random);
            float yaw = (float)random.NextDouble() * 360f;
            bool wasStill = false;
            for (int i = 0; i < steps; i++)
            {
                var input = new float[MimicSenses.Size];
                senses.Write(input, angle => room.Distance(at, yaw + angle));
                MimicStep step = decide(input, at, yaw);
                Inputs.Add(input);
                Steps.Add(step);
                senses.Did(step);

                yaw += MimicStep.Turns[step.Turn] * MimicStep.Seconds;
                Vector2 move = MimicRoom.Direction(yaw) * (MimicStep.Speeds[step.Speed] * MimicStep.Seconds);
                Vector2 before = at;
                // Along the wall when it cannot go through, as a doll slides.
                if (room.IsFree(at + move, Radius))
                {
                    at += move;
                }
                else
                {
                    Bumps++;
                    at = room.IsFree(at + new Vector2(move.x, 0f), Radius) ? at + new Vector2(move.x, 0f)
                        : room.IsFree(at + new Vector2(0f, move.y), Radius) ? at + new Vector2(0f, move.y) : at;
                }
                meters += (at - before).magnitude;
                turns[step.Turn]++;
                bool stands = step.Speed == 0;
                still += stands ? 1 : 0;
                stops += stands && !wasStill ? 1 : 0;
                wasStill = stands;
            }
        }

        /// <summary>0: turns their head as often and as fast as the other; 1: nothing in common.</summary>
        public float TurnsUnlike(MimicWalk other)
        {
            float apart = 0f;
            for (int i = 0; i < turns.Length; i++)
            {
                apart += Mathf.Abs(turns[i] / Steps.Count - other.turns[i] / other.Steps.Count);
            }
            return apart * 0.5f;
        }

        public override string ToString() =>
            $"still {StillPart:P0}, {StopSeconds:0.0} s a stop, {MetersPerMinute:0} m/min, {BumpsPerMinute:0.0} bumps/min";
    }
}
