using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// Notices the moments that change the round and tells the player: a delivery, an antique cracked
    /// or broken, a friend caught or back up. Every machine sees them for itself in the synced numbers, nothing extra is sent.
    /// </summary>
    public class DMHudMoments
    {
        readonly DMHudNews news;
        readonly DMFloatingNotes notes;
        /// <summary>What each antique was worth when last seen.</summary>
        readonly Dictionary<DMValuable, int> values = new Dictionary<DMValuable, int>();
        readonly List<DMValuable> gone = new List<DMValuable>();
        /// <summary>Everyone who is a cotton ball now, with the name (they may have left when it is needed).</summary>
        readonly Dictionary<ulong, string> caught = new Dictionary<ulong, string>();
        readonly List<ulong> up = new List<ulong>();
        /// <summary>Tasks already done, by kind and name.</summary>
        readonly HashSet<(DMObjectiveKind, Unity.Collections.FixedString64Bytes)> done = new HashSet<(DMObjectiveKind, Unity.Collections.FixedString64Bytes)>();
        DMGameState watched;
        DMDreamWeather weather;
        DMFavorState favor;
        /// <summary>The last page of the monster notebook that was told.</summary>
        DMMonsterPage met;
        int collected;
        int broken;

        /// <summary>This player has seen a delivery since the game was started: no need to explain it again.</summary>
        public static bool SawDelivery { get; private set; }

        public DMHudMoments(VisualElement newsList, VisualElement noteLayer)
        {
            news = new DMHudNews(newsList);
            notes = new DMFloatingNotes(noteLayer);
        }

        /// <summary>Every frame of the round, also behind a menu, so that nothing old is told when it closes.</summary>
        public void Watch(DMGameState state)
        {
            if (watched != state)
            {
                // A new dream: what is there already is no news.
                watched = state;
                collected = state.CollectedValue;
                broken = state.BrokenValue;
                values.Clear();
                caught.Clear();
                done.Clear();
                met = DMMonsterBook.LatestMet;
                weather = null;
                favor = DMFavorState.Open;
                WatchTasks(state, false);
            }
            WatchWeather(state);
            WatchFavor();
            WatchNumbers(state);
            WatchTasks(state, true);
            WatchAntiques();
            WatchFriends(state);
            WatchNotebook();
        }

        public void Draw(Camera view)
        {
            news.Update();
            notes.Update(view);
        }

        /// <summary>The first thing in a dream: what is different about this one.</summary>
        void WatchWeather(DMGameState state)
        {
            if (state.Weather != weather)
            {
                weather = state.Weather;
                if (weather != null)
                {
                    news.Add(weather.Line, false);
                }
            }
        }

        void WatchFavor()
        {
            DMFavors favors = DMFavors.Instance;
            if (favors == null || favors.Current == null || favors.State == favor)
            {
                return;
            }
            favor = favors.State;
            if (favor == DMFavorState.Kept)
            {
                news.Add(DMText.With($"특별 부탁을 지켰다  ·  {favors.Current.Title}"), false);
            }
            else if (favor == DMFavorState.Missed)
            {
                news.Add(DMText.With($"특별 부탁을 놓쳤다  ·  {favors.Current.Title}"), true);
            }
        }

        void WatchNumbers(DMGameState state)
        {
            if (state.CollectedValue > collected)
            {
                SawDelivery = true;
                news.Add(DMWorth.ShowsNumbers ? DMText.With($"납품 +{state.CollectedValue - collected:N0}") : DMText.Of("골동품을 납품했다"), false);
            }
            collected = state.CollectedValue;
            if (state.BrokenValue > broken)
            {
                news.Add(DMWorth.ShowsNumbers ? DMText.With($"골동품이 깨졌다  −{state.BrokenValue - broken:N0}") : DMText.Of("골동품이 깨졌다"), true);
            }
            broken = state.BrokenValue;
        }

        void WatchNotebook()
        {
            if (DMMonsterBook.LatestMet != met)
            {
                met = DMMonsterBook.LatestMet;
                news.Add(DMText.With($"몬스터 수첩에 적었다  ·  {met.Title}"), false);
            }
        }

        void WatchTasks(DMGameState state, bool tell)
        {
            for (int i = 0; i < state.Objectives.Count; i++)
            {
                DMObjectiveProgress task = state.Objectives[i];
                // Smears and footprints can undo cleaning: told again when it is done again.
                if (!task.IsComplete)
                {
                    done.Remove((task.Kind, task.Name));
                }
                else if (done.Add((task.Kind, task.Name)) && tell)
                {
                    news.Add(DMText.With($"할 일을 마쳤다  ·  {task.Label}"), false);
                }
            }
        }

        void WatchAntiques()
        {
            foreach (DMValuable item in DMValuable.All)
            {
                if (!item.ShowsPrice)
                {
                    continue;
                }
                int now = item.CurrentValue;
                if (values.TryGetValue(item, out int before) && now < before && now > 0)
                {
                    notes.Add(DMWorth.ShowsNumbers ? DMText.With($"금이 갔다  −{before - now:N0}") : DMText.Of("금이 갔다"), item.transform.position + Vector3.up * (item.Size.magnitude * 0.5f + 0.35f));
                }
                values[item] = now;
            }
            gone.Clear();
            foreach (DMValuable item in values.Keys)
            {
                if (item == null || !item.IsSpawned)
                {
                    gone.Add(item);
                }
            }
            foreach (DMValuable item in gone)
            {
                values.Remove(item);
            }
        }

        void WatchFriends(DMGameState state)
        {
            foreach (DMCottonBall ball in DMCottonBall.Balls)
            {
                ulong id = ball.DownedClient;
                if (caught.ContainsKey(id) || !state.TryGetPlayer(id, out DMPlayerEntry entry))
                {
                    continue;
                }
                caught.Add(id, entry.Name.ToString());
                // The caught player reads it large in the middle of the screen.
                if (IsMe(id))
                {
                    DMPadRumble.Caught();
                }
                else
                {
                    news.Add(ball.Cause.IsKnown
                        ? DMText.With($"{entry.Name}의 솜이 터졌다!  {DMCaughtWords.Line(ball.Cause)}")
                        : DMText.With($"{entry.Name}의 솜이 터졌다!  솜뭉치를 오르골에 놓으면 다시 일어난다"), true);
                }
            }
            up.Clear();
            foreach (ulong id in caught.Keys)
            {
                if (DMCottonBall.ForClient(id) == null)
                {
                    up.Add(id);
                }
            }
            foreach (ulong id in up)
            {
                // The ball is also gone when the player left. Someone alone is told by DMSoloGetUp, at the top of the screen.
                bool isTold = IsMe(id) && state.Players.Count == 1;
                if (!isTold && state.TryGetPlayer(id, out _) && state.RoundState == DMRoundState.Playing)
                {
                    news.Add(IsMe(id) ? DMText.Of("다시 일어났다!") : DMText.With($"{caught[id]} 님이 다시 일어났다"), false);
                }
                caught.Remove(id);
            }
        }

        static bool IsMe(ulong id) => Unity.Netcode.NetworkManager.Singleton != null && Unity.Netcode.NetworkManager.Singleton.LocalClientId == id;
    }
}
