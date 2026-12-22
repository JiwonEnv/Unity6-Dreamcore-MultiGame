using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Part, on the room's state: the moments of the round and the workshop that every machine sees for itself in the
    /// synced numbers (banked, way out open, dream stirs, result, coins, repairs).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(DMGameState))]
    public class DMRoundSounds : MonoBehaviour
    {
        DMGameState state;
        DMRoundState lastRound;
        int lastCollected;
        bool wasOpen;
        bool wasStirring;
        int lastMoney;
        int lastLevels;
        bool wasTrading;

        void Awake() => state = GetComponent<DMGameState>();

        void Update()
        {
            if (!state.IsSpawned)
            {
                return;
            }
            DMRoundState round = state.RoundState;
            bool playing = round == DMRoundState.Playing;
            if (round != lastRound && lastRound == DMRoundState.Playing)
            {
                DMSounds.Play(round == DMRoundState.Success ? DMSoundCue.Success : round == DMRoundState.Failed ? DMSoundCue.Failure : DMSoundCue.None);
            }
            lastRound = round;

            if (playing && state.CollectedValue > lastCollected)
            {
                DMSounds.Play(DMSoundCue.Banked);
            }
            lastCollected = state.CollectedValue;

            if (state.EscapeOpen && !wasOpen)
            {
                DMSounds.Play(DMSoundCue.EscapeOpens);
            }
            wasOpen = state.EscapeOpen;

            bool stirring = DMDreamStir.Instance != null && DMDreamStir.Instance.IsStirring;
            if (stirring && !wasStirring)
            {
                DMSounds.Play(DMSoundCue.DreamStirs);
            }
            wasStirring = stirring;

            WatchWorkshop();
        }

        /// <summary>Only while standing in the workshop: the numbers also move with settlements and a new run.</summary>
        void WatchWorkshop()
        {
            DMWorkshop workshop = DMWorkshop.Instance;
            bool trading = workshop != null && workshop.IsOpen && DMRoomFlow.InWorkshop;
            int money = trading ? workshop.Status.Money : 0;
            int levels = 0;
            if (trading)
            {
                foreach (DMFacilityData facility in workshop.Rules.facilities)
                {
                    levels += workshop.LevelOf(facility);
                }
            }
            if (trading && wasTrading)
            {
                if (levels > lastLevels)
                {
                    DMSounds.Play(DMSoundCue.Repair);
                }
                else if (money != lastMoney)
                {
                    DMSounds.Play(DMSoundCue.Coins);
                }
            }
            wasTrading = trading;
            lastMoney = money;
            lastLevels = levels;
        }
    }
}
