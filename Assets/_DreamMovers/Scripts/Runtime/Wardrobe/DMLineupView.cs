using Unity.Netcode;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// What stands under each doll of the <see cref="DMLineup"/>: its name, arrows for this player's own, and an invitation where nobody is yet.
    /// Layout: UI_LineupPlace.uxml, once for each place in UI_Outfit.uxml.
    /// </summary>
    public class DMLineupView
    {
        class Place
        {
            public VisualElement Root;
            public Label Name;
            public Label Note;
            public Button Previous;
            public Button Next;
            public Button Invite;
        }

        readonly VisualElement whole;
        readonly Place[] places = new Place[DMSession.MaxRoomSize];

        public DMLineupView(VisualElement screen)
        {
            whole = screen.Q("outfit-lineup");
            for (int i = 0; i < places.Length; i++)
            {
                VisualElement root = screen.Q($"lineup-{i}");
                var place = new Place
                {
                    Root = root,
                    Name = root.Q<Label>("place-name"),
                    Note = root.Q<Label>("place-note"),
                    Previous = root.Q<Button>("place-prev"),
                    Next = root.Q<Button>("place-next"),
                    Invite = root.Q<Button>("place-invite")
                };
                // No focus, so the wardrobe's keys always mean the same thing.
                place.Previous.focusable = place.Next.focusable = place.Invite.focusable = false;
                place.Previous.clicked += () => DMMyLook.Step(-1, 0, 0);
                place.Next.clicked += () => DMMyLook.Step(1, 0, 0);
                place.Invite.clicked += DMSteamLobby.OpenInvite;
                places[i] = place;
            }
        }

        public void SetOn(bool on) => whole.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;

        /// <summary>Every frame while it shows, after the dolls were placed.</summary>
        public void Tick(DMGameState state, DMLineup lineup, Camera view)
        {
            ulong me = NetworkManager.Singleton != null ? NetworkManager.Singleton.LocalClientId : ulong.MaxValue;
            for (int i = 0; i < places.Length; i++)
            {
                Place place = places[i];
                bool there = i < state.RoomSize && whole.panel != null;
                Show(place.Root, there);
                if (!there)
                {
                    continue;
                }
                Vector2 feet = OnPanel(lineup.FeetOf(i), view);
                Vector2 beside = OnPanel(lineup.FeetOf(i) + view.transform.right * lineup.Spacing, view);
                place.Root.style.left = feet.x;
                place.Root.style.top = feet.y;
                place.Root.style.width = (beside.x - feet.x) * 0.96f;
                bool used = i < state.Players.Count;
                DMPlayerEntry entry = used ? state.Players[i] : default;
                bool mine = used && entry.ClientId == me;
                Show(place.Previous, mine);
                Show(place.Next, mine);
                Show(place.Name, used);
                Show(place.Invite, !used && DMSteamLobby.CanInvite);
                if (used)
                {
                    Write(place.Name, entry.Name.ToString());
                }
                string costume = used ? DMWardrobeData.Current.CostumeName(mine ? DMMyLook.Worn : entry.Look) : null;
                bool host = used && entry.ClientId == NetworkManager.ServerClientId;
                Write(place.Note, used ? $"{costume}{(host ? DMText.Of(" · 방장") : "")}{(mine ? DMText.Of(" · 나") : "")}" : DMText.Of("초대 대기"));
                place.Root.EnableInClassList("lineup-place--mine", mine);
            }
        }

        Vector2 OnPanel(Vector3 at, Camera view) =>
            whole.WorldToLocal(RuntimePanelUtils.CameraTransformWorldToPanel(whole.panel, at, view));

        static void Show(VisualElement element, bool on) => element.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;

        static void Write(Label label, string text)
        {
            if (label.text != text)
            {
                label.text = text;
            }
        }
    }
}
