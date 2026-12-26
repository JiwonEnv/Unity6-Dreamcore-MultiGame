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
        /// <summary>A choice for the whole screen, on a button beside the close button; null: none.</summary>
        string Option => null;
        /// <summary>False: the button only tells what is chosen.</summary>
        bool CanPressOption => false;
        void PressOption() { }
        /// <summary>For a page that shows more than the workshop itself: call this whenever that changes, while the page is open.</summary>
        void Follow(System.Action changed) { }
        void StopFollowing(System.Action changed) { }
    }
}
