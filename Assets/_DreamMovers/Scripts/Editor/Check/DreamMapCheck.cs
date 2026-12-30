using System.Linq;
using Unity.AI.Navigation;

namespace DreamMovers.Editor
{
    /// <summary>The places quests lead to: is the scene there, and does a place built by hand have every kind of spot a dream needs.</summary>
    static class DreamMapCheck
    {
        /// <summary>Fewer places for things than this and a big task list finds no room.</summary>
        const int FewestItemSpots = 20;

        public static void Run(ProjectCheckReport report)
        {
            foreach (DMDreamMap map in GameScenes.Maps.Where(map => GameScenes.PathOf(map) == null))
            {
                report.Fail($"{map.name}: '{map.scene}' 씬을 찾을 수 없어요", map);
            }
        }

        /// <summary>One in an open scene.</summary>
        public static void CheckGround(ProjectCheckReport report, DMGroundByHand ground, string scene)
        {
            int items = ground.SpotsFor(DMSpotKind.Item).Count;
            if (items < FewestItemSpots)
            {
                report.Fail($"{scene}: 물건 자리(Item)가 {items}개뿐이에요 (적어도 {FewestItemSpots}개)", ground);
            }
            foreach ((DMSpotKind kind, string what) in new[] { (DMSpotKind.Guard, "말이 시작하는 자리"), (DMSpotKind.Patrol, "집사가 도는 자리") })
            {
                if (ground.SpotsFor(kind).Count == 0)
                {
                    report.Fail($"{scene}: {what}({kind})가 없어서 이 몬스터가 나오지 않아요", ground);
                }
            }
            if (ground.GetComponent<NavMeshSurface>().navMeshData == null)
            {
                report.Fail($"{scene}: 걸을 수 있는 곳(NavMesh)을 굽지 않았어요. {ground.name}의 NavMeshSurface에서 Bake를 눌러 주세요", ground);
            }
            else if (!ground.IsNavigationReady(out string why))
            {
                report.Fail($"{scene}: 몬스터 자리에 걸을 수 있는 바닥이 없어요. 자리를 옮기거나 다시 구워 주세요 ({why})", ground);
            }
        }
    }
}
