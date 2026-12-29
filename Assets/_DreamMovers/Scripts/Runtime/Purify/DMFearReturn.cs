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
            public DMFearSettings How;
            public float At;
        }

        readonly Action<DMValuableData, Vector3, DMFearSettings> placeAgain;
        readonly Dictionary<DMFear, DMValuableData> watched = new Dictionary<DMFear, DMValuableData>();
        readonly List<Waiting> waiting = new List<Waiting>();

        /// <param name="placeAgain">Puts one down somewhere away from where it burst and from the dolls, as its settings say.</param>
        public DMFearReturn(Action<DMValuableData, Vector3, DMFearSettings> placeAgain)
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
                waiting.Add(new Waiting { Data = data, BurstAt = fear.transform.position, How = fear.Settings, At = Time.time + fear.Settings.returnAfterSeconds });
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
                    placeAgain(now.Data, now.BurstAt, now.How);
                }
            }
        }
    }
}
