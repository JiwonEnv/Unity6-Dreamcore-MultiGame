using System;
using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// How well something hears (<see cref="DMHearingSense"/>). Shared by monsters with the same ears. A kind of sound that is
    /// not listed is heard the plain way, so old assets keep working when a new kind is added.
    /// </summary>
    [CreateAssetMenu(menuName = "Dream Movers/Monsters/Hearing (청각)", fileName = "DMHearing_New")]
    public class DMHearingSettings : ScriptableObject
    {
        [Serializable]
        public class Rule
        {
            public DMNoiseKind kind;
            [Tooltip("이 소리는 아예 못 듣는다.")]
            public bool ignored;
            [Tooltip("들리는 거리의 배율. 1이면 그대로.")]
            [Min(0f)] public float reach = 1f;
            [Tooltip("벽에 막혀도 작아지지 않는다.")]
            public bool throughWalls;
            [Tooltip("바로 옆에서 나도 듣는다. 끄면 '가까운 소리 무시' 거리 안에서는 못 듣는다.")]
            public bool evenWhenClose;
            [Tooltip("거리와 상관없이 큰 소리로 친다.")]
            public bool alwaysLoud;
            [Tooltip("작은 소리 하나가 의심을 쌓는 정도의 배율. 발소리처럼 자주 나는 소리는 낮춘다.")]
            [Min(0f)] public float strength = 1f;
        }

        [Tooltip("귀의 높이(m).")]
        [Min(0f)] public float earHeight = 1.28f;
        [Tooltip("이보다(m) 가까운 소리는 무시한다. 자기가 넘어뜨린 물건을 쫓지 않게.")]
        [Min(0f)] public float ignoreWithin = 2.5f;
        [Tooltip("들리는 거리가 이만큼(m) 이상인 소리는 큰 소리다.")]
        [Min(0f)] public float loudRadius = 7.5f;
        [Tooltip("작은 소리가 바로 옆에서 한 번 났을 때 쌓이는 의심. 1이 되면 큰 소리처럼 달려간다.")]
        [Range(0f, 1f)] public float faintNear = 0.95f;
        [Tooltip("작은 소리가 겨우 들릴 만큼 멀 때 쌓이는 의심. 사이의 거리는 고르게 줄어든다.")]
        [Range(0f, 1f)] public float faintFar = 0.5f;
        [Tooltip("가득 찬 의심이 다 식기까지 걸리는 시간(초).")]
        [Min(0.1f)] public float forgetSeconds = 8f;
        [Tooltip("이 거리(m) 안에서 난 소리는 같은 자리의 소리로 보고 의심을 더한다. 더 멀면 따로 센다.")]
        [Min(0f)] public float samePlaceMetres = 4f;
        [Tooltip("벽 너머 소리는 이 배만큼 멀게 들린다.")]
        [Min(1f)] public float wallMuffle = 1.6f;
        [Tooltip("소리 난 자리를 잘못 짚는 정도. 거리의 이 비율만큼 빗나간다.")]
        [Range(0f, 1f)] public float aimErrorShare = 0.12f;
        [Tooltip("아무리 멀어도 이보다(m) 더 빗나가지 않는다.")]
        [Min(0f)] public float maxAimError = 2f;
        [Tooltip("소리 종류마다 다르게 듣는 규칙. 없는 종류는 보통으로 듣는다.")]
        public List<Rule> rules = new List<Rule>();

        /// <summary>How a sound comes across with nothing in between, the first time.</summary>
        /// <param name="radius">How far the sound carries (m).</param>
        public DMLoudness InTheOpen(DMNoiseKind kind, float radius, float distance)
        {
            Rule rule = RuleFor(kind);
            radius *= rule.reach;
            if (rule.ignored || distance > radius || (distance < ignoreWithin && !rule.evenWhenClose))
            {
                return DMLoudness.Unheard;
            }
            return rule.alwaysLoud || radius >= loudRadius ? DMLoudness.Loud : DMLoudness.Faint;
        }

        /// <summary>How much one faint sound adds to the suspicion, heard from so far of the metres it carries.</summary>
        public float FaintStrength(DMNoiseKind kind, float heardFrom, float radius) =>
            Mathf.Lerp(faintNear, faintFar, radius > 0f ? heardFrom / radius : 1f) * RuleFor(kind).strength;

        static readonly Rule Plain = new Rule();

        public Rule RuleFor(DMNoiseKind kind)
        {
            foreach (Rule rule in rules)
            {
                if (rule.kind == kind)
                {
                    return rule;
                }
            }
            return Plain;
        }
    }
}
