using System;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// A tool's work: held up before the eyes for as long as its button is down, it shows a map of the place
    /// (<see cref="DMMapView"/>), and friends looking over the shoulder see it, too. Only that it is up goes over the network;
    /// every machine draws the map from where things already are. Down in the hand it does nothing at all.
    /// </summary>
    public class DMMapDevice : DMToolWork
    {
        readonly NetworkVariable<bool> open = new NetworkVariable<bool>();
        /// <summary>Its holder's machine: the button is down.</summary>
        bool pressed;
        DMMapView view;
        float raised;
        float nextRefresh;

        public override Type DataType => typeof(DMMapDeviceData);
        DMMapDeviceData Own => (DMMapDeviceData)Tool.ToolData;
        static DMMapSettings Settings => DMGameState.Instance != null ? DMGameState.Instance.Settings.map : null;
        static bool HasMap => DMMapGround.Current != null && Settings != null;

        bool IsUp => HasMap && (pressed || open.Value);
        /// <summary>The map can be read now; null while it is down.</summary>
        public DMMapView Shown => view != null && view.gameObject.activeSelf ? view : null;

        public override DMToolHudState HudState => new DMToolHudState
        {
            Charge = 0f,
            Readiness = 1f,
            RefusedAt = -100f,
            FillsView = IsUp,
            Blocked = HasMap ? null : DMText.Of("여기는 지도에 없는 곳이다")
        };

        // ---- Its holder's machine ----

        public override bool OwnerPress(DMDoll by)
        {
            pressed = HasMap;
            if (pressed)
            {
                DMSounds.Play(Own.openSound);
            }
            return false;
        }

        public override bool OwnerRelease(DMDoll by, Vector3 aim, out float power)
        {
            pressed = false;
            return base.OwnerRelease(by, aim, out power);
        }

        public override void OwnerCancel() => pressed = false;

        // ---- Server ----

        public override void ServerHold(bool on) => open.Value = on;
        public override void OnLetGo() => open.Value = false;

        // ---- Look ----

        public override void PoseInHand(Vector3 eye, Quaternion sight)
        {
            raised = Mathf.MoveTowards(raised, IsUp ? 1f : 0f, Time.deltaTime / Own.openSeconds);
            float up = Mathf.SmoothStep(0f, 1f, raised);
            Look.SetPositionAndRotation(eye + sight * Vector3.Lerp(Own.holdPosition, Own.openPosition, up),
                sight * Quaternion.Slerp(Quaternion.Euler(Own.holdEuler), Quaternion.Euler(Own.openEuler), up));
            ShowMap(HasMap && raised > 0f);
        }

        public override void PoseLoose()
        {
            pressed = false;
            raised = 0f;
            ShowMap(false);
        }

        void ShowMap(bool on)
        {
            if (view == null)
            {
                if (!on)
                {
                    return;
                }
                view = DMMapView.Create(Look, Settings);
                view.transform.localPosition = Own.screenPosition;
                view.transform.localScale = Vector3.one * Own.screenSize;
                view.gameObject.SetActive(false);
            }
            if (view.gameObject.activeSelf != on)
            {
                view.gameObject.SetActive(on);
                nextRefresh = 0f;
            }
            if (on && Time.time >= nextRefresh)
            {
                nextRefresh = Time.time + 1f / Settings.refreshesPerSecond;
                view.Refresh(DMMapGround.Current, Holder);
            }
        }
    }
}
