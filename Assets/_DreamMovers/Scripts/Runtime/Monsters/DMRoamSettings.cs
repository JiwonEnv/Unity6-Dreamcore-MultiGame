using UnityEngine;

namespace DreamMovers
{
    /// <summary>How a monster with no fixed round wanders through the whole house (<see cref="DMRoaming"/>). Shared by monsters that wander alike.</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Monsters/Roaming (돌아다니기)", fileName = "DMRoam_New")]
    public class DMRoamSettings : ScriptableObject
    {
        [Tooltip("돌아다니는 빠르기(m/s).")]
        [Min(0.1f)] public float speed = 1.6f;
        [Tooltip("들를 곳을 이만큼(m) 띄워서 집 전체에 잡는다. 작을수록 구석구석 다닌다.")]
        [Range(2f, 12f)] public float spacing = 4.5f;

        [Header("다음에 갈 곳")]
        [Tooltip("한 번 다녀간 곳은 이 시간(초)이 지나야 처음처럼 다시 가고 싶어진다. 길수록 안 가 본 곳을 찾아간다.")]
        [Min(1f)] public float forgetSeconds = 150f;
        [Tooltip("이만큼(m) 안으로 지나가면 다녀간 것으로 친다.")]
        [Min(0.5f)] public float passMetres = 3f;
        [Tooltip("작을수록 가까운 곳부터 간다. 크게 하면 먼 방도 자주 고른다(m).")]
        [Range(1f, 40f)] public float nearMetres = 8f;
        [Tooltip("뒤로 돌아가야 하는 곳은 이만큼(0~1)만 가고 싶어한다. 작을수록 왔던 길로 되돌아가지 않는다.")]
        [Range(0f, 1f)] public float behind = 0.35f;
        [Tooltip("가장 가고 싶은 이 몇 곳 가운데 하나를 뽑는다. 1이면 길이 뻔해진다.")]
        [Range(1, 8)] public int choices = 3;
        [Tooltip("가다가 이 시간(초)이 지나도 못 닿으면 다른 곳으로 간다.")]
        [Min(5f)] public float longestWalk = 45f;

        [Header("멈춰서 귀 기울이기")]
        [Tooltip("닿을 때마다 이만큼(0~1)의 확률로 멈춰 선다.")]
        [Range(0f, 1f)] public float stopChance = 0.45f;
        [Tooltip("멈춰 서 있는 시간(초). x와 y 사이에서 뽑는다.")]
        public Vector2 stopSeconds = new Vector2(1.5f, 4f);
        [Tooltip("켜면 고개만 돌리게 한 작은 소리도, 다 들은 뒤 천천히 걸어가 본다. 끄면 하던 대로 돌아다닌다.")]
        public bool checksFaintSounds = true;
    }
}
