using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>What the HUD tells about monsters: the butler's "?" and "!", the horse's bells, a hand reaching out, what a blow left.</summary>
    public class DMMonsterCues
    {
        readonly DMHudPen pen;
        readonly float jingleDistance;

        /// <param name="jingleDistance">The bells are shown within this distance (m).</param>
        public DMMonsterCues(DMHudPen pen, float jingleDistance)
        {
            this.pen = pen;
            this.jingleDistance = jingleDistance;
        }

        public void Draw(Camera view)
        {
            Vector3 listener = view.transform.position;
            float jingle = 0f;
            bool charging = false;
            bool grabbing = false;
            foreach (DMMonster monster in DMMonster.All)
            {
                if (monster.Health != null)
                {
                    if (monster.Health.IsDefeated)
                    {
                        continue;
                    }
                    DrawHealth(view, monster);
                }
                DMMonsterState state = monster.State;
                // Reaching for this player's doll: the moment to get away.
                grabbing |= NetworkManager.Singleton != null && monster.IsReachingFor(NetworkManager.Singleton.LocalClientId);
                if (monster is DMButler butler)
                {
                    // A faint "?" while it is noticing someone, a clear one once it comes to check, "?!" when it is nearly
                    // sure (or searching), "!" once it has.
                    bool chasing = state == DMMonsterState.Chase;
                    bool wary = state == DMMonsterState.Wary || state == DMMonsterState.Search;
                    bool uneasy = wary || state == DMMonsterState.Suspicious;
                    float suspicion = butler.Suspicion;
                    if ((!chasing && !uneasy && suspicion < 0.05f) || !DMHudPen.Project(view, monster.transform.position + Vector3.up * (monster.Height + 0.5f), out Vector2 at))
                    {
                        continue;
                    }
                    Color mark = chasing ? DMHudPen.Warning : Color.Lerp(DMHudPen.Paper, DMHudPen.Warning, wary ? Mathf.Max(0.7f, suspicion) : suspicion);
                    mark.a *= uneasy || chasing ? 1f : Mathf.Lerp(0.35f, 0.8f, suspicion / 0.25f);
                    pen.Text(chasing ? "!" : wary ? "?!" : "?", at, mark, chasing ? 44 : Mathf.RoundToInt((uneasy ? 30f : 20f) + 12f * suspicion));
                }
                // Its bells ring while it moves (charging, searching, walking back), not while it stands listening.
                else if (monster is DMBellHorse && state != DMMonsterState.Idle && state != DMMonsterState.Alert)
                {
                    float distance = Vector3.Distance(listener, monster.transform.position);
                    jingle = Mathf.Max(jingle, 1f - distance / jingleDistance);
                    charging |= state == DMMonsterState.Charge && distance < jingleDistance;
                }
            }
            // Under the result its own words stand there.
            if (jingle > 0f && !DMResultView.IsShowing)
            {
                Color color = charging ? DMHudPen.Warning : DMHudPen.Paper;
                color.a = Mathf.Clamp01(0.25f + jingle);
                pen.Text(charging ? "딸랑딸랑딸랑! 종소리가 달려온다" : "딸랑… 딸랑…", new Vector2(Screen.width * 0.5f, DMHudPen.Above(0.82f, 160f)), color, Mathf.RoundToInt(14f + 10f * jingle));
            }
            if (grabbing)
            {
                pen.Text("손이 뻗어 온다! 피해!", new Vector2(Screen.width * 0.5f, Screen.height * 0.62f), DMHudPen.Warning, 30);
            }
        }

        /// <summary>What is left of a monster, for a few seconds after a blow.</summary>
        void DrawHealth(Camera view, DMMonster monster)
        {
            const float ShowSeconds = 3f;
            DMMonsterHealth health = monster.Health;
            float since = Time.time - health.LastHurt;
            if (since > ShowSeconds || !DMHudPen.Project(view, monster.transform.position + Vector3.up * (monster.Height + 0.2f), out Vector2 at))
            {
                return;
            }
            // Close up its head is behind the task list and the news: then right under the crosshair.
            if (at.y < Screen.height * 0.46f)
            {
                at.y = Screen.height * 0.54f;
            }
            Color color = health.IsStaggered ? DMHudPen.Good : DMHudPen.Paper;
            color.a = Mathf.Clamp01((ShowSeconds - since) * 2f);
            pen.Text(new string('●', health.Left) + new string('○', health.Max - health.Left), at, color, 26);
        }
    }
}
