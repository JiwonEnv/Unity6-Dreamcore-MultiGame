using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace DreamMovers.Editor
{
    /// <summary>
    /// The numbers in the data assets. First every number against its own [Min] and [Range] (a hand edit or a merge can get
    /// past the inspector), then what only makes sense together.
    /// </summary>
    static class DataCheck
    {
        /// <summary>The name goes over the network in a fixed size; see <see cref="DMValuableData.displayName"/>.</summary>
        const int LongestName = 20;

        public static void Run(ProjectCheckReport report)
        {
            foreach (ScriptableObject asset in All<ScriptableObject>())
            {
                if (asset.GetType().Namespace == nameof(DreamMovers))
                {
                    CheckLimits(report, asset, asset, "");
                }
            }
            Doll(report);
            Monsters(report);
            Antiques(report);
            Quests(report);
            Growth(report);
            Patches(report);
            Weathers(report);
            Favors(report);
            Strengths(report);
            HandTools(report);
            Weapons(report);
            Equipment(report);
            ToolPrefabs(report);
            Cosmetics(report);
            Titles(report);
            MonsterPages(report);
            Sounds(report);
        }

        static IEnumerable<T> All<T>() where T : ScriptableObject =>
            AssetDatabase.FindAssets($"t:{typeof(T).Name}", new[] { ProjectFolders.Root })
                .Select(AssetDatabase.GUIDToAssetPath).Distinct().Select(AssetDatabase.LoadAssetAtPath<T>).Where(asset => asset != null);

        // ---- Each number on its own ----

        static void CheckLimits(ProjectCheckReport report, Object asset, object owner, string path)
        {
            foreach (FieldInfo field in owner.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            {
                if (field.IsNotSerialized || (!field.IsPublic && field.GetCustomAttribute<SerializeField>() == null))
                {
                    continue;
                }
                object value = field.GetValue(owner);
                string name = path + field.Name;
                if (value is int || value is float)
                {
                    float number = System.Convert.ToSingle(value);
                    var min = field.GetCustomAttribute<MinAttribute>();
                    var range = field.GetCustomAttribute<RangeAttribute>();
                    if (!float.IsFinite(number) || (min != null && number < min.min) || (range != null && (number < range.min || number > range.max)))
                    {
                        string allowed = range != null ? $"{range.min} ~ {range.max}" : min != null ? $"{min.min} 이상" : "보통 숫자";
                        report.Fail($"{asset.name}: {name} = {number} (바른 값: {allowed})", asset);
                    }
                }
                else if (value is AnimationCurve curve)
                {
                    if (curve.length == 0)
                    {
                        report.Fail($"{asset.name}: {name} 그래프가 비어 있어요", asset);
                    }
                }
                else if (value is IList list)
                {
                    for (int i = 0; i < list.Count; i++)
                    {
                        if (IsOwnData(list[i]))
                        {
                            CheckLimits(report, asset, list[i], $"{name}[{i}].");
                        }
                    }
                }
                else if (IsOwnData(value))
                {
                    CheckLimits(report, asset, value, name + ".");
                }
            }
        }

        /// <summary>A small class or struct of ours saved inside the asset (another asset is checked by itself).</summary>
        static bool IsOwnData(object value) =>
            value != null && !(value is Object) && !value.GetType().IsEnum && value.GetType().Namespace == nameof(DreamMovers);

        // ---- Together ----

        static void Doll(ProjectCheckReport report)
        {
            foreach (DMDollSettings doll in All<DMDollSettings>())
            {
                if (doll.crouchSpeed >= doll.walkSpeed || doll.walkSpeed >= doll.sprintSpeed)
                {
                    report.Fail($"{doll.name}: 빠르기는 웅크리기 < 걷기 < 달리기여야 해요 ({doll.crouchSpeed}, {doll.walkSpeed}, {doll.sprintSpeed})", doll);
                }
            }
            foreach (DMGrabSettings grab in All<DMGrabSettings>())
            {
                if (grab.minHoldDistance > grab.maxHoldDistance)
                {
                    report.Fail($"{grab.name}: 가장 가까운 거리({grab.minHoldDistance})가 가장 먼 거리({grab.maxHoldDistance})보다 커요", grab);
                }
                if (grab.threadMaterial == null)
                {
                    report.Fail($"{grab.name}: 실 재질(threadMaterial)이 비어서 실이 안 보여요", grab);
                }
            }
        }

        static void Monsters(ProjectCheckReport report)
        {
            foreach (DMMonsterProfile monster in All<DMMonsterProfile>())
            {
                if (monster.sight == null && monster.hearing == null)
                {
                    report.Fail($"{monster.name}: 눈(sight)과 귀(hearing)가 모두 비어서 아무도 못 찾아요", monster);
                }
            }
            foreach (DMAwarenessSettings memory in All<DMAwarenessSettings>())
            {
                if (memory.suspiciousAt >= memory.alertAt)
                {
                    report.Fail($"{memory.name}: 의심(suspiciousAt {memory.suspiciousAt})이 경계(alertAt {memory.alertAt})보다 먼저 와야 해요", memory);
                }
            }
            foreach (DMSightSettings sight in All<DMSightSettings>())
            {
                if (sight.closeRange > sight.range)
                {
                    report.Fail($"{sight.name}: 가까운 거리(closeRange {sight.closeRange})가 시야 거리(range {sight.range})보다 커요", sight);
                }
            }
        }

        static void Antiques(ProjectCheckReport report)
        {
            foreach (DMValuableData antique in All<DMValuableData>())
            {
                Named(report, antique, antique.displayName);
                if (antique.displayName != null && antique.displayName.Length > LongestName)
                {
                    report.Fail($"{antique.name}: 이름이 {LongestName}자를 넘어요 ({antique.displayName})", antique);
                }
                if (Mathf.Min(antique.size.x, antique.size.y, antique.size.z) <= 0f)
                {
                    report.Fail($"{antique.name}: 크기에 0이나 음수가 있어요 ({antique.size})", antique);
                }
            }
            foreach (DMValuableSet set in All<DMValuableSet>())
            {
                NoGaps(report, set, "골동품 목록", set.Items);
                if (set.Items.Count == 0)
                {
                    report.Fail($"{set.name}: 골동품이 하나도 없어요", set);
                }
            }
        }

        static void Patches(ProjectCheckReport report)
        {
            foreach (DMPatchMotif motif in All<DMPatchMotif>().Where(m => !m.IsWellDrawn))
            {
                report.Fail($"{motif.name}: 자수 그림은 . # o 로 {DMPatchMotif.Size}글자씩 {DMPatchMotif.Size}줄이어야 해요", motif);
            }
            foreach (DMPatchworkSettings settings in All<DMPatchworkSettings>().Where(s => s.plain == null))
            {
                report.Fail($"{settings.name}: 의뢰에 자수 조각이 없을 때 쓸 기본 조각(plain)이 비어 있어요", settings);
            }
        }

        static void Weathers(ProjectCheckReport report)
        {
            foreach (DMDreamWeatherSet set in All<DMDreamWeatherSet>())
            {
                NoGaps(report, set, "날씨", set.weathers);
            }
            foreach (DMDreamWeather weather in All<DMDreamWeather>())
            {
                Named(report, weather, weather.displayName);
                Named(report, weather, weather.effect);
                if (weather.fog && weather.fogMeters.x >= weather.fogMeters.y)
                {
                    report.Fail($"{weather.name}: 안개가 시작되는 거리({weather.fogMeters.x})는 다 가려지는 거리({weather.fogMeters.y})보다 가까워야 해요", weather);
                }
            }
        }

        static void Strengths(ProjectCheckReport report)
        {
            foreach (DMDreamStrengthSet set in All<DMDreamStrengthSet>())
            {
                NoGaps(report, set, "꿈의 세기", set.strengths);
                if (!set.strengths.Contains(set.usual))
                {
                    report.Fail($"{set.name}: 고르지 않았을 때의 세기(usual)가 목록에 없어요", set);
                }
            }
            foreach (DMDreamStrength strength in All<DMDreamStrength>())
            {
                Named(report, strength, strength.displayName);
                Named(report, strength, strength.effect);
            }
        }

        static void Favors(ProjectCheckReport report)
        {
            foreach (DMFavorSet set in All<DMFavorSet>())
            {
                NoGaps(report, set, "특별 부탁", set.favors);
            }
            foreach (DMFavor favor in All<DMFavor>())
            {
                Named(report, favor, favor.displayName);
                if (favor.IsGoal != favor.displayName.Contains("{0}"))
                {
                    report.Fail($"{favor.name}: 개수({{0}})는 개수를 세는 부탁에만, 그리고 꼭 적어야 해요", favor);
                }
            }
        }

        /// <summary>The workshop is built up neither in an evening nor never (<see cref="GrowthPace"/>).</summary>
        static void Growth(ProjectCheckReport report)
        {
            foreach (GrowthPace pace in GrowthPace.All())
            {
                if (pace.TooFast || pace.TooSlow)
                {
                    report.Fail($"공방이 너무 {(pace.TooFast ? "빨리" : "늦게")} 자라요. 시설(DMFacility)의 값을 {(pace.TooFast ? "올리거나" : "내리거나")} 의뢰의 보수와 골동품 값을 보세요. {pace.Describe()}");
                }
            }
        }

        static void Quests(ProjectCheckReport report)
        {
            foreach (DMQuestData quest in All<DMQuestData>())
            {
                Named(report, quest, quest.displayName);
                NoGaps(report, quest, "조건", quest.conditions);
                if (quest.valuables == null)
                {
                    report.Fail($"{quest.name}: 골동품 목록(valuables)이 비어 있어서 나를 물건을 뽑을 수 없어요", quest);
                }
                int kinds = quest.objectives.Choices(quest.valuables).Count;
                if (kinds < quest.objectives.FewestKinds)
                {
                    report.Fail($"{quest.name}: 뽑을 수 있는 할 일이 {kinds}가지뿐이에요 (적어도 {quest.objectives.FewestKinds}가지)", quest);
                }
                int monsters = (quest.butler ? 1 : 0) + (quest.bellHorse ? 1 : 0);
                if (quest.objectives.Defeat.CanBeDrawn(quest.valuables) && quest.objectives.Defeat.Most > monsters)
                {
                    report.Fail($"{quest.name}: 퇴치할 몬스터(최대 {quest.objectives.Defeat.Most})가 나오는 몬스터({monsters})보다 많아요", quest);
                }
            }
            foreach (DMQuestBoardSettings board in All<DMQuestBoardSettings>())
            {
                NoGaps(report, board, "의뢰", board.Quests);
                if (!board.Quests.Any(quest => quest != null && quest.conditions.Count == 0))
                {
                    report.Fail($"{board.name}: 조건 없는 의뢰가 하나는 있어야 막히지 않아요", board);
                }
            }
        }

        static void HandTools(ProjectCheckReport report)
        {
            foreach (DMHandToolData tool in All<DMHandToolData>())
            {
                Named(report, tool, tool.displayName);
                if (string.IsNullOrWhiteSpace(tool.useLabel))
                {
                    report.Fail($"{tool.name}: 쓰는 단추 옆에 나올 말(useLabel)이 비어 있어요", tool);
                }
                if (tool.hud == null)
                {
                    report.Fail($"{tool.name}: 들고 있을 때 화면에 보일 것(hud)이 비어 있어요", tool);
                }
            }
            foreach (DMFearSettings fear in All<DMFearSettings>())
            {
                if (fear.stains.x > fear.stains.y)
                {
                    report.Fail($"{fear.name}: 번지는 얼룩의 최소({fear.stains.x})가 최대({fear.stains.y})보다 많아요", fear);
                }
            }
        }

        static void Weapons(ProjectCheckReport report)
        {
            foreach (DMWeaponData weapon in All<DMWeaponData>())
            {
                if (weapon is DMRangedWeaponData ranged && ranged.showPath && ranged.pathMaterial == null)
                {
                    report.Fail($"{weapon.name}: 날아갈 길을 보이는데 점선의 재질(pathMaterial)이 비어 있어요", weapon);
                }
                if (weapon is DMMeleeWeaponData melee && melee.TotalSeconds > melee.cooldown)
                {
                    report.Fail($"{weapon.name}: 휘두르는 시간({melee.TotalSeconds:0.##}초)이 다시 쓰기까지의 시간({melee.cooldown:0.##}초)보다 길어요", weapon);
                }
            }
            foreach (DMThrowSettings way in All<DMThrowSettings>())
            {
                if (way.hud == null || (way.showPath && way.pathMaterial == null))
                {
                    report.Fail($"{way.name}: 조준점 고리(hud)나 점선의 재질(pathMaterial)이 비어 있어요", way);
                }
            }
            foreach (DMToolHudData hud in All<DMToolHudData>())
            {
                if (hud.showCount && (string.IsNullOrWhiteSpace(hud.countName) || string.IsNullOrWhiteSpace(hud.emptyText)))
                {
                    report.Fail($"{hud.name}: 개수를 보이는데 세는 말(countName)이나 다 썼을 때의 말(emptyText)이 비어 있어요", hud);
                }
            }
        }

        /// <summary>One bit for each in what the result screen gets (<see cref="DMRoundSettlement.ToolsHome"/>).</summary>
        const int MostEquipment = 32;

        /// <summary>What can be taken home is something at home, and what gets dirty can get clean somewhere.</summary>
        static void ToolPrefabs(ProjectCheckReport report)
        {
            List<GameObject> prefabs = AssetDatabase.FindAssets("t:Prefab", new[] { ProjectFolders.Root + "/Gameplay" })
                .Select(guid => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid))).ToList();
            List<DMCleanMethod> given = prefabs.Select(p => p.GetComponent<DMCleanStation>()).Where(place => place != null).Select(place => place.Gives).ToList();
            List<DMEquipmentData> known = All<DMEquipmentCatalog>().SelectMany(catalog => catalog.items).ToList();
            foreach (GameObject prefab in prefabs)
            {
                if (prefab.TryGetComponent(out DMTakeHome home) && (home.Item == null || !known.Contains(home.Item) || home.Item.afterUse != DMEquipmentUse.TakenHome))
                {
                    report.Fail($"{prefab.name}: 공방에 가져오면 무엇이 되는지(item)가 비어 있거나, 장비 목록에 없거나, 그 장비의 '쓴 뒤에'가 TakenHome이 아니에요", prefab);
                }
                if (prefab.TryGetComponent(out DMSoils soils) && soils.Settings != null && soils.Settings.stainsPerRinse > 0 && !soils.Settings.cleanedBy.Exists(given.Contains))
                {
                    report.Fail($"{prefab.name}: 더러워지는데 깨끗하게 해 주는 곳(DMCleanStation)이 하나도 없어요", prefab);
                }
            }
        }

        static void Equipment(ProjectCheckReport report)
        {
            foreach (DMEquipmentData item in All<DMEquipmentData>())
            {
                Named(report, item, item.displayName);
                NoGaps(report, item, "조건", item.conditions);
                if (item.forSale && item.effect == null)
                {
                    report.Fail($"{item.name}: 파는 장비인데 효과(effect)가 비어 있어요", item);
                }
            }
            foreach (DMWorkshopRules rules in All<DMWorkshopRules>())
            {
                foreach (DMStartEquipment start in rules.startEquipment)
                {
                    if (start.item == null || rules.equipment == null || !rules.equipment.items.Contains(start.item))
                    {
                        report.Fail($"{rules.name}: 시작 장비에 빈 칸이 있거나, 장비 목록에 없는 것이 있어요", rules);
                    }
                }
            }
            foreach (DMRoundSettings round in All<DMRoundSettings>())
            {
                // None at all: for a scene built by hand, with its tools in it.
                DMObjectiveKind[] kinds = round.taskTools.Count > 0 ? new[] { DMObjectiveKind.Clean, DMObjectiveKind.Purify, DMObjectiveKind.Defeat } : new DMObjectiveKind[0];
                foreach (DMObjectiveKind kind in kinds)
                {
                    DMTaskTools needed = round.taskTools.Find(entry => entry.kind == kind);
                    if (needed == null || needed.tools.Length == 0 || System.Array.Exists(needed.tools, tool => tool == null))
                    {
                        report.Fail($"{round.name}: 할 일 {kind}에 필요한 도구(taskTools)가 비어 있어요", round);
                    }
                }
                if (round.foundTools.Exists(tool => tool.prefab == null || !tool.prefab.TryGetComponent(out DMValuable _)))
                {
                    report.Fail($"{round.name}: 꿈마다 놓이는 도구에 빈 칸이 있거나, 잡을 수 없는 것이 있어요", round);
                }
            }
            foreach (DMEquipmentCatalog catalog in All<DMEquipmentCatalog>())
            {
                if (catalog.items.Count > MostEquipment)
                {
                    report.Fail($"{catalog.name}: 장비는 {MostEquipment}가지까지예요", catalog);
                }
                NoGaps(report, catalog, "장비", catalog.items);
            }
        }

        static void Cosmetics(ProjectCheckReport report)
        {
            DMCosmeticDatabase database = DMCosmeticDatabase.Current;
            NoGaps(report, database, "장식품 자리", database.slots);
            NoGaps(report, database, "장식품", database.cosmetics);
            if (database.slots.Count > DMWornCosmetics.MostSlots)
            {
                report.Fail($"{database.name}: 자리는 {DMWornCosmetics.MostSlots}개까지예요 (지금 {database.slots.Count}개)", database);
            }
            if (database.cosmetics.Count > DMCosmeticDatabase.Most || database.cosmetics.Distinct().Count() < database.cosmetics.Count)
            {
                report.Fail($"{database.name}: 장식품이 {DMCosmeticDatabase.Most}개를 넘거나 같은 것이 두 번 있어요", database);
            }
            foreach (DMCosmetic cosmetic in All<DMCosmetic>())
            {
                Named(report, cosmetic, cosmetic.displayName);
                NoGaps(report, cosmetic, "나오는 의뢰", cosmetic.dream.quests);
                if (!database.cosmetics.Contains(cosmetic))
                {
                    report.Fail($"{cosmetic.name}: 장식품 목록(Resources/{DMCosmeticDatabase.ResourceName})에 없어서 게임에 나오지 않아요", cosmetic);
                }
                if (cosmetic.slot == null || !database.slots.Contains(cosmetic.slot))
                {
                    report.Fail($"{cosmetic.name}: 붙는 자리(slot)가 비었거나 목록에 없어요", cosmetic);
                }
                if (cosmetic.shapes.Count == 0)
                {
                    report.Fail($"{cosmetic.name}: 모양(shapes)이 비어 있어요", cosmetic);
                }
                if (!cosmetic.CanBeHad)
                {
                    report.Fail($"{cosmetic.name}: 얻는 방법이 하나도 없어요 (꿈, 골동품상, 도전 가운데 하나는 켜 주세요)", cosmetic);
                }
            }
        }

        static void Titles(ProjectCheckReport report)
        {
            foreach (DMTitleSet set in All<DMTitleSet>())
            {
                NoGaps(report, set, "이름", set.titles);
                if (!set.titles.Any(title => title != null && title.deed == DMDeed.None))
                {
                    report.Fail($"{set.name}: '없음' 이름이 하나도 없어서 아무 이름도 못 받는 사람이 생겨요", set);
                }
            }
            foreach (DMTitle title in All<DMTitle>())
            {
                Named(report, title, title.displayName);
                if (title.deed == DMDeed.None && title.note.Contains("{0}"))
                {
                    report.Fail($"{title.name}: '없음' 이름에는 숫자가 없어서 {{0}}이 0으로 나와요", title);
                }
            }
        }

        /// <summary>Every monster that can be met has a page, and nothing on it is left out.</summary>
        static void MonsterPages(ProjectCheckReport report)
        {
            DMMonsterPages book = DMMonsterPages.Current;
            NoGaps(report, book, "쪽", book.pages);
            foreach (DMMonsterPage page in All<DMMonsterPage>())
            {
                if (page.monster == null || string.IsNullOrWhiteSpace(page.kind) || new[] { page.notices, page.abilities, page.answers }.Any(lines => lines.Count == 0 || lines.Any(string.IsNullOrWhiteSpace)))
                {
                    report.Fail($"{page.name}: 몬스터 프리팹이나 글이 비어 있어요", page);
                }
                if (!book.pages.Contains(page))
                {
                    report.Fail($"{page.name}: 수첩 목록(Resources/{DMMonsterPages.ResourceName})에 없어서 수첩에 나오지 않아요", page);
                }
            }
            foreach (GameObject prefab in AssetDatabase.FindAssets("t:Prefab", new[] { ProjectFolders.Root }).Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<GameObject>))
            {
                if (prefab.TryGetComponent(out DMMonster monster) && book.Of(monster) == null)
                {
                    report.Fail($"{prefab.name}: 몬스터 수첩에 이 몬스터의 쪽이 없어요", prefab);
                }
            }
        }

        static void Sounds(ProjectCheckReport report)
        {
            foreach (DMSound sound in All<DMSound>())
            {
                if (sound.clips.Count == 0 || sound.clips.Any(clip => clip == null))
                {
                    report.Fail($"{sound.name}: 소리 파일(clips)이 비어 있어요", sound);
                }
                if (sound.pitch.x > sound.pitch.y)
                {
                    report.Fail($"{sound.name}: 높낮이의 최소({sound.pitch.x})가 최대({sound.pitch.y})보다 커요", sound);
                }
                if (!sound.flat && sound.fullUntil >= sound.silentFrom)
                {
                    report.Fail($"{sound.name}: 소리가 줄기 시작하는 거리({sound.fullUntil})가 안 들리는 거리({sound.silentFrom})보다 짧아야 해요", sound);
                }
            }
            foreach (DMSoundList list in All<DMSoundList>())
            {
                foreach (IGrouping<DMSoundCue, DMSoundList.Entry> cue in list.Entries.GroupBy(entry => entry.cue).Where(cue => cue.Count() > 1))
                {
                    report.Fail($"{list.name}: {cue.Key}가 {cue.Count()}번 있어요. 마지막 것만 쓰여요", list);
                }
            }
        }

        static void Named(ProjectCheckReport report, Object asset, string displayName)
        {
            if (string.IsNullOrWhiteSpace(displayName))
            {
                report.Fail($"{asset.name}: 화면에 나오는 이름(displayName)이 비어 있어요", asset);
            }
        }

        static void NoGaps(ProjectCheckReport report, Object asset, string list, IEnumerable<Object> items)
        {
            int gaps = items.Count(item => item == null);
            if (gaps > 0)
            {
                report.Fail($"{asset.name}: {list}에 빈 칸이 {gaps}개 있어요", asset);
            }
        }
    }
}
