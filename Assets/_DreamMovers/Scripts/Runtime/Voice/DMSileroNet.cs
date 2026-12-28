using System;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;

namespace DreamMovers
{
    /// <summary>
    /// The Silero VAD network (Assets/ThirdParty/SileroVAD): how likely 32 ms of sound at 16 kHz are speech. Its few layers
    /// are worked out here, since the Unity package for running networks brings a whole UI toolkit into the game.
    /// </summary>
    public sealed class DMSileroNet : IDisposable
    {
        public const int SampleRate = 16000;
        /// <summary>New samples a step.</summary>
        public const int Step = 512;
        /// <summary>Samples of the step before that go in front of them.</summary>
        public const int Before = 64;
        /// <summary>How many values it remembers from step to step: all zero at the start.</summary>
        public const int Memory = 2 * Hidden;

        const int Window = 256;
        const int Hop = 128;
        const int Bins = Window / 2 + 1;
        const int Hidden = 128;
        /// <summary>The end is mirrored by this much.</summary>
        const int Mirror = 64;
        const int Frames = (Before + Step + Mirror - Window) / Hop + 1;

        Run job;
        bool isOpen;

        /// <param name="file">The .safetensors file as it is.</param>
        public DMSileroNet(byte[] file)
        {
            int headerLength = (int)BitConverter.ToInt64(file, 0);
            string header = Encoding.UTF8.GetString(file, 8, headerLength);
            NativeArray<float> Read(string name, params int[] shape)
            {
                Match at = Regex.Match(header, "\"" + Regex.Escape(name) + "\":\\{\"dtype\":\"F32\",\"shape\":\\[([0-9, ]*)\\],\"data_offsets\":\\[(\\d+), ?(\\d+)\\]");
                if (!at.Success || at.Groups[1].Value.Replace(" ", "") != string.Join(",", shape))
                {
                    throw new FormatException($"Not the Silero VAD network this was written for: {name}");
                }
                int from = int.Parse(at.Groups[2].Value, CultureInfo.InvariantCulture);
                int to = int.Parse(at.Groups[3].Value, CultureInfo.InvariantCulture);
                var values = new float[(to - from) / sizeof(float)];
                Buffer.BlockCopy(file, 8 + headerLength + from, values, 0, to - from);
                return new NativeArray<float>(values, Allocator.Persistent);
            }
            Layer Convolution(string name, int outputs, int inputs, int stride) => new Layer
            {
                weight = ByTime(Read(name + ".weight", outputs, inputs, Layer.Width), outputs, inputs),
                bias = Read(name + ".bias", outputs),
                outputs = outputs,
                inputs = inputs,
                stride = stride
            };
            job = new Run
            {
                waves = Read("stft_conv.weight", 2 * Bins, 1, Window),
                first = Convolution("conv1", 128, Bins, 1),
                second = Convolution("conv2", 64, 128, 2),
                third = Convolution("conv3", 64, 64, 2),
                fourth = Convolution("conv4", Hidden, 64, 1),
                fromInput = Read("lstm_cell.weight_ih", 4 * Hidden, Hidden),
                fromInputBias = Read("lstm_cell.bias_ih", 4 * Hidden),
                fromHidden = Read("lstm_cell.weight_hh", 4 * Hidden, Hidden),
                fromHiddenBias = Read("lstm_cell.bias_hh", 4 * Hidden),
                last = Read("final_conv.weight", 1, Hidden, 1),
                lastBias = Read("final_conv.bias", 1),
                sound = new NativeArray<float>(Before + Step + Mirror, Allocator.Persistent),
                memory = new NativeArray<float>(Memory, Allocator.Persistent),
                a = new NativeArray<float>(Frames * Bins, Allocator.Persistent),
                b = new NativeArray<float>(Frames * Bins, Allocator.Persistent),
                gates = new NativeArray<float>(4 * Hidden, Allocator.Persistent),
                answer = new NativeArray<float>(1, Allocator.Persistent)
            };
            isOpen = true;
        }

        /// <summary>From [output][input][time] to [output][time][input], so that what is added up lies side by side.</summary>
        static NativeArray<float> ByTime(NativeArray<float> weight, int outputs, int inputs)
        {
            var turned = new NativeArray<float>(weight.Length, Allocator.Persistent);
            for (int o = 0; o < outputs; o++)
            {
                for (int i = 0; i < inputs; i++)
                {
                    for (int t = 0; t < Layer.Width; t++)
                    {
                        turned[(o * Layer.Width + t) * inputs + i] = weight[(o * inputs + i) * Layer.Width + t];
                    }
                }
            }
            weight.Dispose();
            return turned;
        }

        /// <param name="sound">The last <see cref="Before"/> samples of the step before, then <see cref="Step"/> new ones.</param>
        /// <param name="memory"><see cref="Memory"/> values that belong to this speaker; they are changed.</param>
        /// <returns>0..1.</returns>
        public float Hear(float[] sound, float[] memory)
        {
            const int given = Before + Step;
            NativeArray<float>.Copy(sound, job.sound, given);
            for (int i = 0; i < Mirror; i++)
            {
                job.sound[given + i] = sound[given - 2 - i];
            }
            job.memory.CopyFrom(memory);
            job.Run();
            job.memory.CopyTo(memory);
            return job.answer[0];
        }

        public void Dispose()
        {
            if (!isOpen)
            {
                return;
            }
            isOpen = false;
            foreach (Layer layer in new[] { job.first, job.second, job.third, job.fourth })
            {
                layer.weight.Dispose();
                layer.bias.Dispose();
            }
            foreach (NativeArray<float> one in new[] { job.waves, job.fromInput, job.fromInputBias, job.fromHidden, job.fromHiddenBias, job.last, job.lastBias,
                job.sound, job.memory, job.a, job.b, job.gates, job.answer })
            {
                one.Dispose();
            }
        }

        /// <summary>One convolution over time, three frames wide, with silence before the first frame and after the last.</summary>
        struct Layer
        {
            public const int Width = 3;

            [ReadOnly] public NativeArray<float> weight;
            [ReadOnly] public NativeArray<float> bias;
            public int outputs;
            public int inputs;
            public int stride;

            /// <summary>Returns how many frames came out.</summary>
            public int Apply(NativeArray<float> from, int frames, NativeArray<float> to)
            {
                int made = (frames - 1) / stride + 1;
                for (int frame = 0; frame < made; frame++)
                {
                    for (int o = 0; o < outputs; o++)
                    {
                        float sum = bias[o];
                        for (int t = 0; t < Width; t++)
                        {
                            int source = frame * stride + t - 1;
                            if (source >= 0 && source < frames)
                            {
                                sum += Dot(weight, (o * Width + t) * inputs, from, source * inputs, inputs);
                            }
                        }
                        to[frame * outputs + o] = Math.Max(0f, sum);
                    }
                }
                return made;
            }
        }

        static float Dot(NativeArray<float> x, int xFrom, NativeArray<float> y, int yFrom, int count)
        {
            float sum = 0f;
            for (int i = 0; i < count; i++)
            {
                sum += x[xFrom + i] * y[yFrom + i];
            }
            return sum;
        }

        [BurstCompile(FloatMode = FloatMode.Fast)]
        struct Run : IJob
        {
            [ReadOnly] public NativeArray<float> waves;
            public Layer first, second, third, fourth;
            [ReadOnly] public NativeArray<float> fromInput, fromInputBias, fromHidden, fromHiddenBias, last, lastBias;
            public NativeArray<float> sound, memory, a, b, gates, answer;

            public void Execute()
            {
                // How loud each pitch is, in four overlapping windows.
                for (int frame = 0; frame < Frames; frame++)
                {
                    for (int bin = 0; bin < Bins; bin++)
                    {
                        float real = Dot(waves, bin * Window, sound, frame * Hop, Window);
                        float imaginary = Dot(waves, (Bins + bin) * Window, sound, frame * Hop, Window);
                        a[frame * Bins + bin] = (float)Math.Sqrt(real * real + imaginary * imaginary);
                    }
                }
                int frames = first.Apply(a, Frames, b);
                frames = second.Apply(b, frames, a);
                frames = third.Apply(a, frames, b);
                fourth.Apply(b, frames, a);

                // What it heard so far (LSTM): the first half is what it says, the second what it keeps.
                for (int g = 0; g < 4 * Hidden; g++)
                {
                    gates[g] = Dot(fromInput, g * Hidden, a, 0, Hidden) + fromInputBias[g] + Dot(fromHidden, g * Hidden, memory, 0, Hidden) + fromHiddenBias[g];
                }
                float sum = lastBias[0];
                for (int i = 0; i < Hidden; i++)
                {
                    float kept = Chance(gates[Hidden + i]) * memory[Hidden + i] + Chance(gates[i]) * (float)Math.Tanh(gates[2 * Hidden + i]);
                    float says = Chance(gates[3 * Hidden + i]) * (float)Math.Tanh(kept);
                    memory[Hidden + i] = kept;
                    memory[i] = says;
                    sum += last[i] * Math.Max(0f, says);
                }
                answer[0] = Chance(sum);
            }

            static float Chance(float x) => 1f / (1f + (float)Math.Exp(-x));
        }
    }
}
