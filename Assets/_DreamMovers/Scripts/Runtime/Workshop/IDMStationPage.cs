using System.Collections.Generic;

namespace DreamMovers
{
    /// <summary>
    /// What a station's screen shows and what its buttons do. A new station is a new page; <see cref="DMStationPanel"/>
    /// draws them all.
    /// </summary>
    public interface IDMStationPage
    {
        string Title { get; }
        string Body { get; }
        void GetCards(List<DMStationCard> cards);
        void Press(int card);
        /// <summary>The card's second button, on pages that have one.</summary>
        void PressSecond(int card) { }
    }
}
