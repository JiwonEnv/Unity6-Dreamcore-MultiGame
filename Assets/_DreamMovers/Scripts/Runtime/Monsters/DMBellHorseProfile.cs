using UnityEngine;

namespace DreamMovers
{
    /// <summary>What only the bell horse does (<see cref="DMBellHorse"/>).</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Monsters/Bell Horse Profile (종 달린 말)", fileName = "DMMonster_NewBellHorse")]
    public class DMBellHorseProfile : DMMonsterProfile
    {
        [Header("움직이기")]
        [Tooltip("집을 돌아다니는 방법. 비우면 태어난 자리에 서 있다가, 소리를 쫓아간 뒤 그리로 돌아온다.")]
        public DMRoamSettings roam;
        [Tooltip("돌아다니다 이만큼(m, 몸 가운데에서) 안으로 인형에 부딪히면 놀라서 앞발을 든다. 소리를 안 내도 길을 막고 서 있으면 들킨다.")]
        [Min(0f)] public float bumpMetres = 0.7f;
        [Tooltip("roam이 없을 때 제자리로 돌아가는 속도(m/s).")]
        [Min(0f)] public float returnSpeed = 1.7f;
        [Tooltip("작은 소리 쪽으로 고개를 돌리는 속도(도/초).")]
        [Min(0f)] public float turnSpeed = 240f;
        [Tooltip("소리 난 곳 둘레를 찾아다니는 속도(m/s). 어디를 얼마나 찾는지는 위의 search 에셋. 비워 두면 그 자리에서만 둘러본다.")]
        [Min(0f)] public float searchSpeed = 1.4f;
        [Tooltip("소리 난 곳에서 둘러보는 시간(초). search 에셋이 있으면 그 안의 시간을 쓴다.")]
        [Min(0f)] public float searchSeconds = 3f;
        [Tooltip("작은 소리 쪽으로 고개를 돌리고 서 있는 시간(초).")]
        [Min(0f)] public float alertSeconds = 2.5f;

        [Header("목 (모습만)")]
        [Tooltip("목이 몸보다 더 돌아가는 가장 큰 각도.")]
        [Range(0f, 90f)] public float neckLimit = 65f;
        [Tooltip("목이 따라오는 데 걸리는 시간(초). 작을수록 휙 돈다.")]
        [Min(0.01f)] public float neckSmooth = 0.12f;
        [Tooltip("소리 난 곳에서 좌우로 살피는 각도.")]
        [Range(0f, 90f)] public float neckSweep = 50f;
        [Tooltip("좌우로 한 번 살피는 데 걸리는 시간(초).")]
        [Min(0.2f)] public float neckSweepSeconds = 2.2f;
        [Tooltip("지쳤을 때 고개를 떨구는 각도.")]
        [Range(0f, 60f)] public float windedDroop = 22f;
    }
}
