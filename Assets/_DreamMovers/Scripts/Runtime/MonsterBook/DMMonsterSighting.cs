using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Fills this player's monster notebook, on the room's state. Every machine for itself, from what is on its own screen
    /// and the synced numbers, so nothing extra is sent. Only dreams of a run count.
    /// </summary>
    public class DMMonsterSighting : MonoBehaviour
    {
        const float Every = 0.2f;
        [Tooltip("이 시간(초) 동안 화면에 보이면 만난 것으로 친다.")]
        [SerializeField, Min(0f)] float seconds = 0.8f;
        [Tooltip("이보다 멀리(m) 있으면 보여도 만난 것이 아니다.")]
        [SerializeField, Min(1f)] float farthest = 18f;

        readonly Dictionary<DMMonster, float> watched = new Dictionary<DMMonster, float>();
        readonly HashSet<DMMonster> goneNow = new HashSet<DMMonster>();
        /// <summary>The ball this player was, already written down.</summary>
        DMCottonBall ball;
        float next;

        void Update()
        {
            if (Time.time < next)
            {
                return;
            }
            next = Time.time + Every;
            DMGameState state = DMGameState.Instance;
            if (state == null || !state.IsSpawned || DMWorkshop.Instance == null || !DMWorkshop.Instance.IsOpen)
            {
                return;
            }
            if (state.RoundState != DMRoundState.Playing)
            {
                // Being caught may be what ended it.
                if (state.RoundState == DMRoundState.Failed)
                {
                    NoteCaught(state);
                }
                watched.Clear();
                goneNow.Clear();
                return;
            }
            NoteCaught(state);
            foreach (DMMonster monster in DMMonster.All)
            {
                NoteGone(monster);
                Look(monster);
            }
        }

        void NoteCaught(DMGameState state)
        {
            DMCottonBall mine = DMCottonBall.ForClient(state.NetworkManager.LocalClientId);
            if (mine != null && mine != ball && mine.Cause.IsKnown)
            {
                DMMonsterBook.CaughtBy(DMMonsterPages.Current.Called(mine.Cause.Monster.ToString()), mine.Cause.Why);
            }
            ball = mine;
        }

        /// <summary>Whoever struck the last blow: everyone in the dream drove it off.</summary>
        void NoteGone(DMMonster monster)
        {
            if (monster.Health == null || !monster.Health.IsDefeated)
            {
                goneNow.Remove(monster);
            }
            else if (goneNow.Add(monster))
            {
                DMMonsterBook.DroveOff(DMMonsterPages.Current.Of(monster));
            }
        }

        void Look(DMMonster monster)
        {
            DMMonsterPage page = DMMonsterPages.Current.Of(monster);
            if (page == null || DMMonsterBook.Of(page) != null)
            {
                return;
            }
            watched.TryGetValue(monster, out float so);
            so = IsInView(monster) ? so + Every : 0f;
            watched[monster] = so;
            if (so >= seconds)
            {
                DMMonsterBook.Meet(page);
            }
        }

        bool IsInView(DMMonster monster)
        {
            DMViewCamera view = DMViewCamera.Instance;
            if (view == null || view.Camera == null || view.Photo.IsOpen || DMOutGameUI.CoversScreen || (monster.Health != null && monster.Health.IsDefeated))
            {
                return false;
            }
            Vector3 body = monster.transform.position + Vector3.up * monster.Height * 0.7f;
            Vector3 on = view.Camera.WorldToViewportPoint(body);
            Transform self = DMDoll.Local != null ? DMDoll.Local.transform : null;
            return on.z > 0f && on.z < farthest && on.x > 0.03f && on.x < 0.97f && on.y > 0.03f && on.y < 0.97f
                && !DMPhysics.StaticLinecast(view.Camera.transform.position, body, self, monster.transform);
        }
    }
}
