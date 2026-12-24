using System;
using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Server: a frightened antique that broke turns up again somewhere else after a while, so the task can always be done.
    /// <see cref="DMLevelFiller"/> says which antiques to watch and puts them back.
    /// </summary>
    public sealed class DMFearReturn : IDisposable
    {
        struct Waiting
        {
            public DMValuableData Data;
            public Vector3 BurstAt;
            public float Away;
            public float At;
        }

        readonly Action<DMValuableData, Vector3, float> placeAgain;
        readonly Dictionary<DMFear, DMValuableData> watched = new Dictionary<DMFear, DMValuableData>();
        readonly List<Waiting> waiting = new List<Waiting>();

        /// <param name="placeAgain">Puts one down somewhere at least this far (m) from where it burst.</param>
        public DMFearReturn(Action<DMValuableData, Vector3, float> placeAgain)
        {
            this.placeAgain = placeAgain;
            DMFear.Burst += OnBurst;
        }

        public void Dispose() => DMFear.Burst -= OnBurst;

        public void Watch(DMFear fear, DMValuableData data) => watched[fear] = data;

        void OnBurst(DMFear fear)
        {
            if (watched.Remove(fear, out DMValuableData data))
            {
                waiting.Add(new Waiting { Data = data, BurstAt = fear.transform.position, Away = fear.Settings.returnDistance, At = Time.time + fear.Settings.returnAfterSeconds });
            }
        }

        /// <summary>Now and then: whoever's time has come.</summary>
        public void Tick()
        {
            for (int i = waiting.Count - 1; i >= 0; i--)
            {
                if (Time.time >= waiting[i].At)
                {
                    Waiting now = waiting[i];
                    waiting.RemoveAt(i);
                    placeAgain(now.Data, now.BurstAt, now.Away);
                }
            }
        }
    }
}
