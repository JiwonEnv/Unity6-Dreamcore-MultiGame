using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>Every frame of a stretch of play as pictures named by the milliseconds since its start. Run it in a small window.</summary>
    public static class DMFrameRecorder
    {
        public static IEnumerator Record(string folder, float seconds)
        {
            var frames = new List<(int Ms, Texture2D Picture)>();
            float from = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - from < seconds)
            {
                yield return new WaitForEndOfFrame();
                frames.Add((Mathf.RoundToInt((Time.realtimeSinceStartup - from) * 1000f), ScreenCapture.CaptureScreenshotAsTexture()));
            }
            Directory.CreateDirectory(folder);
            foreach ((int ms, Texture2D picture) in frames)
            {
                File.WriteAllBytes(Path.Combine(folder, $"{ms:0000}.png"), picture.EncodeToPNG());
                Object.Destroy(picture);
            }
        }
    }
}
