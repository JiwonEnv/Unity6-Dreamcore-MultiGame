namespace DreamMovers
{
    /// <summary>One thing on the merchant's counter: what the player sees and what an appraisal looks at.</summary>
    public readonly struct DMMerchantItem
    {
        /// <summary>Tells two of the same antique apart; whoever provides the list decides it.</summary>
        public readonly int Id;
        public readonly string Name;
        /// <summary>Value when it was whole.</summary>
        public readonly int FullValue;
        /// <summary>Value left after its cracks.</summary>
        public readonly int RemainingValue;
        public readonly int Cracks;
        public readonly int MaxCracks;

        public DMMerchantItem(int id, string name, int fullValue, int remainingValue, int cracks, int maxCracks)
        {
            Id = id;
            Name = name;
            FullValue = fullValue;
            RemainingValue = remainingValue;
            Cracks = cracks;
            MaxCracks = maxCracks;
        }
    }
}
