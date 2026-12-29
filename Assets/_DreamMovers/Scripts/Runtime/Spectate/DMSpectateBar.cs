using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// At the bottom middle while this player is caught and a friend is still up: the own place and every friend in a row,
    /// the one being watched marked, with the keys to go along it and home (<see cref="DMSpectator"/>).
    /// On the GameState prefab; layout UI_Spectate.uxml, elements by name.
    /// </summary>
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(UIDocument))]
    public class DMSpectateBar : MonoBehaviour
    {
        const float KeysSeconds = 1f;

        readonly List<Label> places = new List<Label>();
        VisualElement root;
        VisualElement bar;
        VisualElement row;
        Label title;
        Label left;
        Label right;
        VisualElement home;
        Label homeKey;
        float nextKeys;
        bool padKeys;

        public static DMSpectateBar Instance { get; private set; }

        public bool IsShown => DMMotion.IsShown(bar);
        /// <summary>The layout's root (tests).</summary>
        public VisualElement Root => root;
        /// <summary>Where the bar begins (panel px from the top), or null while it is away.</summary>
        public float? Top => IsShown && bar.worldBound.height > 0f ? bar.worldBound.yMin : (float?)null;

        void OnEnable()
        {
            Instance = this;
            root = DMScreenScale.Attach(GetComponent<UIDocument>());
            bar = root.Q("spectate");
            row = root.Q("spectate-row");
            title = root.Q<Label>("spectate-title");
            left = root.Q<Label>("spectate-left");
            right = root.Q<Label>("spectate-right");
            home = root.Q("spectate-home");
            homeKey = root.Q<Label>("spectate-home-key");
            places.ForEach(place => place.RemoveFromHierarchy());
            places.Clear();
            root.pickingMode = PickingMode.Ignore;
            root.Query<VisualElement>().ForEach(e => e.pickingMode = PickingMode.Ignore);
            DMMotion.Hide(bar);
        }

        void OnDisable()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        // After the camera has moved.
        void LateUpdate()
        {
            DMGameState state = DMGameState.Instance;
            DMSpectator spectator = DMViewCamera.Instance != null ? DMViewCamera.Instance.Spectator : null;
            bool menu = DMOutGameUI.Instance != null && DMOutGameUI.Instance.Current != DMOutGameScreen.None;
            bool visible = spectator != null && spectator.HasFriends && DMDoll.Local == null && !menu && !DMOutGameUI.CoversScreen
                && state != null && state.RoundState == DMRoundState.Playing;
            DMMotion.Show(bar, visible);
            if (!visible)
            {
                return;
            }
            if (Time.unscaledTime >= nextKeys || padKeys != DMLastInput.IsPad)
            {
                // The keys can be changed in the settings.
                nextKeys = Time.unscaledTime + KeysSeconds;
                padKeys = DMLastInput.IsPad;
                Write(left, DMControls.SideKeyName(-1));
                Write(right, DMControls.SideKeyName(1));
                Write(homeKey, DMControls.KeyName(DMControls.Jump));
            }
            Fill(state, spectator.Watched);
        }

        void Fill(DMGameState state, DMDoll watched)
        {
            int used = 0;
            Place(used++, DMText.Of("내 자리"), watched == null, false);
            string name = null;
            ulong me = NetworkManager.Singleton.LocalClientId;
            for (int i = 0; i < state.Players.Count; i++)
            {
                DMPlayerEntry entry = state.Players[i];
                if (entry.ClientId == me)
                {
                    continue;
                }
                DMDoll doll = DMDoll.ForClient(entry.ClientId);
                bool chosen = doll != null && doll == watched;
                name = chosen ? entry.Name.ToString() : name;
                Place(used++, entry.Name.ToString(), chosen, doll == null);
            }
            for (int i = used; i < places.Count; i++)
            {
                places[i].style.display = DisplayStyle.None;
            }
            Write(title, name != null ? DMText.With($"{name}의 화면") : DMText.Of("친구의 화면을 볼 수 있다"));
            // Holds its place, so the row does not jump.
            home.style.visibility = name != null ? Visibility.Visible : Visibility.Hidden;
        }

        void Place(int index, string text, bool chosen, bool away)
        {
            if (index == places.Count)
            {
                var added = new Label { pickingMode = PickingMode.Ignore };
                added.AddToClassList("spectate-place");
                row.Insert(row.IndexOf(right), added);
                places.Add(added);
            }
            Label place = places[index];
            place.style.display = DisplayStyle.Flex;
            Write(place, away ? DMText.With($"{text} (잡힘)") : text);
            place.EnableInClassList("spectate-place--chosen", chosen);
            place.EnableInClassList("spectate-place--away", away);
        }

        static void Write(Label label, string text)
        {
            if (label.text != text)
            {
                label.text = text;
            }
        }
    }
}
