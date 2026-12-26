using System.Collections;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// What stands in the workshop while a facility is at these levels: rubble before the first repair, tools after it.
    /// Everything under this object comes and goes together, so anything can be added by putting it under here.
    /// A repair made from a screen waits for the screen to close, so that it is seen.
    /// </summary>
    public class DMShowWithLevel : MonoBehaviour
    {
        const float GrowSeconds = 0.45f;

        [SerializeField] DMFacilityData facility;
        [Tooltip("이 단계부터 보인다. 0은 고치기 전.")]
        [SerializeField, Min(0)] int from;
        [Tooltip("켜면 '이 단계까지만'을 쓴다.")]
        [SerializeField] bool ends;
        [Tooltip("이 단계까지만 보인다.")]
        [SerializeField, Min(0)] int until;

        /// <summary>Unknown until the room's state is here: that first time things are simply there.</summary>
        bool? shown;

        public DMFacilityData Facility => facility;
        public bool IsShown => shown == true;

        public bool Fits(int level) => level >= from && (!ends || level <= until);

        void Update()
        {
            DMWorkshop workshop = DMWorkshop.Instance;
            if (workshop == null || !workshop.IsSpawned)
            {
                return;
            }
            bool now = Fits(workshop.LevelOf(facility));
            if (shown == now || (shown.HasValue && DMStationScreens.IsAnyOpen))
            {
                return;
            }
            bool grows = now && shown.HasValue && !DMSettings.Current.reduceMotion;
            shown = now;
            foreach (Transform part in transform)
            {
                part.gameObject.SetActive(now);
            }
            if (grows)
            {
                StartCoroutine(Grow());
            }
        }

        /// <summary>Up from the floor, a little too far and back.</summary>
        IEnumerator Grow()
        {
            for (float time = 0f; time < GrowSeconds; time += Time.deltaTime)
            {
                float t = time / GrowSeconds - 1f;
                transform.localScale = new Vector3(1f, Mathf.Max(0.01f, 1f + t * t * (2.7f * t + 1.7f)), 1f);
                yield return null;
            }
            transform.localScale = Vector3.one;
        }
    }
}
