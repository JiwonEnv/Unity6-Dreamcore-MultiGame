using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Something a monster wears once it knows a trick, so that it can be seen as well as read (as the soldiers of Metal Gear
    /// Solid V put on helmets). On any object with renderers, a real model's too. Only for the eye.
    /// Off for all of them: <see cref="DMLearningSettings.showsOnBody"/>.
    /// </summary>
    public class DMShowWhenLearned : MonoBehaviour
    {
        [SerializeField] DMTrick trick;
        [Tooltip("이 단계부터 보인다.")]
        [SerializeField, Min(1)] int from = 1;

        Renderer[] renderers;

        public DMTrick Trick => trick;
        public bool IsShown { get; private set; }

        /// <summary>For parts made in code.</summary>
        public static void On(GameObject part, DMTrick trick, int from = 1)
        {
            var show = part.AddComponent<DMShowWhenLearned>();
            show.trick = trick;
            show.from = from;
        }

        void Awake()
        {
            renderers = GetComponentsInChildren<Renderer>(true);
            Show(false);
        }

        void Update()
        {
            DMLearning learning = DMLearning.Instance;
            bool now = learning != null && learning.Settings.showsOnBody && DMLearning.Level(trick) >= from;
            if (now != IsShown)
            {
                Show(now);
            }
        }

        void Show(bool shown)
        {
            IsShown = shown;
            foreach (Renderer one in renderers)
            {
                one.enabled = shown;
            }
        }
    }
}
