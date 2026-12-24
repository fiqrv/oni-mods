using System;
using System.Collections.Generic;
using System.Linq;

namespace BetterPrintingPod
{
    /// <summary>
    /// Skill points that come with interests. The game gives every interest a bonus that shrinks as the
    /// duplicant has more of them (7, 3, 1), then hands out extra points for bad traits among the interests.
    /// Changing interests keeps that: bonuses follow the new count, extra points are carried over.
    /// Works on attribute ids only, so it can be tested without the game.
    /// </summary>
    internal static class InterestMath
    {
        /// <param name="levels">Starting level per attribute id; updated in place.</param>
        /// <param name="before">Attribute raised by each current interest, in order. Two interests may share one.</param>
        /// <param name="after">The same for the new interests: one replaced, one appended, or one missing.</param>
        /// <param name="removed">Index of the interest that was dropped, or -1.</param>
        /// <param name="bonuses">Bonus per interest, indexed by number of interests minus one.</param>
        public static void Update(IDictionary<string, int> levels, IList<string> before, IList<string> after, int removed, int[] bonuses)
        {
            var extras = new List<int>();
            for (int i = 0; i < before.Count; i++)
            {
                bool first = before.IndexOf(before[i]) == i;
                extras.Add(first ? levels[before[i]] - bonuses[before.Count - 1] * before.Count(a => a == before[i]) : 0);
            }
            foreach (string attribute in before)
                levels[attribute] = 0;

            if (removed >= 0)
            {
                int left = extras[removed];
                extras.RemoveAt(removed);
                for (int i = 0; left > 0; i++, left--)
                    extras[i % extras.Count]++;
            }
            while (extras.Count < after.Count)
                extras.Add(0);

            foreach (string attribute in after)
                levels[attribute] = 0;
            for (int i = 0; i < after.Count; i++)
                levels[after[i]] += bonuses[after.Count - 1] + extras[i];
            foreach (string attribute in after.Distinct().ToList())
                levels[attribute] = Math.Max(0, levels[attribute]);
        }
    }
}
