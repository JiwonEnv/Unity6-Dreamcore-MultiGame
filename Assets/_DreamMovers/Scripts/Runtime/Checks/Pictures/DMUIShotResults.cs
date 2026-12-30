using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>Pictures of the pause screen, being caught and the results.</summary>
    public class DMUIShotResults : DMUIShotPart
    {
        public DMUIShotResults(DMUIShots uishots) : base(uishots)
        {
        }

        /// <summary>The pause screen and the camera that flies.</summary>
        public IEnumerator Pause()
        {
            DMOutGameUI.Instance.OpenPause();
            yield return Capture("11_pause");
            DMParticipantList.Forced = true;
            for (ulong i = 0; i < 3; i++)
            {
                DMGameState.Instance.Players.Add(new DMPlayerEntry { ClientId = 901 + i, Name = "이름이열두글자나되는친구" });
            }
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Capture("11_pause_together");
            DMParticipantList.Forced = false;
            while (DMGameState.Instance.Players.Count > 1)
            {
                DMGameState.Instance.Players.RemoveAt(DMGameState.Instance.Players.Count - 1);
            }
            DMPhotoFiles.Folder = Path.Combine(shots.Folder, "photos");
            DMOutGameUI.Instance.Show(DMOutGameScreen.Photo);
            DMViewCamera.Instance.Photo.Scripted = new DMPhotoInput { Move = new Vector2(0.3f, -1f), Rise = 0.4f, Fast = true };
            yield return new WaitForSecondsRealtime(0.5f);
            DMViewCamera.Instance.Photo.Scripted = default(DMPhotoInput);
            DMOutGameUI.Instance.PhotoView.Shoot();
            yield return new WaitUntil(() => DMOutGameUI.Instance.PhotoView.LastPath != null);
            yield return Capture("11a_photo");
            DMViewCamera.Instance.Photo.Scripted = null;
            DMOutGameUI.Instance.Show(DMOutGameScreen.None);
        }

        /// <summary>Caught, watching friends, and the longest results there can be.</summary>
        public IEnumerator Results()
        {
            // The longest words there are for being caught, first in the dream, then under the verdict.
            DMGameMode.Instance.IgnoreAllDown = true;
            DMDoll.Local.Down(new DMCaughtCause { Monster = "종 달린 말", Why = DMCaughtWhy.HeardBell });
            yield return new WaitForSecondsRealtime(1f);
            yield return Capture("11b_caught");
            yield return FriendsToWatch();
            // Four with the longest names and titles there are.
            ulong[] others = { 901, 902, 903 };
            foreach (ulong other in others)
            {
                DMGameState.Instance.Players.Add(new DMPlayerEntry { ClientId = other, Name = "이름이열두글자나되는친구" });
            }
            DMGameState.Instance.AddBroken(1200);
            DMDeeds.Add(901, DMDeed.Walked, 1234f);
            DMDeeds.Add(902, DMDeed.Carried, 1234f);
            DMGameMode.Instance.SoloGetUp.Left = 0;
            DMGameMode.Instance.IgnoreAllDown = false;
            yield return new WaitUntil(() => DMResultView.IsShowing);
            yield return new WaitForSecondsRealtime(3f);
            yield return Capture("12_result");
            // A win with every line there can be.
            DMFavors.Instance.Begin(LongestFavor);
            DMWorkshop.Instance.DebugShow(new DMRoundSettlement { Round = 12, Success = true, LootCount = 14, LootValue = 12400, Reward = 4400, FavorReward = 1200, ReputationChange = 30, Money = 23450, ToolsHome = 0x3F, ToolsLost = 0xC0 });
            yield return new WaitForSecondsRealtime(3f);
            yield return Capture("12b_result_won");
            while (DMGameState.Instance != null && DMGameState.Instance.Players.Count > 1)
            {
                DMGameState.Instance.Players.RemoveAt(DMGameState.Instance.Players.Count - 1);
            }
        }

        /// <summary>The row of friends with the longest names there are: one is up, one caught. The friend here is a doll of the host's with another number.</summary>
        IEnumerator FriendsToWatch()
        {
            const ulong Standing = 901;
            var players = DMGameState.Instance.Players;
            players.Add(new DMPlayerEntry { ClientId = Standing, Name = "이름이열두글자나되는친구" });
            players.Add(new DMPlayerEntry { ClientId = Standing + 1, Name = "이름이열두글자인둘째친구" });
            players.Add(new DMPlayerEntry { ClientId = Standing + 2, Name = "셋째" });
            Transform hall = DMGameMode.Instance.Generator.transform;
            var prefab = Unity.Netcode.NetworkManager.Singleton.NetworkConfig.Prefabs.Prefabs.First(p => p.Prefab.GetComponent<DMDoll>() != null).Prefab;
            var friend = Object.Instantiate(prefab, hall.TransformPoint(new Vector3(0f, 0.05f, 0.5f)), hall.rotation).GetComponent<Unity.Netcode.NetworkObject>();
            friend.SpawnWithOwnership(Standing, true);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("11c_friends_to_watch");
            DMViewCamera.Instance.Spectator.Turn(1);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("11d_friends_screen");
            DMViewCamera.Instance.Spectator.GoHome();
            friend.Despawn(true);
            while (players.Count > 1)
            {
                players.RemoveAt(players.Count - 1);
            }
        }
    }
}
