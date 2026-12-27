using System.Collections.Generic;
using ProcLevelGen;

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
        public static void Sort(List<PLGSpawnSlot> spots, IReadOnlyList<DMValuableData> antiques, PLGGenerator map, float chance, System.Random dice)
        {
            for (int i = 0; i < antiques.Count && i < spots.Count; i++)
            {
                string home = antiques[i].homeRoom;
                if (string.IsNullOrEmpty(home) || dice.NextDouble() >= chance || IsIn(spots[i], home, map))
                {
                    continue;
                }
                int there = spots.FindIndex(i + 1, spot => IsIn(spot, home, map));
                if (there > i)
                {
                    (spots[i], spots[there]) = (spots[there], spots[i]);
                }
            }
        }

        static bool IsIn(PLGSpawnSlot spot, string room, PLGGenerator map) => DMPlaces.KeyOf(map, spot.Module) == room;
    }
}
