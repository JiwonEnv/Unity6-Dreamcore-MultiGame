using System.Collections.Generic;
using System.Linq;
using Unity.Profiling;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>Collects how long frames take and how much memory they throw away, for the automated checks.</summary>
    public class DMFrameStats : System.IDisposable
    {
        readonly List<float> milliseconds = new List<float>();
        ProfilerRecorder mainThread = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "CPU Main Thread Frame Time");
        ProfilerRecorder garbage = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
        ProfilerRecorder drawCalls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
        /// <summary>A frame this long is felt: each is logged with what the monsters were doing.</summary>
        const float HitchMilliseconds = 25f;

        double garbageBytes;
        long mostGarbage;
        long mostDrawCalls;

        public int Frames => milliseconds.Count;

        /// <summary>Once a frame.</summary>
        public void Sample()
        {
            // The work itself, without the wait for the next frame, where the recorder has it.
            milliseconds.Add(mainThread.Valid && mainThread.LastValue > 0 ? mainThread.LastValue / 1e6f : Time.unscaledDeltaTime * 1000f);
            if (milliseconds[milliseconds.Count - 1] > HitchMilliseconds)
            {
                Debug.Log($"[DreamMovers] hitch: {milliseconds[milliseconds.Count - 1]:0} ms in frame {Frames}, garbage {garbage.LastValue / 1024.0:0} KB, " +
                    string.Join(", ", DMMonster.All.Select(m => $"{m.name} {m.State}")));
            }
            garbageBytes += garbage.LastValue;
            mostGarbage = System.Math.Max(mostGarbage, garbage.LastValue);
            mostDrawCalls = System.Math.Max(mostDrawCalls, drawCalls.LastValue);
        }

        /// <summary>The time 95 of 100 frames stay under (ms).</summary>
        public float Slow => Frames == 0 ? 0f : milliseconds.OrderBy(m => m).ElementAt(Mathf.Min(Frames - 1, Mathf.FloorToInt(Frames * 0.95f)));

        public override string ToString() => Frames == 0 ? "no frames"
            : $"{Frames} frames, average {milliseconds.Average():0.00} ms, 95% under {Slow:0.00} ms, worst {milliseconds.Max():0.0} ms, " +
              $"garbage {garbageBytes / Frames / 1024.0:0.0} KB a frame (most {mostGarbage / 1024.0:0} KB), most draw calls {mostDrawCalls}";

        public void Dispose()
        {
            mainThread.Dispose();
            garbage.Dispose();
            drawCalls.Dispose();
        }
    }
}
