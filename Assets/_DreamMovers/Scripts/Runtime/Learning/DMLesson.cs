using System;
using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>One trick, how often it works before the monsters catch on, and how much they make of it.</summary>
    [Serializable]
    public class DMLesson
    {
        [Serializable]
        public struct Step
        {
            [Tooltip("이만큼 통하면 이 단계가 된다.")]
            [Min(1)] public int times;
            [Tooltip("몬스터가 달라지는 정도. 뜻은 수법마다 다르다: 목록 위의 설명.")]
            public float amount;
            [Tooltip("이 단계가 될 때 모두의 화면에 나오는 말. 두 줄로 짧게.")]
            public string words;
        }

        public DMTrick trick;
        [Tooltip("누가 배우나. 이 파일에서 알아보기 위한 이름이고 화면에는 나오지 않는다.")]
        public string who;
        [Tooltip("끄면 이 수법은 배우지 않는다.")]
        public bool enabled = true;
        [Tooltip("한 번 센 뒤 이 시간(초) 동안은 다시 세지 않는다. 한 번 쓴 것을 여러 번 세지 않게.")]
        [Min(0f)] public float restSeconds = 8f;
        [Tooltip("이 거리(m) 안에서 되풀이된 것만 센다. 0이면 어디서든.")]
        [Min(0f)] public float samePlace;
        public List<Step> steps = new List<Step>();
        [Tooltip("이 수법을 오래 안 써서 한 단계 잊을 때 모두의 화면에 나오는 말. 두 줄로 짧게. 비우면 조용히 잊는다.")]
        public string forgotten;

        /// <summary>0 before the first step.</summary>
        public int LevelAt(int times)
        {
            int level = 0;
            while (level < steps.Count && times >= steps[level].times)
            {
                level++;
            }
            return level;
        }
    }
}
