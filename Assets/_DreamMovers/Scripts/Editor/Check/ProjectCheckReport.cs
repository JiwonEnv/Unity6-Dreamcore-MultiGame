using System.Text;
using UnityEngine;

namespace DreamMovers.Editor
{
    /// <summary>What the project check found, written to the Console as it goes.</summary>
    public class ProjectCheckReport
    {
        readonly StringBuilder parts = new StringBuilder();
        string part;
        int partProblems;

        public int Problems { get; private set; }

        /// <summary>One line for each part and the total, for the dialog.</summary>
        public string Summary { get; private set; }

        public void Begin(string name)
        {
            EndPart();
            part = name;
            partProblems = 0;
        }

        /// <summary>asset: what a click on the line in the Console selects.</summary>
        public void Fail(string problem, Object asset = null)
        {
            ++Problems;
            ++partProblems;
            Debug.LogError($"[ProjectCheck] FAIL {part}: {problem}", asset);
        }

        public void Finish()
        {
            EndPart();
            part = null;
            string total = Problems == 0 ? "문제를 찾지 못했어요." : $"문제 {Problems}개를 찾았어요. Console 창에서 한 줄씩 누르면 그 에셋으로 가요.";
            Summary = $"{parts}\n{total}";
            Debug.Log(Problems == 0 ? "[ProjectCheck] PASS" : $"[ProjectCheck] {Problems} problem(s)");
        }

        void EndPart()
        {
            if (part != null)
            {
                parts.AppendLine($"{part}: {(partProblems == 0 ? "이상 없음" : $"{partProblems}개")}");
            }
        }
    }
}
