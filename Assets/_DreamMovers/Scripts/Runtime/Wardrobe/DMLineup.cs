using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Everyone in the room side by side in the dressing room, each in what they wear now, with a dark shape where a friend
    /// can still come in. Local only: the dolls themselves stay where they are. Names and buttons: <see cref="DMLineupView"/>.
    /// </summary>
    public class DMLineup
    {
        static readonly Color Nobody = new Color(0.09f, 0.06f, 0.12f);

        readonly Transform root;
        readonly DMLookFigure[] figures = new DMLookFigure[DMSession.MaxRoomSize];
        readonly Transform[] places = new Transform[DMSession.MaxRoomSize];
        readonly float spacing;
        float yaw;

        public DMLineup(Transform spot, float spacing)
        {
            this.spacing = spacing;
            root = new GameObject("Lineup").transform;
            root.SetParent(spot, false);
            for (int i = 0; i < places.Length; i++)
            {
                places[i] = new GameObject($"Place_{i}").transform;
                places[i].SetParent(root, false);
                figures[i] = new DMLookFigure(places[i]);
            }
        }

        public void SetOn(bool on) => root.gameObject.SetActive(on);

        /// <summary>Where that place's doll stands, in the world.</summary>
        public Vector3 FeetOf(int place) => places[place].position;

        public float Spacing => spacing;

        public void Tick(DMGameState state, float turnSpeed)
        {
            yaw += turnSpeed * Time.unscaledDeltaTime;
            for (int i = 0; i < places.Length; i++)
            {
                places[i].gameObject.SetActive(i < state.RoomSize);
                places[i].localPosition = Vector3.right * (i - (state.RoomSize - 1) * 0.5f) * spacing;
                if (i < state.Players.Count)
                {
                    DMPlayerEntry entry = state.Players[i];
                    bool me = DMMyLook.TryGetLocal(out DMPlayerEntry mine) && mine.ClientId == entry.ClientId;
                    // Mine at once, not when the room has answered.
                    figures[i].Dress(me ? DMMyLook.Worn : entry.Look);
                    figures[i].Turn(me ? yaw : 0f);
                }
                else
                {
                    figures[i].Shade(Nobody);
                    figures[i].Turn(0f);
                }
            }
        }
    }
}
