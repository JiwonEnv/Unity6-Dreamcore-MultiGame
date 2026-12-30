using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// A quest on the workshop's board: how its dream differs from the scene's own numbers, what it pays, what it asks for.
    /// The asset's name is its key in the save file.
    /// </summary>
    [CreateAssetMenu(menuName = "Dream Movers/Workshop/Quest (의뢰)", fileName = "DMQuest_New")]
    public class DMQuestData : ScriptableObject
    {
        [Header("게시판에 보이는 것")]
        public string displayName = "의뢰";
        [TextArea] public string description = "";
        [Tooltip("별 개수로 보이는 어려움.")]
        [Range(1, 5)] public int difficulty = 1;

        [Tooltip("성공하면 공방 벽에 붙는 자수 조각. 비우면 자수 벽 설정의 기본 조각을 쓴다.")]
        public DMPatchMotif patch;

        [Header("꿈")]
        [Tooltip("이 의뢰가 데려가는 곳. 비우면 맵 생성기로 만드는 저택.")]
        public DMDreamMap map;
        [Tooltip("나올 수 있는 할 일과 비중. 게시판에 걸릴 때 뽑힌다.")]
        public DMObjectiveSet objectives = new DMObjectiveSet();
        [Tooltip("이 의뢰에서 나오는 골동품. 할 일의 물건도 여기서 뽑으니 비우지 않는다.")]
        public DMValuableSet valuables;
        [Tooltip("이 꿈에서 쓸 수 있는 새총 단추의 개수. 0이면 한 판 설정(DMRoundSettings)의 것을 쓴다.")]
        [Range(0, 200)] public int shots;
        public bool butler = true;
        public bool bellHorse = true;
        [Tooltip("안개나 밤 같은 꿈의 날씨가 나올 수 있다. 처음 하는 의뢰는 끈다.")]
        public bool weather = true;
        [Tooltip("골동품에 버릇(우는, 고집 센, 빛나는)이 있을 수 있다. 처음 하는 의뢰는 끈다.")]
        public bool quirks = true;
        [Tooltip("지키면 보수를 더 받는 특별 부탁이 붙을 수 있다. 처음 하는 의뢰는 끈다.")]
        public bool favors = true;

        [Header("보수")]
        [Tooltip("성공하면 회수품과 별도로 바로 받는 재화.")]
        [Min(0)] public int reward = 500;
        [Min(0)] public int reputationOnSuccess = 10;
        [Min(0)] public int reputationLossOnFailure = 4;

        [Header("조건 (모두 채워야 출발)")]
        public List<DMQuestCondition> conditions = new List<DMQuestCondition>();

        /// <summary>The scene of its dream. Automatic play may ask for another one: -dmdream=SCENE.</summary>
        public string DreamScene => DMArgs.TryGet("dmdream=", out string asked) ? asked : map != null ? map.scene : DMRoomFlow.UsualDreamScene;

        /// <summary>Its name with a star for every step of difficulty.</summary>
        public string Headline => $"{DMText.Of(displayName)}  {new string('★', difficulty)}";

        /// <summary>This quest's task list for the map of that seed: the same on the board and in the dream.</summary>
        public List<DMDreamTask> DrawTasks(int seed) => objectives.Draw(seed, valuables);

        /// <summary>What success pays in a dream with this weather (null: none) and this strength (null: the usual).</summary>
        public int RewardIn(DMDreamWeather dreamWeather, DMDreamStrength strength = null)
        {
            int extra = (dreamWeather != null ? dreamWeather.extraReward : 0) + (strength != null ? strength.extraReward : 0);
            return extra == 0 ? reward : Mathf.RoundToInt(reward * Mathf.Max(0, 100 + extra) / 1000f) * 10;
        }

        public bool IsOpenTo(IDMQuestContext context) => DMQuestCondition.AllMet(conditions, context);
    }
}
