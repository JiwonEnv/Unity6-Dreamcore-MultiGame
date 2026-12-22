using System;
using System.Collections.Generic;

namespace DreamMovers
{
    /// <summary>
    /// What happens when the players sell. The screen only asks; this decides (on the server, once it is real), takes the
    /// items out of the stock and pays.
    /// </summary>
    public interface IDMMerchantTill
    {
        int Money { get; }
        event Action MoneyChanged;

        /// <summary>What the merchant pays for this one.</summary>
        int PriceOf(in DMMerchantItem item);

        /// <summary>Sells these items. False: refused, nothing changed.</summary>
        bool Sell(IReadOnlyList<int> itemIds);
    }
}
