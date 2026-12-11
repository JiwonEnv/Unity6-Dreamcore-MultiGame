using System;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>One time-of-day look (e.g. day, dusk, night) as an asset a person can edit and share.</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Sky/Time Profile (시간대 프로필)", fileName = "DMSkyTime_New")]
    public class DMSkyTimeProfile : ScriptableObject
    {
        /// <summary>Raised when any sky asset is edited in the inspector, so open DMSkyWorlds re-apply.</summary>
        public static event Action Changed;

        [TextArea(1, 3)] public string note;
        public DMSkyLook look;

        internal static void RaiseChanged() => Changed?.Invoke();

        void OnValidate() => RaiseChanged();
    }
}
