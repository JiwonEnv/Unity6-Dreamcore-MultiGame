using System.Collections.Generic;
using System.Linq;
using UnityEditor;

namespace DreamMovers.Editor
{
    /// <summary>
    /// The scenes of the game. A new place for a dream needs nothing here: every <see cref="DMDreamMap"/> asset brings its scene
    /// into the build settings, the build, the project check and the text table.
    /// </summary>
    static class GameScenes
    {
        /// <summary>In the order they go into the build: the menu first (the game starts there), the dreams last.</summary>
        public static List<string> All
        {
            get
            {
                var scenes = new List<string> { MainMenuSceneBuilder.ScenePath, WaitingRoomSceneBuilder.ScenePath, WorkshopSceneBuilder.ScenePath };
                scenes.AddRange(Dreams);
                return scenes;
            }
        }

        /// <summary>The house from the generator, then the scenes of the dream maps.</summary>
        public static IEnumerable<string> Dreams => new[] { ProcGenSceneBuilder.ScenePath }
            .Concat(Maps.Select(PathOf).Where(path => path != null).OrderBy(path => path, System.StringComparer.Ordinal)).Distinct();

        public static IEnumerable<DMDreamMap> Maps => AssetDatabase.FindAssets($"t:{nameof(DMDreamMap)}", new[] { ProjectFolders.Root })
            .Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<DMDreamMap>);

        /// <summary>Null when there is no such scene.</summary>
        public static string PathOf(DMDreamMap map) => AssetDatabase.FindAssets("t:Scene", new[] { ProjectFolders.Root })
            .Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(path => System.IO.Path.GetFileNameWithoutExtension(path) == map.scene);
    }
}
