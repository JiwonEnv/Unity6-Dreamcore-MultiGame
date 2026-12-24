using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>What every tool for the hand has (<see cref="DMHandTool"/>): its name, its look, how it lies on the floor.</summary>
    public abstract class DMHandToolData : ScriptableObject
    {
        [Tooltip("화면에 나오는 이름.")]
        public string displayName = "도구";
        [Tooltip("쓰는 단추 옆에 나오는 말.")]
        public string useLabel = "쓰기";
        [Tooltip("들고 있는 동안 화면에 무엇을 보일지.")]
        public DMToolHudData hud;

        [Header("모양")]
        [Tooltip("임시 모양. 프리팹에 진짜 모델을 넣으면 비운다.")]
        public List<DMToolPiece> look = new List<DMToolPiece>();
        [Tooltip("손에 들었을 때 눈을 기준으로 한 자리(m)와 기울기.")]
        public Vector3 holdPosition = new Vector3(0.28f, -0.26f, 0.5f);
        public Vector3 holdEuler = new Vector3(-20f, -8f, 0f);

        [Header("바닥에 놓였을 때")]
        [Tooltip("부딪히는 몸의 크기(m)와 가운데.")]
        public Vector3 size = new Vector3(0.2f, 0.2f, 0.8f);
        public Vector3 center = new Vector3(0f, 0f, 0.3f);
        [Tooltip("켜면 길쭉한 둥근 막대라 굴러간다. 끄면 상자.")]
        public bool isRound;
        [Min(0.1f)] public float massKg = 1f;
        [Tooltip("내려놓을 때 앞으로 던져지는 속도(m/s). 걷던 속도에 더해진다.")]
        [Range(0f, 6f)] public float dropSpeed = 1.2f;
        [Tooltip("구르다 멎는 정도. 크면 금방 멎는다.")]
        [Range(0f, 10f)] public float rollDamping = 1.5f;
    }
}
