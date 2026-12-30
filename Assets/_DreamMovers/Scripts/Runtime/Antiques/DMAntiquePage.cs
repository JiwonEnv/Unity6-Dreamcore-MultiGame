using System;
using System.Collections.Generic;
using System.Linq;

namespace DreamMovers
{
    /// <summary>Every antique there is to find, one card each: what this player brought home, and the shadows of the rest. Opened from the ledger.</summary>
    public class DMAntiquePage : IDMStationPage
    {
        const string Unknown = "???";

        readonly DMWorkshop workshop;
        readonly Action back;
        readonly List<DMValuableData> all;
        /// <summary>New since the last look; they stay marked while the page is open.</summary>
        readonly HashSet<DMValuableData> fresh;

        public DMAntiquePage(DMWorkshop workshop, Action back)
        {
            this.workshop = workshop;
            this.back = back;
            all = DMAntiqueBook.All(workshop.Rules);
            fresh = new HashSet<DMValuableData>(all.Where(antique => DMAntiqueBook.Of(antique) is { fresh: true }));
            DMAntiqueBook.MarkSeen();
        }

        public string Title => DMText.Of("골동품 도감");
        public string Body => DMText.With($"꿈에서 가져온 골동품 {DMAntiqueBook.CountKnown(all)} / {all.Count}");

        public string Option => DMText.Of("장부 보기");
        public bool CanPressOption => true;
        public void PressOption() => back();

        public void GetCards(List<DMStationCard> cards) => cards.AddRange(all.Select(CardOf));

        DMStationCard CardOf(DMValuableData antique)
        {
            DMAntiqueRecord record = DMAntiqueBook.Of(antique);
            var card = new DMStationCard { Photo = DMAntiquePhotos.Of(antique), IsShadow = record == null };
            if (record == null)
            {
                card.Title = Unknown;
                card.Detail = DMText.Of("아직 못 가져왔다");
                card.Notes = Array.Empty<string>();
                return card;
            }
            card.Title = DMText.Of(antique.displayName);
            card.Detail = fresh.Contains(antique) ? DMText.Of("처음 가져왔다!") : DMText.With($"{record.brought}개 가져왔다");
            card.Notes = new[] { record.best > 0 ? DMText.With($"가장 비쌌을 때 {workshop.Rules.Money(record.best)}") : DMText.Of("값은 골동품상이 알려 준다"), DMText.With($"무게 {antique.massKg:0.#}kg") };
            return card;
        }

        public void Press(int card) { }
    }
}
