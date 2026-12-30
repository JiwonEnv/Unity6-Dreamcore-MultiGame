using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Who gets to see what an antique is worth. The value itself is always counted the same; this is only about showing it.
    /// Its place is in the workshop's rules (<see cref="DMWorkshopRules"/>); the screens ask <see cref="DMWorth"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "Dream Movers/Workshop/Worth (값 보이기와 등급)", fileName = "DMWorth_New")]
    public class DMWorthSettings : ScriptableObject
    {
        [Tooltip("꿈과 결과 화면에서 골동품의 값을 어떻게 보이는지. 예전처럼 되돌리려면 '숫자 그대로'.")]
        public DMWorthShown inDream = DMWorthShown.Hidden;
        [Tooltip("낮은 등급부터.")]
        public List<DMWorthGrade> grades = new List<DMWorthGrade>();

        /// <summary>By what it is worth whole: a crack does not make it a commoner thing. Null without grades.</summary>
        public DMWorthGrade GradeOf(int fullValue)
        {
            DMWorthGrade best = null;
            foreach (DMWorthGrade grade in grades)
            {
                if (fullValue >= grade.from && (best == null || grade.from >= best.from))
                {
                    best = grade;
                }
            }
            return best;
        }
    }
}
