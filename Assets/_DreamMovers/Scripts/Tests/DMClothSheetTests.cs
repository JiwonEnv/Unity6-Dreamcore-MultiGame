using NUnit.Framework;
using UnityEngine;

namespace DreamMovers.Tests
{
    /// <summary>The cloth of the main menu as such (<see cref="DMClothSheet"/>), without any screen.</summary>
    public class DMClothSheetTests
    {
        const float Width = 550f;
        const float Height = 830f;

        static readonly DMClothSheet.Feel Feel = new DMClothSheet.Feel { Gravity = 4.5f, Air = 3.2f, Flick = 1.4f, Dip = 0.008f };

        static DMClothSheet New() => new DMClothSheet(Width, Height, Feel);

        static void Run(DMClothSheet sheet, float seconds, int framesPerSecond)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds * framesPerSecond); i++)
            {
                sheet.Move(1f / framesPerSecond);
            }
        }

        [Test]
        public void ItFallsFasterAndFasterAndIsOutWithinASecond()
        {
            DMClothSheet sheet = New();
            Run(sheet, 0.2f, 60);
            float first = sheet.Out;
            Run(sheet, 0.2f, 60);
            Assert.Greater(first, 0f);
            Assert.Greater(sheet.Out - first, first * 1.5f);
            Run(sheet, 0.6f, 60);
            Assert.AreEqual(1f, sheet.Out);
        }

        [Test]
        public void ItNeverStretches()
        {
            DMClothSheet sheet = New();
            for (int frame = 0; frame < 240; frame++)
            {
                sheet.Move(1f / 60f);
                for (float across = 0f; across <= 1f; across += 0.25f)
                {
                    float length = 0f;
                    for (int i = 1; i <= 29; i++)
                    {
                        length += Vector3.Distance(sheet.At(across, (i - 1) / 29f), sheet.At(across, i / 29f));
                    }
                    Assert.Less(length, Height * 1.05f, $"frame {frame}");
                    Assert.Less(Mathf.Abs(sheet.At(across, 1f).x - Width * across), Width * 0.08f, $"frame {frame}: nor does it get narrow");
                }
            }
        }

        [Test]
        public void ItSwingsAndComesToRest()
        {
            DMClothSheet sheet = New();
            float farthest = 0f;
            for (int frame = 0; frame < 90; frame++)
            {
                sheet.Move(1f / 60f);
                farthest = Mathf.Max(farthest, Mathf.Abs(sheet.At(0.5f, 1f).z));
            }
            Assert.Greater(farthest, Height * 0.05f, "it does swing");
            Run(sheet, 6f, 60);
            Assert.Less(Mathf.Abs(sheet.At(0.5f, 1f).z), Height * 0.01f);
            Assert.AreEqual(Height, sheet.At(0.5f, 1f).y, 2f, "and hangs as long as it is");
            Assert.AreEqual(0f, sheet.RodDown, 0.1f);
        }

        [Test]
        public void ItFallsTheSameAtEveryFrameRate()
        {
            DMClothSheet slow = New(), fast = New();
            Run(slow, 1.2f, 30);
            Run(fast, 1.2f, 150);
            Assert.Less(Vector3.Distance(slow.At(0.7f, 0.9f), fast.At(0.7f, 0.9f)), Height * 0.02f);
        }

        [Test]
        public void OneLongFrameDoesNotTearIt()
        {
            DMClothSheet sheet = New();
            Run(sheet, 0.5f, 60);
            sheet.Move(5f);
            Assert.Less(sheet.At(0.5f, 1f).magnitude, Height * 1.5f);
        }
    }
}
