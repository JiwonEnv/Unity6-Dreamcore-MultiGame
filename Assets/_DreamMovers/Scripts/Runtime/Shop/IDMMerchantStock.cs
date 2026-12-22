using System;
using System.Collections.Generic;

namespace DreamMovers
{
    /// <summary>Where the merchant screen gets the antiques the players may sell. The real workshop storage implements this later.</summary>
    public interface IDMMerchantStock
    {
        IReadOnlyList<DMMerchantItem> Items { get; }
        event Action StockChanged;
    }
}
