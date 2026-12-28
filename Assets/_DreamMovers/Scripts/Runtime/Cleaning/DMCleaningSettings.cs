using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    public enum DMStainDrawMode
    {
        Quad,
        Decal
    }

    /// <summary>Shared rules for a cleaning round.</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Cleaning/Cleaning Settings (청소 설정)", fileName = "DMCleaningSettings_New")]
    public class DMCleaningSettings : ScriptableObject
    {
        [Tooltip("그리기 방식")]
        public DMStainDrawMode drawMode = DMStainDrawMode.Quad;
        [Tooltip("판 얼룩 재질")]
        public Material quadMaterial;
        [Tooltip("데칼 얼룩 재질")]
        public Material decalMaterial;
        [Tooltip("얼룩 종류 목록")]
        public List<DMStainType> stainTypes = new List<DMStainType>();
        [Tooltip("기본 얼룩 양"), Min(0.01f)]
        public float stainAmount = 100f;
        [Tooltip("대걸레 머리 반경 (m)"), Min(0f)]
        public float mopRadius = 0.3f;
        [Tooltip("문지르기 최소 속도 (m/s)"), Min(0f)]
        public float minimumScrubSpeed = 0.2f;
        [Tooltip("초당 청소량"), Min(0f)]
        public float scrubPerSecond = 25f;
        [Tooltip("거의 다 지운 얼룩이 보이는 정도. 이보다 흐려지지는 않다가 마지막에 사라진다. 그래야 덜 지운 얼룩을 놓치지 않는다."), Range(0f, 1f)]
        public float faintest = 0.3f;
        [Tooltip("대걸레 더러워짐 사용")]
        public bool dirtEnabled = true;
        [Tooltip("대걸레 더러움 용량"), Min(0.01f)]
        public float dirtCapacity = 100f;
        [Tooltip("자국 생성 간격 (초)"), Min(0.01f)]
        public float smearInterval = 1f;
        [Tooltip("자국 지름 (m)"), Min(0.01f)]
        public float smearDiameter = 0.25f;
        [Tooltip("자국 양"), Min(0.01f)]
        public float smearAmount = 20f;
        [Tooltip("헹굼 시간 (초)"), Min(0f)]
        public float rinseSeconds = 2f;
        [Tooltip("소음 사용")]
        public bool noiseEnabled = true;
        [Tooltip("소음 반경 (m)"), Min(0f)]
        public float noiseRadius = 4f;
        [Tooltip("소음 간격 (초)"), Min(0.01f)]
        public float noiseInterval = 1f;
        [Tooltip("발자국 번짐 사용")]
        public bool footprintsEnabled = true;
        [Tooltip("남기는 발자국 개수"), Min(0)]
        public int footprintCount = 4;
        [Tooltip("발자국 사이 거리 (m)"), Min(0.01f)]
        public float footprintSpacing = 0.5f;
        [Tooltip("발자국 지름 (m)"), Min(0.01f)]
        public float footprintDiameter = 0.2f;
        [Tooltip("발자국 양"), Min(0.01f)]
        public float footprintAmount = 15f;
        [Tooltip("기본 얼룩 개수"), Min(0)]
        public int baseStainCount = 10;
        [Tooltip("인원 추가당 얼룩 개수"), Min(0)]
        public int stainsPerExtraPlayer = 2;
        [Tooltip("한 판의 최대 얼룩 개수"), Range(1, 65535)]
        public int maxStains = 256;
        [Tooltip("청소 임무 목표 비율"), Range(0f, 1f)]
        public float objectiveRatio = 0.8f;
    }
}
