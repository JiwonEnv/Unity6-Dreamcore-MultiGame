using System;

namespace DreamMovers.Sandbox
{
    /// <summary>
    /// A small neural net in plain C#: two hidden layers, and at the end a chance for every speed and every turn. Trained
    /// by imitation (behavior cloning): it is shown what somebody did and made to find that more likely (cross entropy,
    /// Adam). No package and no Python, so it can be tried on any PC that opens the project.
    /// </summary>
    public class MimicNet
    {
        /// <summary>One fully connected layer with what training remembers of it.</summary>
        class Layer
        {
            public readonly int In;
            public readonly int Out;
            public readonly float[] Weights;
            public readonly float[] Values;
            public readonly float[] Error;
            public readonly float[] Slope;
            public readonly float[] Mean;
            public readonly float[] Square;

            public Layer(int from, int to, Random random)
            {
                In = from;
                Out = to;
                // The last weight of each row is the bias.
                Weights = new float[(from + 1) * to];
                Slope = new float[Weights.Length];
                Mean = new float[Weights.Length];
                Square = new float[Weights.Length];
                Values = new float[to];
                Error = new float[to];
                double range = Math.Sqrt(6d / (from + to));
                for (int i = 0; i < Weights.Length; i++)
                {
                    Weights[i] = i % (from + 1) == from ? 0f : (float)((random.NextDouble() * 2d - 1d) * range);
                }
            }

            public void Forward(float[] input, bool bend)
            {
                for (int o = 0; o < Out; o++)
                {
                    int row = o * (In + 1);
                    float sum = Weights[row + In];
                    for (int i = 0; i < In; i++)
                    {
                        sum += Weights[row + i] * input[i];
                    }
                    Values[o] = bend ? (float)Math.Tanh(sum) : sum;
                }
            }

            /// <summary>Collects the slope for <see cref="Error"/> and hands the rest back to the layer before.</summary>
            public void Backward(float[] input, float[] before)
            {
                if (before != null)
                {
                    Array.Clear(before, 0, before.Length);
                }
                for (int o = 0; o < Out; o++)
                {
                    int row = o * (In + 1);
                    float error = Error[o];
                    for (int i = 0; i < In; i++)
                    {
                        Slope[row + i] += error * input[i];
                        if (before != null)
                        {
                            before[i] += error * Weights[row + i];
                        }
                    }
                    Slope[row + In] += error;
                }
            }

            public void Learn(float rate, int count, int round)
            {
                const float Beta1 = 0.9f;
                const float Beta2 = 0.999f;
                float fix1 = 1f - (float)Math.Pow(Beta1, round);
                float fix2 = 1f - (float)Math.Pow(Beta2, round);
                for (int i = 0; i < Weights.Length; i++)
                {
                    float slope = Slope[i] / count;
                    Slope[i] = 0f;
                    Mean[i] = Beta1 * Mean[i] + (1f - Beta1) * slope;
                    Square[i] = Beta2 * Square[i] + (1f - Beta2) * slope * slope;
                    Weights[i] -= rate * (Mean[i] / fix1) / ((float)Math.Sqrt(Square[i] / fix2) + 1e-8f);
                }
            }
        }

        readonly Layer first;
        readonly Layer second;
        readonly Layer last;
        int rounds;

        static int SpeedCount => MimicStep.Speeds.Length;

        public MimicNet(int inputs, int hidden, int seed)
        {
            var random = new Random(seed);
            first = new Layer(inputs, hidden, random);
            second = new Layer(hidden, hidden, random);
            last = new Layer(hidden, SpeedCount + MimicStep.Turns.Length, random);
        }

        /// <summary>How many numbers it learned.</summary>
        public int WeightCount => first.Weights.Length + second.Weights.Length + last.Weights.Length;

        /// <summary>The chances, speeds first, then turns. The same array every time.</summary>
        float[] Chances(float[] input)
        {
            first.Forward(input, true);
            second.Forward(first.Values, true);
            last.Forward(second.Values, false);
            SoftMax(last.Values, 0, SpeedCount);
            SoftMax(last.Values, SpeedCount, MimicStep.Turns.Length);
            return last.Values;
        }

        /// <summary>What it does now: drawn by chance, as people do not always do the same. The likeliest every time would only ever walk straight on.</summary>
        public MimicStep Decide(float[] input, Random random)
        {
            float[] chances = Chances(input);
            return new MimicStep(Draw(chances, 0, SpeedCount, random), Draw(chances, SpeedCount, MimicStep.Turns.Length, random));
        }

        /// <summary>One round over a handful of samples. Returns how surprised it was on average (less is better).</summary>
        public float Train(float[][] inputs, MimicStep[] steps, int[] order, int from, int count, float rate)
        {
            float surprise = 0f;
            for (int n = from; n < from + count; n++)
            {
                float[] input = inputs[order[n]];
                MimicStep step = steps[order[n]];
                surprise += Surprise(input, step);
                Array.Copy(last.Values, last.Error, last.Error.Length);
                last.Error[step.Speed] -= 1f;
                last.Error[SpeedCount + step.Turn] -= 1f;
                last.Backward(second.Values, second.Error);
                Bend(second);
                second.Backward(first.Values, first.Error);
                Bend(first);
                first.Backward(input, null);
            }
            rounds++;
            first.Learn(rate, count, rounds);
            second.Learn(rate, count, rounds);
            last.Learn(rate, count, rounds);
            return surprise / count;
        }

        public float Surprise(float[] input, MimicStep step)
        {
            float[] chances = Chances(input);
            return -(float)(Math.Log(chances[step.Speed] + 1e-9) + Math.Log(chances[SpeedCount + step.Turn] + 1e-9));
        }

        static void Bend(Layer layer)
        {
            for (int i = 0; i < layer.Out; i++)
            {
                layer.Error[i] *= 1f - layer.Values[i] * layer.Values[i];
            }
        }

        static void SoftMax(float[] values, int from, int count)
        {
            float most = float.MinValue;
            for (int i = from; i < from + count; i++)
            {
                most = Math.Max(most, values[i]);
            }
            float sum = 0f;
            for (int i = from; i < from + count; i++)
            {
                values[i] = (float)Math.Exp(values[i] - most);
                sum += values[i];
            }
            for (int i = from; i < from + count; i++)
            {
                values[i] /= sum;
            }
        }

        static int Draw(float[] chances, int from, int count, Random random)
        {
            double left = random.NextDouble();
            for (int i = 0; i < count; i++)
            {
                left -= chances[from + i];
                if (left <= 0d)
                {
                    return i;
                }
            }
            return count - 1;
        }
    }
}
