using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// The character select screen (UI_CharacterSelect.uxml) over the stage of clowns (<see cref="DMCharacterStage"/>).
    /// Opens by itself on entering a room, while this player is choosing, and closes once they are ready (the
    /// character then stays for the rest of the room). Arrows or A/D step to the next free character, a click on a
    /// name tag picks that one, Ready (or Enter) confirms. Every pick is shown to everyone at once; a character someone
    /// else has shows their name and cannot be picked.
    /// </summary>
    public class DMCharacterSelectView
    {
        readonly VisualElement root;
        readonly VisualElement[] slots = new VisualElement[DMCharacters.Count];
        readonly Label[] slotNames = new Label[DMCharacters.Count];
        readonly Label[] slotOwners = new Label[DMCharacters.Count];
        readonly Label selectedName;
        readonly Label status;
        readonly Label players;
        readonly Button ready;
        readonly StringBuilder text = new StringBuilder();
        /// <summary>Who has what, as last drawn: the texts are rebuilt only when it changes (not every frame).</summary>
        int drawnRoom = int.MinValue;
        int drawnSeconds = -1;

        public DMCharacterSelectView(VisualElement screen)
        {
            root = screen;
            for (int i = 0; i < DMCharacters.Count; i++)
            {
                VisualElement slot = screen.Q($"slot-{i}");
                slots[i] = slot;
                if (slot == null)
                {
                    Debug.LogWarning($"[DreamMovers] character select: slot-{i} is missing");
                    continue;
                }
                slotNames[i] = slot.Q<Label>("slot-name");
                slotOwners[i] = slot.Q<Label>("slot-owner");
                if (slotNames[i] != null)
                {
                    slotNames[i].text = DMCharacters.All[i].Name;
                }
                int character = i;
                slot.RegisterCallback<ClickEvent>(_ => DMCharacterSelect.Pick(character));
            }
            selectedName = screen.Q<Label>("selected-name");
            status = screen.Q<Label>("select-status");
            players = screen.Q<Label>("select-players");
            ready = screen.Q<Button>("ready");
            Hook(screen, "prev", () => DMCharacterSelect.Step(-1));
            Hook(screen, "next", () => DMCharacterSelect.Step(1));
            Hook(screen, "ready", DMCharacterSelect.Confirm);
        }

        static void Hook(VisualElement screen, string name, System.Action action)
        {
            Button button = screen.Q<Button>(name);
            if (button == null)
            {
                Debug.LogWarning($"[DreamMovers] character select: button '{name}' is missing");
                return;
            }
            // No focus: a clicked button would otherwise take Enter/Space and the arrow keys too, so one key press could
            // both step and confirm, or move focus while stepping.
            button.focusable = false;
            button.clicked += action;
        }

        /// <summary>The screen just opened.</summary>
        public void Open()
        {
            drawnRoom = int.MinValue;
            drawnSeconds = -1;
            DMCharacterSelect.AskForFavorite();
            Refresh();
        }

        /// <summary>Every frame while open (keys, then what the room says now).</summary>
        public void Tick(bool acceptKeys)
        {
            Keyboard keyboard = Keyboard.current;
            if (acceptKeys && keyboard != null)
            {
                if (keyboard.aKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame)
                {
                    DMCharacterSelect.Step(-1);
                }
                else if (keyboard.dKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame)
                {
                    DMCharacterSelect.Step(1);
                }
                // Not Space: it is also Jump, and the doll takes the keyboard back the moment the screen closes.
                else if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
                {
                    DMCharacterSelect.Confirm();
                }
            }
            Refresh();
        }

        void Refresh()
        {
            int mine = DMCharacterSelect.Current;
            int room = RoomSignature(mine);
            bool roomChanged = room != drawnRoom;
            drawnRoom = room;
            DMCharacterStage stage = DMCharacterStage.Instance;
            for (int i = 0; i < DMCharacters.Count; i++)
            {
                VisualElement slot = slots[i];
                if (slot == null)
                {
                    continue;
                }
                bool taken = DMCharacterSelect.TakenByOther(i);
                slot.EnableInClassList("slot--mine", i == mine);
                slot.EnableInClassList("slot--taken", taken);
                if (roomChanged && slotOwners[i] != null)
                {
                    string owner = DMCharacterSelect.OwnerName(i);
                    slotOwners[i].text = i == mine ? "나" : taken ? owner : "비어 있음";
                }
                if (stage != null && stage.TryGetTagPoint(i, root.panel, out Vector2 point))
                {
                    slot.style.display = DisplayStyle.Flex;
                    slot.style.left = point.x;
                    slot.style.top = point.y;
                }
                else
                {
                    slot.style.display = DisplayStyle.None;
                }
            }

            if (roomChanged && selectedName != null)
            {
                selectedName.text = DMCharacters.IsValid(mine) ? DMCharacters.All[mine].Name : string.Empty;
            }
            if (status != null && DMCharacterSelect.TryGetLocal(out DMPlayerEntry me))
            {
                int seconds = Mathf.Max(0, Mathf.CeilToInt((float)(me.ChooseUntil - DMNet.ServerTime)));
                if (seconds != drawnSeconds)
                {
                    drawnSeconds = seconds;
                    status.text = $"{seconds}초 뒤에는 지금 캐릭터로 자동 준비";
                }
            }
            if (ready != null)
            {
                ready.SetEnabled(DMCharacterSelect.IsChoosing);
            }
            if (roomChanged)
            {
                RefreshPlayers();
            }
        }

        /// <summary>A number that changes whenever anyone joins, leaves, picks, gets ready or changes clothes.</summary>
        static int RoomSignature(int mine)
        {
            DMGameState state = DMGameState.Instance;
            int hash = mine + 17;
            if (state == null)
            {
                return hash;
            }
            for (int i = 0; i < state.Players.Count; i++)
            {
                DMPlayerEntry entry = state.Players[i];
                hash = hash * 31 + entry.ClientId.GetHashCode();
                hash = hash * 31 + entry.Name.GetHashCode();
                hash = hash * 31 + (entry.Character * 64 + entry.Outfit * 8 + entry.Hat) * 2 + (entry.Ready ? 1 : 0);
            }
            return hash;
        }

        void RefreshPlayers()
        {
            DMGameState state = DMGameState.Instance;
            if (players == null || state == null)
            {
                return;
            }
            text.Clear();
            for (int i = 0; i < state.Players.Count; i++)
            {
                DMPlayerEntry entry = state.Players[i];
                text.Append(entry.Name.ToString())
                    .Append(" · ")
                    .Append(DMCharacters.Get(entry.Character).Name)
                    .Append(" · ")
                    .Append(entry.Ready ? "준비 완료" : "고르는 중")
                    .Append('\n');
            }
            players.text = text.ToString().TrimEnd();
        }
    }
}
