using UnityEngine;

namespace DreamMovers
{
    /// <summary>Part of the doll: crouching, keeping still and carrying something big, as reasons to be noticed more or less. Server only.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(DMDoll))]
    public class DMDollExposure : MonoBehaviour, IDMExposure
    {
        [SerializeField] DMExposureSettings settings;

        DMDoll doll;

        void Awake() => doll = GetComponent<DMDoll>();

        bool IsCarryingHeavy => doll.Grab.HeldValuable != null && doll.Grab.HeldValuable.MassKg >= settings.heavyKg;

        public float SpotScale => (doll.IsCrouched ? settings.crouchedSpot : 1f)
            * (doll.ServerSpeed < settings.stillSpeed ? settings.stillSpot : 1f)
            * (IsCarryingHeavy ? settings.heavySpot : 1f);

        public float FootstepScale => IsCarryingHeavy ? settings.heavyFootsteps : 1f;
    }
}
