using System.Collections.Generic;

namespace DreamMovers
{
    /// <summary>A run in numbers, from the lines of its log: what the goals for the monsters are measured with.</summary>
    public struct DMRunNumbers
    {
        public float Seconds;
        public int Suspected;
        public int Chases;
        public int ChaseCatches;
        public int Charges;
        public int ChargeCatches;
        /// <summary>Seconds with at least one monster after someone.</summary>
        public float ChasedSeconds;
        public int Caught;
        public int BackUp;
        public int HidIn;
        public int Broke;
        public int Delivered;

        /// <summary>How much of the run went by being chased, 0..1.</summary>
        public float ChasedPart => Seconds > 0f ? ChasedSeconds / Seconds : 0f;

        /// <param name="lines">In order of time.</param>
        public static DMRunNumbers Of(IReadOnlyList<DMRunLine> lines)
        {
            var numbers = new DMRunNumbers();
            // Monsters after someone right now, and whether it is a charge.
            var after = new Dictionary<string, bool>();
            float since = 0f;
            foreach (DMRunLine line in lines)
            {
                numbers.Seconds = line.Time;
                switch (line.Event)
                {
                    case DMRunEvent.Suspected: numbers.Suspected++; break;
                    case DMRunEvent.Chase: numbers.Chases++; break;
                    case DMRunEvent.Charge: numbers.Charges++; break;
                    case DMRunEvent.Caught: numbers.Caught++; break;
                    case DMRunEvent.BackUp: numbers.BackUp++; break;
                    case DMRunEvent.HidIn: numbers.HidIn++; break;
                    case DMRunEvent.Broke: numbers.Broke++; break;
                    case DMRunEvent.Delivered: numbers.Delivered++; break;
                }
                bool starts = line.Event == DMRunEvent.Chase || line.Event == DMRunEvent.Charge;
                bool ends = line.Event == DMRunEvent.GotSomeone || line.Event == DMRunEvent.GotNobody;
                if (starts)
                {
                    if (after.Count == 0)
                    {
                        since = line.Time;
                    }
                    after[line.Monster] = line.Event == DMRunEvent.Charge;
                }
                else if (ends && after.TryGetValue(line.Monster, out bool charge))
                {
                    if (line.Event == DMRunEvent.GotSomeone)
                    {
                        numbers.ChargeCatches += charge ? 1 : 0;
                        numbers.ChaseCatches += charge ? 0 : 1;
                    }
                    after.Remove(line.Monster);
                    if (after.Count == 0)
                    {
                        numbers.ChasedSeconds += line.Time - since;
                    }
                }
            }
            // The run ended in the middle of it.
            if (after.Count > 0)
            {
                numbers.ChasedSeconds += numbers.Seconds - since;
            }
            return numbers;
        }
    }
}
