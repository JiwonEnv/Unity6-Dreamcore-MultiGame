using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DreamMovers.Editor
{
    /// <summary>The render pipeline, and the scenes the game goes through.</summary>
    static class SetupCheck
    {
        public static void Run(ProjectCheckReport report)
        {
            if (GraphicsSettings.defaultRenderPipeline is not UniversalRenderPipelineAsset)
            {
                report.Fail("기본 렌더 파이프라인이 URP가 아니에요");
            }
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                RenderPipelineAsset pipeline = QualitySettings.GetRenderPipelineAssetAt(i);
                if (pipeline != null && pipeline is not UniversalRenderPipelineAsset)
                {
                    report.Fail($"품질 단계 {QualitySettings.names[i]}가 URP를 쓰지 않아요");
                }
            }

            Qualities(report);

            List<string> scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToList();
            foreach (string path in scenes.Where(path => AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null))
            {
                report.Fail($"빌드 설정에 있는 씬 파일이 없어요: {path}");
            }
            foreach (string path in SceneCheck.GameScenes.Where(path => !scenes.Contains(path)))
            {
                report.Fail($"게임에 필요한 씬이 빌드 설정에 없거나 꺼져 있어요: {path}");
            }
            if (scenes.Count > 0 && scenes[0] != MainMenuSceneBuilder.ScenePath)
            {
                report.Fail($"빌드 설정의 첫 씬은 메인 메뉴여야 해요 (지금: {scenes[0]})");
            }
        }

        /// <summary>Every level the player can pick is there, and draws with the same renderer: a feature added to it is in all of them.</summary>
        static void Qualities(ProjectCheckReport report)
        {
            var renderers = new HashSet<ScriptableRendererData>();
            foreach (string level in DMGraphicsQuality.Names)
            {
                int index = System.Array.IndexOf(QualitySettings.names, level);
                if (index < 0 || QualitySettings.GetRenderPipelineAssetAt(index) is not UniversalRenderPipelineAsset pipeline)
                {
                    report.Fail($"설정에서 고르는 품질 단계 {level}이(가) 프로젝트 설정(Quality)에 없거나 URP 에셋이 비었어요");
                    continue;
                }
                renderers.Add(pipeline.rendererDataList[0]);
            }
            if (renderers.Count > 1)
            {
                report.Fail("품질 단계마다 렌더러가 달라요. 한 단계에만 빠진 효과가 생기니 같은 것을 써 주세요");
            }
        }
    }
}
