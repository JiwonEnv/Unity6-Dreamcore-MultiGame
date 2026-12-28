using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// The quilt on the workshop's wall: every dream that went well leaves a small embroidered patch on it. Linked in the workshop
    /// rules (<see cref="DMWorkshopRules.Quilt"/>).
    /// </summary>
    [CreateAssetMenu(menuName = "Dream Movers/Workshop/Patchwork (자수 벽)", fileName = "DMPatchwork_New")]
    public class DMPatchworkSettings : ScriptableObject
    {
        [Tooltip("끄면 새 조각이 붙지 않고 벽도 사라진다. 이미 붙은 조각은 저장에 남는다.")]
        public bool on = true;
        [Tooltip("한 줄에 놓이는 조각의 수.")]
        [Range(1, 30)] public int columns = 15;
        [Tooltip("몇 줄인지. 벽이 다 차면 가장 오래된 조각부터 빠진다.")]
        [Range(1, 8)] public int rows = 3;
        [Tooltip("의뢰에 자수 조각이 정해져 있지 않을 때 쓰는 것.")]
        public DMPatchMotif plain;

        [Header("아직 비어 있는 자리")]
        public Color emptyCloth = new Color(0.34f, 0.28f, 0.33f);
        public Color emptySeam = new Color(0.5f, 0.43f, 0.48f);

        [Header("새 조각 수놓기")]
        [Tooltip("꿈에서 돌아와 화면이 열린 뒤, 몇 초 있다가 수놓기 시작하는지.")]
        [Range(0f, 10f)] public float waitSeconds = 1.2f;
        [Tooltip("새 조각 하나를 다 수놓는 데 걸리는 시간(초). 0이면 이미 놓여 있다. 움직임 줄이기를 켠 사람에게는 늘 이미 놓여 있다.")]
        [Range(0f, 10f)] public float sewSeconds = 3f;
        [Tooltip("다 수놓았을 때 나는 소리.")]
        public DMSoundCue sewnSound = DMSoundCue.Purified;

        /// <summary>How many patches there is room for.</summary>
        public int Most => columns * rows;
    }
}
