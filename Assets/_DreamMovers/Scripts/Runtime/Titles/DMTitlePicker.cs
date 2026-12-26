using System;
using System.Collections.Generic;

namespace DreamMovers
{
    /// <summary>Hands out the titles: one for each person, each to whoever did the most of it.</summary>
    public static class DMTitlePicker
    {
        /// <summary>In the order of the people. Nobody goes without as long as the list has a title for <see cref="DMDeed.None"/>.</summary>
        public static List<DMTitleAward> Pick(IReadOnlyList<ulong> people, IReadOnlyList<DMTitle> titles, Func<ulong, DMDeed, int> amountOf)
        {
            var given = new Dictionary<ulong, DMTitleAward>();
            var spare = new List<int>();
            for (int i = 0; i < titles.Count; i++)
            {
                if (titles[i] == null)
                {
                    continue;
                }
                if (titles[i].deed == DMDeed.None)
                {
                    spare.Add(i);
                }
                else if (FindBest(people, titles[i], given, amountOf, out ulong who, out int amount))
                {
                    given[who] = new DMTitleAward { ClientId = who, Title = i, Amount = amount };
                }
            }
            var awards = new List<DMTitleAward>();
            int next = 0;
            foreach (ulong person in people)
            {
                if (given.TryGetValue(person, out DMTitleAward award))
                {
                    awards.Add(award);
                }
                else if (spare.Count > 0)
                {
                    awards.Add(new DMTitleAward { ClientId = person, Title = spare[next++ % spare.Count] });
                }
            }
            return awards;
        }

        /// <summary>The first who did the most and has no title yet. When only people with a title did the most, nobody: a second best is not the best.</summary>
        static bool FindBest(IReadOnlyList<ulong> people, DMTitle title, Dictionary<ulong, DMTitleAward> given, Func<ulong, DMDeed, int> amountOf, out ulong who, out int most)
        {
            most = Math.Max(1, title.least);
            foreach (ulong person in people)
            {
                most = Math.Max(most, amountOf(person, title.deed));
            }
            foreach (ulong person in people)
            {
                if (!given.ContainsKey(person) && amountOf(person, title.deed) == most)
                {
                    who = person;
                    return true;
                }
            }
            who = 0;
            return false;
        }
    }
}
