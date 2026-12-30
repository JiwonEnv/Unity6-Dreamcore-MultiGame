using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DreamMovers.Editor
{
    /// <summary>
    /// Looks through the project for what breaks quietly: lost references, numbers that make no sense, scenes and prefabs
    /// that are not set up. Changes nothing. Menu: Dream Movers/프로젝트 점검; each line in the Console leads to its asset.
    /// Batch: Unity.exe -batchmode -projectPath . -executeMethod DreamMovers.Editor.ProjectCheck.Run -quit
    /// (exits with code 1 and prints [ProjectCheck] FAIL lines when something is off). A new check is one more line in
    /// <see cref="Checks"/>.
    /// </summary>
    public static class ProjectCheck
    {
        static readonly (string Name, Action<ProjectCheckReport> Check)[] Checks =
        {
            ("프로젝트 설정", SetupCheck.Run),
            ("끊어진 연결", ReferenceCheck.Run),
            ("데이터 숫자", DataCheck.Run),
            ("꿈의 맵", DreamMapCheck.Run),
            ("프리팹과 씬", SceneCheck.Run),
            ("화면 글자 크기", StyleCheck.Run),
            ("글과 언어", TextCheck.Run),
            ("아틀라스 묶음", AtlasCheck.Run),
        };

        [MenuItem("Dream Movers/프로젝트 점검", priority = 0)]
        public static void RunFromMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("프로젝트 점검", "플레이를 멈춘 뒤에 점검해 주세요.", "확인");
                return;
            }
            // The check opens the game's scenes beside the open one, so unsaved work is settled first.
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }
            ProjectCheckReport report = CheckAll();
            EditorUtility.DisplayDialog("프로젝트 점검", report.Summary, "확인");
        }

        public static void Run() => EditorApplication.Exit(CheckAll().Problems == 0 ? 0 : 1);

        static ProjectCheckReport CheckAll()
        {
            var report = new ProjectCheckReport();
            try
            {
                for (int i = 0; i < Checks.Length; i++)
                {
                    EditorUtility.DisplayProgressBar("프로젝트 점검", Checks[i].Name, (float)i / Checks.Length);
                    report.Begin(Checks[i].Name);
                    Checks[i].Check(report);
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
            report.Finish();
            return report;
        }
    }
}
