using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// One way to get a dirty tool clean (water). A place gives one (<see cref="DMCleanStation"/>), a tool names those that work
    /// on it (<see cref="DMSoilSettings"/>): the same asset on both sides makes them fit.
    /// </summary>
    [CreateAssetMenu(menuName = "Dream Movers/Cleaning/Clean Method (씻는 방법)", fileName = "DMCleanMethod_New")]
    public class DMCleanMethod : ScriptableObject
    {
        [Tooltip("이름. 맞지 않는 곳에 담갔을 때 '필요한 것' 뒤에 나온다.")]
        public string displayName = "물";
        [Tooltip("도구가 더러워졌을 때 나오는 할 일.")]
        public string howTo = "양동이에 담가 헹구기";
        [Tooltip("깨끗해질 때까지 걸리는 시간(초)."), Min(0f)]
        public float seconds = 2f;
        [Tooltip("깨끗해졌을 때 나는 소리.")]
        public DMSoundCue sound = DMSoundCue.Rinsed;
    }
}
