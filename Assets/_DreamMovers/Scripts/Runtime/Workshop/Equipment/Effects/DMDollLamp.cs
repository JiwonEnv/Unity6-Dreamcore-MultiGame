using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>Part of the doll: the light of a carried lamp (<see cref="DMLampEffect"/>), where the doll looks, for everyone.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(DMDollEquipment))]
    public class DMDollLamp : NetworkBehaviour
    {
        readonly NetworkVariable<bool> on = new NetworkVariable<bool>();
        DMDollEquipment equipment;
        Light beam;

        public bool IsOn => on.Value;
        /// <summary>It lights right now on this machine (tests).</summary>
        public bool IsShining => beam != null && beam.enabled;

        void Awake() => equipment = GetComponent<DMDollEquipment>();

        public void ServerSwitch() => on.Value = !on.Value;

        void LateUpdate()
        {
            DMLampEffect lamp = on.Value ? equipment.Find<DMLampEffect>() : null;
            bool shines = lamp != null && !equipment.Doll.IsHiding;
            if (!shines)
            {
                if (beam != null)
                {
                    beam.enabled = false;
                }
                return;
            }
            if (beam == null)
            {
                beam = new GameObject("Lamp").AddComponent<Light>();
                beam.transform.SetParent(transform, false);
                beam.type = LightType.Spot;
                beam.shadows = LightShadows.Soft;
            }
            beam.enabled = true;
            beam.range = lamp.range;
            beam.spotAngle = lamp.angle;
            beam.innerSpotAngle = lamp.angle * 0.5f;
            beam.intensity = lamp.intensity;
            beam.color = lamp.color;
            // Beside and ahead of the eyes, clear of the doll's own body.
            Quaternion view = equipment.Doll.ViewRotation;
            beam.transform.SetPositionAndRotation(equipment.Doll.EyePosition + view * new Vector3(0.15f, -0.1f, 0.35f), view);
        }
    }
}
