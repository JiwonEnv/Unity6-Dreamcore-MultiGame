using UnityEngine;

namespace DreamMovers
{
    /// <summary>One line of a dream's task list as it was drawn. How much it asks for still depends on the number of players.</summary>
    public sealed class DMDreamTask
    {
        readonly int amount;
        readonly float perExtraPlayer;

        public DMObjective Objective { get; }
        /// <summary>The antique to carry, or null.</summary>
        public DMValuableData Item { get; }

        public DMDreamTask(DMObjective objective, int amount, float perExtraPlayer = 0f, DMValuableData item = null)
        {
            Objective = objective;
            Item = item;
            this.amount = amount;
            this.perExtraPlayer = perExtraPlayer;
        }

        /// <summary>What to do, in the same words as in the list inside the dream.</summary>
        public string Title => DMObjectiveProgress.TitleOf(Objective.Kind, Item != null ? Item.displayName : string.Empty);

        /// <summary>How much of it, with its unit.</summary>
        public string AmountText(int players) => Objective.AmountText(AmountFor(players));

        /// <summary>Pieces, or percent when cleaning.</summary>
        public int AmountFor(int players) => amount + Mathf.FloorToInt(perExtraPlayer * Mathf.Max(0, players - 1) + 0.001f);
    }
}
