using System.Collections.Generic;

namespace DreamMovers
{
    /// <summary>
    /// Antiques lie more often in the room they belong to (a watch in the clock study), so knowing the house helps to find
    /// them. How often: <see cref="DMRoundSettings.homeRoomChance"/>, which room: <see cref="DMValuableData.homeRoom"/>.
    /// </summary>
    public static class DMHomeRooms
    {
        /// <summary>Antique i lies on spot i. Changes the order of the spots only; the first antiques, which the tasks ask for, choose first.</summary>
        /// <param name="dice">Not the map's own: the rest of the dream stays as its seed drew it.</param>
        public static void Sort(List<DMSpot> spots, IReadOnlyList<DMValuableData> antiques, float chance, System.Random dice)
        {
            for (int i = 0; i < antiques.Count && i < spots.Count; i++)
            {
                string home = antiques[i].homeRoom;
                if (string.IsNullOrEmpty(home) || dice.NextDouble() >= chance || spots[i].Room == home)
                {
                    continue;
                }
                int there = spots.FindIndex(i + 1, spot => spot.Room == home);
                if (there > i)
                {
                    (spots[i], spots[there]) = (spots[there], spots[i]);
                }
            }
        }
    }
}
