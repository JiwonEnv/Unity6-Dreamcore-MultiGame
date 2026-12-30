using System.Collections.Generic;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;

namespace DreamMovers.Editor
{
    /// <summary>
    /// First versions of the numbers the game reads from assets (Data/...): chapter one's 15 antiques and their list, the
    /// part presets, dream stir, escape point and appraisal rule. An asset that already exists is never touched, so
    /// values changed in the inspector survive every rebuild; delete one to get its first version back.
    /// Menu: Dream Movers/Create Missing Game Data. Batch: -executeMethod DreamMovers.Editor.GameDataBuilder.Build
    /// </summary>
    public static class GameDataBuilder
    {
        public const string Folder = ProjectFolders.Root + "/Data";
        const string Presets = Folder + "/Parts";
        const string Valuables = Folder + "/Valuables";
        const string Rules = Folder + "/Rules";

        [MenuItem("Dream Movers/Create Missing Game Data")]
        public static void Build()
        {
            Break();
            Noise();
            Shards();
            Rotate();
            Round();
            Escape();
            Moments();
            Appraisal();
            Voice();
            VoiceMemory();
            Connection();
            ChapterOne();
            Workshop();
            Sounds();
            Wardrobe();
            Butler();
            BellHorse();
            ButlerHealth();
            BellHorseHealth();
            ButlerCatch();
            ButlerBell();
            BellHorseCatch();
            BellHorseCharge();
            ShotPathMaterial();
            KnittingNeedle();
            Exposure();
            Doll();
            Grab();
            Pocket();
            EmoteDataBuilder.Set();
            TalkDataBuilder.Set();
            Get<DMPhotoSettings>(ProjectFolders.Root + "/Resources/DMPhoto.asset", _ => { });
            Get<DMRoomFlowSettings>(ProjectFolders.Root + "/Resources/DMRoomFlow.asset", _ => { });
            Get<DMPadSettings>(ProjectFolders.Root + "/Resources/DMPad.asset", _ => { });
            Get<DMLanguages>(ProjectFolders.Root + "/Resources/DMLanguages.asset", _ => { });
            PadGlyphBuilder.EnsureExists();
            CosmeticDataBuilder.Database();
            AssetDatabase.SaveAssets();
        }

        public static DMBreakPreset Break() => Get<DMBreakPreset>(Presets + "/DMBreak_Antique.asset");
        public static DMNoisePreset Noise() => Get<DMNoisePreset>(Presets + "/DMNoise_Antique.asset");
        public static DMShardPreset Shards() => Get<DMShardPreset>(Presets + "/DMShard_Antique.asset");
        public static DMRotatePreset Rotate() => Get<DMRotatePreset>(Presets + "/DMRotate_Default.asset");
        public static DMRoundSettings Round()
        {
            DMRoundSettings round = Get<DMRoundSettings>(Rules + "/DMRoundSettings_Default.asset");
            if (AssetDatabase.LoadAssetAtPath<DMDreamWeatherSet>(WeatherSetPath) == null)
            {
                round.weathers = Weathers();
                EditorUtility.SetDirty(round);
            }
            if (AssetDatabase.LoadAssetAtPath<DMFavorSet>(FavorSetPath) == null)
            {
                round.favors = Favors();
                EditorUtility.SetDirty(round);
            }
            if (AssetDatabase.LoadAssetAtPath<DMRoomNames>(RoomNamesPath) == null)
            {
                round.roomNames = RoomNames();
                EditorUtility.SetDirty(round);
            }
            if (AssetDatabase.LoadAssetAtPath<DMCarouselSettings>(CarouselPath) == null)
            {
                round.carousel = Get<DMCarouselSettings>(CarouselPath);
                EditorUtility.SetDirty(round);
            }
            if (AssetDatabase.LoadAssetAtPath<DMDarkRoomSettings>(DarkRoomPath) == null)
            {
                round.darkRoom = Get<DMDarkRoomSettings>(DarkRoomPath);
                EditorUtility.SetDirty(round);
            }
            if (AssetDatabase.LoadAssetAtPath<DMClockRoomSettings>(ClockRoomPath) == null)
            {
                round.clockRoom = Get<DMClockRoomSettings>(ClockRoomPath);
                EditorUtility.SetDirty(round);
            }
            if (AssetDatabase.LoadAssetAtPath<DMWallWordsSettings>(WallWordsPath) == null)
            {
                round.wallWords = WallWords();
                EditorUtility.SetDirty(round);
            }
            if (AssetDatabase.LoadAssetAtPath<DMMapSettings>(MapPath) == null)
            {
                round.map = Map();
                EditorUtility.SetDirty(round);
            }
            if (AssetDatabase.LoadAssetAtPath<DMRescueSettings>(RescuePath) == null)
            {
                round.rescue = Get<DMRescueSettings>(RescuePath);
                EditorUtility.SetDirty(round);
            }
            return round;
        }

        /// <summary>The map every map machine shows.</summary>
        static DMMapSettings Map() => Get<DMMapSettings>(MapPath, map =>
        {
            map.font = DMFontSet.Current.title;
            map.material = new Material(Shader.Find("Sprites/Default"));
            AssetDatabase.CreateAsset(map.material, Folder + "/Map/M_Map.mat");
            map.nameMaterial = new Material(Shader.Find("DreamMovers/Wall Ink")) { mainTexture = map.font.material.mainTexture };
            AssetDatabase.CreateAsset(map.nameMaterial, Folder + "/Map/M_MapNames.mat");
        });

        public static DMMapDeviceData MapDevice() => Get<DMMapDeviceData>(Folder + "/Map/DMMapDevice_Default.asset", d =>
        {
            var wood = new Color(0.42f, 0.27f, 0.2f);
            var brass = new Color(0.86f, 0.68f, 0.32f);
            d.displayName = "지도 기계";
            d.useLabel = "누르고 있는 동안 지도 보기";
            d.hud = Get<DMToolHudData>(ToolHuds + "/DMToolHud_MapDevice.asset", h =>
            {
                h.icon = ToolIcon("Icon_Map");
                h.showCharge = false;
                h.showCooldown = false;
            });
            d.look.Add(Piece("Board", DMShape.Cube, Vector3.zero, new Vector3(0.45f, 0.45f, 0.02f), wood));
            foreach (float side in new[] { -1f, 1f })
            {
                d.look.Add(Piece("Roller", DMShape.Cylinder, new Vector3(0f, side * 0.235f, 0f), new Vector3(0.045f, 0.47f, 0.045f), wood, new Vector3(0f, 0f, 90f)));
                d.look.Add(Piece("KnobLeft", DMShape.Sphere, new Vector3(-0.25f, side * 0.235f, 0f), Vector3.one * 0.05f, brass));
                d.look.Add(Piece("KnobRight", DMShape.Sphere, new Vector3(0.25f, side * 0.235f, 0f), Vector3.one * 0.05f, brass));
            }
            d.size = new Vector3(0.5f, 0.5f, 0.06f);
            d.center = Vector3.zero;
            d.massKg = 1.2f;
            d.holdPosition = new Vector3(0.34f, -0.42f, 0.7f);
            d.holdEuler = new Vector3(55f, -15f, 0f);
        });

        static DMWallWordsSettings WallWords() => Get<DMWallWordsSettings>(WallWordsPath, w =>
        {
            w.words.AddRange(new[] { "아직 일어나지 마", "여기 와 본 적 있지?", "내 인형\n못 봤어?", "쉿, 듣고 있어", "열까지 세고\n찾아와", "불 끄지 마" });
            w.colors.AddRange(new[] { Hex(0xB5475C), Hex(0x3F6FA8), Hex(0x4F7F56), Hex(0x7A4FA0) });
            w.font = DMFontSet.Current.title;
            w.material = new Material(Shader.Find("DreamMovers/Wall Ink")) { mainTexture = w.font.material.mainTexture, color = new Color(1f, 1f, 1f, 0.85f) };
            AssetDatabase.CreateAsset(w.material, Folder + "/Rooms/M_WallWords.mat");
        });

        const string WallWordsPath = Folder + "/Rooms/DMWallWords_Default.asset";
        const string MapPath = Folder + "/Map/DMMap_Default.asset";
        const string RescuePath = Rules + "/DMRescue_Default.asset";
        const string CarouselPath = Folder + "/Rooms/DMCarousel_Default.asset";
        const string DarkRoomPath = Folder + "/Rooms/DMDarkRoom_Default.asset";
        const string ClockRoomPath = Folder + "/Rooms/DMClockRoom_Default.asset";
        const string RoomNamesPath = Rules + "/DMRoomNames_Default.asset";

        /// <summary>GDD 6.2 and 6.3. Corridors have no name.</summary>
        static DMRoomNames RoomNames() => Get<DMRoomNames>(RoomNamesPath, names =>
        {
            void Name(string room, string displayName, string note = "", float bumpNoise = 1f) =>
                names.names.Add(new DMRoomNames.Entry { room = room, displayName = displayName, note = note, bumpNoise = bumpNoise });
            Name("EntranceHall", "현관 홀");
            Name("CarouselHall", "회전목마 홀", "도는 말에 부딪히면 밀려나요");
            Name("AtticBedroom", "다락 침실", "계단으로만 오르내릴 수 있어요");
            Name("TeacupParlor", "찻잔 응접실", "탁자 밑은 몬스터도 지나가요");
            Name("GlassGallery", "유리 진열실", "부딪히는 소리가 크게 울려요", 1.6f);
            Name("ClockStudy", "시계 서재", "시계가 울리는 동안 소리가 묻혀요");
            Name("Chapel", "성물 예배실", "어두워서 눈에 덜 띄어요");
        });

        const string FavorData = Folder + "/Favors";
        const string FavorSetPath = FavorData + "/DMFavorSet_Default.asset";

        /// <summary>The special requests a quest can have. Numbers for trying it out.</summary>
        static DMFavorSet Favors() => Get<DMFavorSet>(FavorSetPath, set =>
        {
            set.favors.Add(Favor("NothingBroken", "아무것도 깨뜨리지 않기", DMFavorRule.NothingBroken, 1, 20));
            set.favors.Add(Favor("NobodyCaught", "아무도 잡히지 않기", DMFavorRule.NobodyCaught, 1, 20));
            set.favors.Add(Favor("NobodyChased", "몬스터에게 쫓기지 않기", DMFavorRule.NobodyChased, 1, 40));
            set.favors.Add(Favor("ExtraAntiques", "골동품 {0}개 더 가져오기", DMFavorRule.ExtraAntiques, 2, 30));
        });

        static DMFavor Favor(string file, string name, DMFavorRule rule, int amount, int extraReward) =>
            Get<DMFavor>($"{FavorData}/DMFavor_{file}.asset", favor =>
            {
                favor.displayName = name;
                favor.rule = rule;
                favor.amount = amount;
                favor.extraReward = extraReward;
            });

        const string WeatherData = Folder + "/Weather";
        const string WeatherSetPath = WeatherData + "/DMWeatherSet_Default.asset";

        /// <summary>First values for testing. An ordinary dream is as likely as all of these together.</summary>
        static DMDreamWeatherSet Weathers() => Get<DMDreamWeatherSet>(WeatherSetPath, set =>
        {
            set.weathers.Add(Weather("Fog", "안개 낀 꿈", "멀리 안 보인다. 몬스터도 그렇다.", 10, w =>
            {
                w.plainSky = w.fog = true;
                w.sun = 0.7f;
                w.ambient = 1.3f;
                w.sight = 0.6f;
            }));
            set.weathers.Add(Weather("Night", "한밤중 꿈", "아주 어둡다. 몬스터도 잘 못 본다.", 20, w =>
            {
                w.plainSky = true;
                w.skyColor = Hex(0x141830);
                w.light = Hex(0x9FB2FF);
                w.sun = 0.15f;
                w.ambient = 0.8f;
            }));
            set.weathers.Add(Weather("Echo", "메아리 꿈", "모든 소리가 더 멀리까지 들린다.", 25, w => w.noise = 1.5f));
            set.weathers.Add(Weather("Feather", "깃털 꿈", "천천히 떨어지고, 더 높이 뛴다.", 0, w => w.gravity = 0.7f));
            set.weathers.Add(Weather("Glass", "유리 꿈", "골동품이 더 비싸지만 더 잘 깨진다.", 0, w =>
            {
                w.value = 1.4f;
                w.sturdiness = 0.75f;
            }));
        });

        static DMDreamWeather Weather(string file, string name, string effect, int extraReward, System.Action<DMDreamWeather> fill) =>
            Get<DMDreamWeather>($"{WeatherData}/DMWeather_{file}.asset", weather =>
            {
                weather.displayName = name;
                weather.effect = effect;
                weather.extraReward = extraReward;
                fill(weather);
            });

        const string QuirkData = Folder + "/Quirks";

        /// <summary>First values for testing: about one antique in four.</summary>
        public static DMQuirkSet Quirks() => Get<DMQuirkSet>(QuirkData + "/DMQuirkSet_Default.asset", set =>
        {
            set.quirks.Add(Quirk("Crying", "우는", "빨리 옮기면 운다. 웅크려 걸으면 조용하다", 1.3f, 0x7FC8FF, q =>
            {
                q.every = new Vector2(3f, 5f);
                q.calmBelow = 1.9f;
                q.sound = DMSoundCue.QuirkCry;
                q.noise = 9f;
            }));
            set.quirks.Add(Quirk("Stubborn", "고집 센", "가끔 몸부림친다. 들썩일 때 놓으면 잠잠해진다", 1.4f, 0xFF7F6E, q =>
            {
                q.every = new Vector2(6f, 11f);
                q.warnSeconds = 0.9f;
                q.sound = DMSoundCue.QuirkTug;
                q.kick = 4f;
            }));
            set.quirks.Add(Quirk("Glowing", "빛나는", "늘 빛난다. 들고 있으면 눈에 잘 띈다", 1.2f, 0xFFD977, q => q.glow = 1.5f));
        });

        static DMQuirk Quirk(string file, string name, string effect, float value, int color, System.Action<DMQuirk> fill) =>
            Get<DMQuirk>($"{QuirkData}/DMQuirk_{file}.asset", quirk =>
            {
                quirk.displayName = name;
                quirk.effect = effect;
                quirk.value = value;
                quirk.color = Hex(color);
                fill(quirk);
            });

        /// <summary>The cleaning test scenes: ten minutes.</summary>
        public static DMRoundSettings CleaningTestRound() => Get<DMRoundSettings>(Folder + "/Cleaning/DMRoundSettings_CleaningTest.asset");
        public static DMEscapeSettings Escape() => Get<DMEscapeSettings>(Rules + "/DMEscapeSettings_MusicBox.asset");
        public static DMMomentLooks Moments() => Get<DMMomentLooks>(Rules + "/DMMomentLooks_Default.asset", m =>
        {
            m.looks.Add(new DMMomentLooks.Look { moment = DMMoment.Delivered, shape = DMPieceShape.Spark, color = Hex(0xFFC93C), count = 26, pieceSize = 0.06f, speed = 2.6f, lifetime = 1.3f });
            m.looks.Add(new DMMomentLooks.Look { moment = DMMoment.Caught, shape = DMPieceShape.Puff, color = Hex(0xFFF6E8), count = 34, pieceSize = 0.13f, speed = 3f, lifetime = 2f });
            m.looks.Add(new DMMomentLooks.Look { moment = DMMoment.Revived, shape = DMPieceShape.Puff, color = Hex(0xFF9EBB), count = 18, pieceSize = 0.06f, speed = 2f, lifetime = 1.2f });
            m.looks.Add(new DMMomentLooks.Look { moment = DMMoment.Cleaned, shape = DMPieceShape.Spark, color = Hex(0xFFF6E8), count = 16, pieceSize = 0.05f, speed = 1.6f, lifetime = 0.8f });
            m.looks.Add(new DMMomentLooks.Look { moment = DMMoment.Rinsed, shape = DMPieceShape.Puff, color = Hex(0xA9D6E8), count = 14, pieceSize = 0.05f, speed = 1.6f, lifetime = 0.8f });
        });
        public static DMAppraisalRule Appraisal() => Get<DMRemainingValueAppraisal>(Rules + "/DMAppraisal_RemainingValue.asset");

        public static DMDollSettings Doll() => Get<DMDollSettings>(Folder + "/Doll/DMDoll_Default.asset");
        /// <summary>Water, what the bucket gives.</summary>
        public static DMCleanMethod Water() => Get<DMCleanMethod>(Folder + "/Cleaning/DMCleanMethod_Water.asset");

        /// <summary>The mop that lies in a dream with stains.</summary>
        public static DMSoilSettings MopSoil() => Soil("Mop");

        /// <summary>The one a fresh run begins with.</summary>
        public static DMSoilSettings OldMopSoil() => Soil("OldMop");

        static DMSoilSettings Soil(string tool) => Get<DMSoilSettings>($"{Folder}/Cleaning/DMSoil_{tool}.asset", soil => soil.cleanedBy.Add(Water()));

        public static DMToolGripSettings MopGrip() => Get<DMToolGripSettings>(Folder + "/Doll/DMToolGrip_Mop.asset");
        public static DMGrabSettings Grab()
        {
            var grab = Get<DMGrabSettings>(Folder + "/Doll/DMGrab_Default.asset");
            if (grab.threadMaterial == null)
            {
                grab.threadMaterial = Unlit(Folder + "/Doll/M_Thread.mat", Color.white);
                EditorUtility.SetDirty(grab);
            }
            return grab;
        }

        public static DMThrowSettings Throw() => Get<DMThrowSettings>(Folder + "/Doll/DMThrow_Default.asset", t =>
        {
            t.hud = ThrowHud();
            t.pathMaterial = ShotPathMaterial();
        });

        public static DMPointSettings Point() => Get<DMPointSettings>(Folder + "/Doll/DMPoint_Default.asset");

        public static DMPocketSettings Pocket() => Get<DMPocketSettings>(Folder + "/Doll/DMPocket_Default.asset");

        public static DMVoiceMemorySettings VoiceMemory() => Get<DMVoiceMemorySettings>(Rules + "/DMVoiceMemory_Default.asset",
            v => v.speechModel = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/ThirdParty/SileroVAD/silero_vad_16k.bytes"));

        public static DMVoiceSettings Voice() => Get<DMVoiceSettings>(Rules + "/DMVoiceSettings_Default.asset");
        public static DMConnectionSettings Connection() => Get<DMConnectionSettings>(Rules + "/DMConnectionSettings_Default.asset");

        // ---- Monsters ----

        const string Monsters = Folder + "/Monsters";

        public static DMButlerProfile Butler() => WithGait(Get<DMButlerProfile>(Monsters + "/DMMonster_CandleButler.asset", p =>
        {
            p.sight = Get<DMSightSettings>(Monsters + "/DMSight_Butler.asset");
            p.awareness = Get<DMAwarenessSettings>(Monsters + "/DMAwareness_Butler.asset");
            p.search = Get<DMSearchSettings>(Monsters + "/DMSearch_Butler.asset", s => s.guesses = true);
            p.traces = Get<DMTraceSettings>(Monsters + "/DMTraces_Butler.asset");
        }), Get<DMGaitSettings>(Monsters + "/DMGait_Butler.asset"));

        /// <summary>First values for testing. Counted per dream: a trick used now and then is never learned.</summary>
        public static DMLearningSettings Learning() => Get<DMLearningSettings>(Monsters + "/DMLearning_Default.asset", l =>
        {
            l.lessons.Add(Lesson(DMTrick.Hiding, "집사", "집사가 잊었다\n서랍장을 덜 뒤진다", 10f, 0f, (3, 7f, "집사가 배웠다\n가까운 서랍장을 열어 본다"), (5, 14f, "집사가 더 배웠다\n먼 서랍장까지 열어 본다")));
            l.lessons.Add(Lesson(DMTrick.Sneaking, "집사", "집사가 잊었다\n아래쪽을 덜 살핀다", 10f, 0f, (3, 1.3f, "집사가 배웠다\n아래쪽도 살핀다"), (6, 1.6f, "집사가 더 배웠다\n웅크려도 금방 알아챈다")));
            l.lessons.Add(Lesson(DMTrick.Decoy, "종 달린 말", "말이 잊었다\n미끼에 더 잘 속는다", 20f, 0f, (2, 15f, "말이 배웠다\n미끼에 덜 속는다"), (4, 40f, "말이 더 배웠다\n미끼에 거의 안 속는다")));
            l.lessons.Add(Lesson(DMTrick.Striking, "몬스터", "몬스터가 잊었다\n다시 잘 비틀거린다", 0f, 0f, (4, 1.6f, "몬스터가 배웠다\n맞아도 덜 비틀거린다")));
            l.lessons.Add(Lesson(DMTrick.Losing, "집사", "집사가 잊었다\n놓친 곳에 덜 간다", 8f, 8f, (2, 45f, "집사가 배웠다\n자주 놓친 곳에 또 간다")));
        });

        static DMLesson Lesson(DMTrick trick, string who, string forgotten, float rest, float samePlace, params (int times, float amount, string words)[] steps)
        {
            var lesson = new DMLesson { trick = trick, who = who, restSeconds = rest, samePlace = samePlace, forgotten = forgotten };
            foreach ((int times, float amount, string words) in steps)
            {
                lesson.steps.Add(new DMLesson.Step { times = times, amount = amount, words = words });
            }
            return lesson;
        }

        public static DMExposureSettings Exposure() => Get<DMExposureSettings>(Monsters + "/DMExposure_Doll.asset");

        /// <summary>Blind, so it only tries a little further on and to one side.</summary>
        static DMSearchSettings HorseSearch() => Get<DMSearchSettings>(Monsters + "/DMSearch_BellHorse.asset", s =>
        {
            s.nextSpotSeconds = 1.6f;
            s.nextSpots = new List<Vector2> { new Vector2(0.5f, 3f), new Vector2(2.5f, 0.5f) };
            s.minSpots = 3;
            s.maxSeconds = 14f;
        });

        static DMRoamSettings HorseRoam() => Get<DMRoamSettings>(Monsters + "/DMRoam_BellHorse.asset");

        public static DMBellHorseProfile BellHorse() => WithGait(Get<DMBellHorseProfile>(Monsters + "/DMMonster_BellHorse.asset", p =>
        {
            p.search = HorseSearch();
            p.roam = HorseRoam();
            p.hearing = Get<DMHearingSettings>(Monsters + "/DMHearing_BellHorse.asset", h =>
            {
                // A doll's own steps count however close: walking right past it is the last thing to get away with.
                h.rules.Add(new DMHearingSettings.Rule { kind = DMNoiseKind.Footstep, evenWhenClose = true, strength = 0.6f });
                h.rules.Add(new DMHearingSettings.Rule { kind = DMNoiseKind.Landing, evenWhenClose = true });
                // The butler's bell is the call it waits for.
                h.rules.Add(new DMHearingSettings.Rule { kind = DMNoiseKind.Bell, throughWalls = true, alwaysLoud = true });
            });
        }), Get<DMGaitSettings>(Monsters + "/DMGait_BellHorse.asset", g =>
            {
                g.stride = 1.4f;
                g.legSwing = 34f;
                g.fullSwingSpeed = 3f;
                g.bob = 0.06f;
                g.leanPerSpeed = 0.8f;
                g.maxLean = 5f;
                g.breath = 0.015f;
                g.breathSeconds = 2.8f;
            }));

        /// <summary>Its walk, unless it has one already.</summary>
        static T WithGait<T>(T profile, DMGaitSettings gait) where T : DMMonsterProfile
        {
            if (profile.gait == null)
            {
                profile.gait = gait;
                EditorUtility.SetDirty(profile);
            }
            return profile;
        }

        public static DMHealthSettings ButlerHealth() => Get<DMHealthSettings>(Monsters + "/DMHealth_Butler.asset");
        public static DMHealthSettings BellHorseHealth() => Get<DMHealthSettings>(Monsters + "/DMHealth_BellHorse.asset", h =>
        {
            h.health = 8;
            h.puffColor = new Color(0.45f, 0.68f, 0.6f);
        });

        // ---- What monsters can do (the times are first values for testing) ----

        const string Abilities = Monsters + "/Abilities";

        public static DMCatchSettings ButlerCatch() => Get<DMCatchSettings>(Abilities + "/DMAbility_ButlerCatch.asset", a =>
        {
            FillCatch(a);
            a.windupPose = new DMAbilityPose { lean = 12f };
            a.recoveryPose = new DMAbilityPose { lean = 20f };
        });

        public static DMCatchSettings BellHorseCatch() => Get<DMCatchSettings>(Abilities + "/DMAbility_BellHorseCatch.asset", a =>
        {
            FillCatch(a);
            a.windupPose = new DMAbilityPose { lean = 10f };
            a.recoveryPose = new DMAbilityPose { lean = 6f };
        });

        static void FillCatch(DMCatchSettings a)
        {
            a.windupSeconds = 0.3f;
            a.recoverySeconds = 0.4f;
            a.windupCue = DMSoundCue.Reach;
        }

        /// <summary>First values for testing. Seldom, and never up close: heard twice in a row it is only a joke.</summary>
        public static DMMimicSettings ButlerMimic() => Get<DMMimicSettings>(Abilities + "/DMAbility_ButlerMimic.asset", a =>
        {
            a.windupSeconds = 0.6f;
            a.recoverySeconds = 0.5f;
            a.cooldownSeconds = 50f;
            a.standsInWindup = false;
            a.standsInRecovery = false;
            a.windupPose = new DMAbilityPose { lean = -8f };
            a.activePose = new DMAbilityPose { lean = -8f };
        });

        /// <summary>It walks on with the bell up, and rings every five seconds of a chase.</summary>
        public static DMBellSettings ButlerBell() => Get<DMBellSettings>(Abilities + "/DMAbility_ButlerBell.asset", a =>
        {
            a.windupSeconds = 0.4f;
            a.recoverySeconds = 0.8f;
            a.cooldownSeconds = 4.6f;
            a.standsInWindup = false;
            a.standsInRecovery = false;
            a.activeCue = DMSoundCue.ButlerBell;
        });

        public static DMChargeSettings BellHorseCharge() => Get<DMChargeSettings>(Abilities + "/DMAbility_BellHorseCharge.asset", a =>
        {
            a.windupSeconds = 0.6f;
            a.recoverySeconds = 0.8f;
            a.windupCue = DMSoundCue.HorseRear;
            a.recoveryCue = DMSoundCue.HorseWinded;
            a.windupPose = new DMAbilityPose { lean = -28f, lift = 0.3f, shake = 3f, shakesPerSecond = 7f };
            a.activePose = new DMAbilityPose { lean = 5f, lift = 0.05f, shake = 5f, shakesPerSecond = 3f };
            a.recoveryPose = new DMAbilityPose { lean = 9f, lift = -0.03f, shake = 2f, shakesPerSecond = 2f };
        });

        // ---- Weapons (names, shapes and numbers are first values for testing) ----

        const string Weapons = Folder + "/Weapons";

        /// <summary>Held at its thick end, the point forward.</summary>
        public static DMWeaponData KnittingNeedle() => WithTrail(Get<DMMeleeWeaponData>(Weapons + "/DMWeapon_KnittingNeedle.asset", w =>
        {
            var ivory = new Color(0.93f, 0.87f, 0.74f);
            var red = new Color(0.75f, 0.2f, 0.24f);
            w.displayName = "큰 뜨개바늘";
            w.useLabel = "휘두르기";
            w.hud = NeedleHud();
            w.damage = 2;
            w.knockback = 0.45f;
            w.cooldown = 1.1f;
            w.look.Add(Piece("Knob", DMShape.Sphere, new Vector3(0f, 0f, -0.14f), Vector3.one * 0.1f, red));
            w.look.Add(Piece("Grip", DMShape.Cylinder, new Vector3(0f, 0f, 0f), new Vector3(0.05f, 0.2f, 0.05f), red, new Vector3(90f, 0f, 0f)));
            w.look.Add(Piece("Shaft", DMShape.Cylinder, new Vector3(0f, 0f, 0.32f), new Vector3(0.036f, 0.72f, 0.036f), ivory, new Vector3(90f, 0f, 0f)));
            w.look.Add(Piece("Point", DMShape.Cone, new Vector3(0f, 0f, 0.74f), new Vector3(0.036f, 0.12f, 0.036f), ivory, new Vector3(90f, 0f, 0f)));
            w.size = new Vector3(0.1f, 0.1f, 1f);
            w.center = new Vector3(0f, 0f, 0.31f);
            w.isRound = true;
            w.massKg = 1.2f;
            w.holdPosition = new Vector3(0.3f, -0.27f, 0.42f);
            w.holdEuler = new Vector3(-35f, -14f, 0f);
        }));

        /// <summary>A forked stick with a rubber band; its shots are buttons.</summary>
        public static DMWeaponData Slingshot() => Get<DMRangedWeaponData>(Weapons + "/DMWeapon_ButtonSlingshot.asset", w =>
        {
            var wood = new Color(0.52f, 0.33f, 0.18f);
            w.displayName = "단추 새총";
            w.useLabel = "당겼다 놓아 쏘기";
            w.hud = SlingshotHud();
            w.damage = 1;
            w.staggerSeconds = 0.6f;
            w.knockback = 0.15f;
            w.cooldown = 0.4f;
            w.noiseRadius = 5f;
            w.hitNoiseRadius = 7f;
            w.useSound = DMSoundCue.WeaponShot;
            w.pathMaterial = ShotPathMaterial();
            w.look.Add(Piece("Handle", DMShape.Cylinder, new Vector3(0f, -0.1f, 0f), new Vector3(0.045f, 0.22f, 0.045f), wood));
            w.look.Add(Piece("Fork_R", DMShape.Cylinder, new Vector3(0.04f, 0.07f, 0f), new Vector3(0.035f, 0.17f, 0.035f), wood, new Vector3(0f, 0f, -28f)));
            w.look.Add(Piece("Fork_L", DMShape.Cylinder, new Vector3(-0.04f, 0.07f, 0f), new Vector3(0.035f, 0.17f, 0.035f), wood, new Vector3(0f, 0f, 28f)));
            w.size = new Vector3(0.2f, 0.36f, 0.08f);
            w.center = new Vector3(0f, -0.03f, 0f);
            w.massKg = 0.5f;
            w.holdPosition = new Vector3(0.22f, -0.24f, 0.62f);
            w.holdEuler = Vector3.zero;
        });

        // ---- Purifying (first values, for testing) ----

        const string Purify = Folder + "/Purify";

        public static DMFearSettings Fear() => Get<DMFearSettings>(Purify + "/DMFear_Default.asset");

        /// <summary>A brass drum in a wooden cradle with a crank on its side: a music box for one tune.</summary>
        public static DMPurifierData LullabyBox() => Get<DMPurifierData>(Purify + "/DMPurifier_LullabyBox.asset", p =>
        {
            var wood = new Color(0.5f, 0.32f, 0.2f);
            var brass = new Color(0.86f, 0.68f, 0.32f);
            var plum = new Color(0.45f, 0.2f, 0.36f);
            p.displayName = "자장가 태엽통";
            p.useLabel = "누르고 있는 동안 달래기";
            p.hud = LullabyHud();
            p.look.Add(Piece("Cradle", DMShape.Cube, new Vector3(0f, -0.06f, 0f), new Vector3(0.2f, 0.06f, 0.15f), wood));
            p.look.Add(Piece("Drum", DMShape.Cylinder, new Vector3(0f, 0.02f, 0f), new Vector3(0.13f, 0.17f, 0.13f), brass, new Vector3(0f, 0f, 90f)));
            p.look.Add(Piece("Cap", DMShape.Cylinder, new Vector3(-0.09f, 0.02f, 0f), new Vector3(0.15f, 0.02f, 0.15f), plum, new Vector3(0f, 0f, 90f)));
            p.look.Add(Piece("Axle", DMShape.Cylinder, new Vector3(0.11f, 0.02f, 0f), new Vector3(0.025f, 0.06f, 0.025f), plum, new Vector3(0f, 0f, 90f)));
            p.look.Add(Piece("Crank", DMShape.Cube, new Vector3(0.14f, 0.02f, 0f), new Vector3(0.02f, 0.16f, 0.03f), brass));
            p.size = new Vector3(0.24f, 0.2f, 0.16f);
            p.center = Vector3.zero;
            p.massKg = 0.8f;
            p.holdPosition = new Vector3(0.36f, -0.36f, 0.8f);
            p.holdEuler = new Vector3(0f, -20f, 0f);
        });

        /// <summary>For needles made before there was a trail, too.</summary>
        static DMMeleeWeaponData WithTrail(DMMeleeWeaponData weapon)
        {
            if (weapon.trailMaterial == null)
            {
                weapon.trailMaterial = ShotPathMaterial();
                EditorUtility.SetDirty(weapon);
            }
            return weapon;
        }

        public static Material ShotPathMaterial() => Unlit(Weapons + "/M_ShotPath.mat", new Color(1f, 0.93f, 0.72f));

        /// <summary>Seen in the dark, too. An asset, so its shader is in the build.</summary>
        static Material Unlit(string path, Color color)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                material.SetColor("_BaseColor", color);
                AssetDatabase.CreateAsset(material, path);
            }
            return material;
        }

        const string ToolHuds = Folder + "/ToolHud";

        /// <summary>What the screen shows while each tool is in the hand.</summary>
        public static DMToolHudData NeedleHud() => Get<DMToolHudData>(ToolHuds + "/DMToolHud_KnittingNeedle.asset", h => h.icon = ToolIcon("Icon_Needle"));

        public static DMToolHudData SlingshotHud() => Get<DMToolHudData>(ToolHuds + "/DMToolHud_ButtonSlingshot.asset", h =>
        {
            h.icon = ToolIcon("Icon_Button");
            h.showCount = true;
            h.countName = "단추";
            h.lowText = "단추 부족";
            h.emptyText = "단추 없음";
            h.showCharge = true;
            h.fullText = "꽉 당김!";
        });

        public static DMToolHudData ThrowHud() => Get<DMToolHudData>(ToolHuds + "/DMToolHud_Throw.asset", h =>
        {
            h.showCharge = true;
            h.showCooldown = false;
        });

        public static DMToolHudData LullabyHud() => Get<DMToolHudData>(ToolHuds + "/DMToolHud_LullabyBox.asset", h =>
        {
            h.icon = ToolIcon("Icon_Lullaby");
            h.showCharge = true;
            h.showCooldown = false;
            h.chargeColor = new Color(1f, 0.86f, 0.55f);
        });

        static Texture2D ToolIcon(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>(ProjectFolders.Root + "/Art/UI/Hud/Icons/" + name + ".png");

        static DMToolPiece Piece(string name, DMShape shape, Vector3 position, Vector3 size, Color color, Vector3 euler = default) =>
            new DMToolPiece { name = name, shape = shape, position = position, size = size, color = color, euler = euler };

        // ---- The wardrobe (simple shapes until the models are in) ----

        /// <summary>Animal ears and clothes in the order of GDD 5.1.</summary>
        public static DMWardrobeData Wardrobe() => Get<DMWardrobeData>(ProjectFolders.Root + "/Resources/" + DMWardrobeData.ResourceName + ".asset", all =>
        {
            var pink = new Color(0.95f, 0.7f, 0.72f);
            var dark = new Color(0.14f, 0.11f, 0.12f);
            var cream = new Color(1f, 0.95f, 0.86f);
            all.costumes.Add(Clothes("여우 옷",
                Pair(Ear("Ear", DMShape.Cone, new Vector3(0.28f, 0.5f, 0f), new Vector3(0.34f, 0.5f, 0.16f), 14f)),
                Pair(Ear("EarTip", DMShape.Cone, new Vector3(0.33f, 0.66f, 0f), new Vector3(0.14f, 0.2f, 0.17f), 14f, dark)),
                new[] { Tail(DMShape.Sphere, new Vector3(0.34f, 0.5f, 0.34f), -0.75f), Tail(DMShape.Sphere, new Vector3(0.2f, 0.2f, 0.2f), -0.95f, cream) }));
            all.costumes.Add(Clothes("곰 옷",
                Pair(Ear("Ear", DMShape.Sphere, new Vector3(0.34f, 0.4f, 0f), new Vector3(0.3f, 0.3f, 0.2f), 0f)),
                Pair(Ear("EarInside", DMShape.Sphere, new Vector3(0.34f, 0.4f, 0.07f), new Vector3(0.17f, 0.17f, 0.1f), 0f, cream)),
                new[] { Tail(DMShape.Sphere, Vector3.one * 0.26f, -0.55f) }));
            all.costumes.Add(Clothes("토끼 옷",
                Pair(Ear("Ear", DMShape.Cylinder, new Vector3(0.17f, 0.8f, 0f), new Vector3(0.18f, 0.75f, 0.1f), 0f)),
                Pair(Ear("EarInside", DMShape.Cylinder, new Vector3(0.17f, 0.82f, 0.04f), new Vector3(0.1f, 0.6f, 0.06f), 0f, pink)),
                new[] { Tail(DMShape.Sphere, Vector3.one * 0.32f, -0.55f, cream) }));
            all.costumes.Add(Clothes("원숭이 옷",
                Pair(Ear("Ear", DMShape.Sphere, new Vector3(0.52f, 0.05f, 0f), new Vector3(0.32f, 0.36f, 0.12f), 0f)),
                Pair(Ear("EarInside", DMShape.Sphere, new Vector3(0.53f, 0.05f, 0.04f), new Vector3(0.18f, 0.22f, 0.08f), 0f, cream)),
                new[] { Tail(DMShape.Cylinder, new Vector3(0.12f, 0.9f, 0.12f), -0.75f) }));
            all.costumes.Add(Clothes("쥐 옷",
                Pair(Ear("Ear", DMShape.Sphere, new Vector3(0.4f, 0.42f, 0f), new Vector3(0.5f, 0.5f, 0.12f), 0f)),
                Pair(Ear("EarInside", DMShape.Sphere, new Vector3(0.4f, 0.42f, 0.04f), new Vector3(0.32f, 0.32f, 0.08f), 0f, pink)),
                new[] { Tail(DMShape.Cylinder, new Vector3(0.05f, 1f, 0.05f), -0.75f, pink) }));

            // The first five are the knit colors of the Tripo test dolls, in the same order as the animals.
            all.colors.Add(Colors("주황", 0xE0602F, 0xF4E3C1));
            all.colors.Add(Colors("갈색", 0x8A5638, 0x6FA8DC));
            all.colors.Add(Colors("분홍", 0xD0708C, 0xF7E9EE));
            all.colors.Add(Colors("노랑", 0xE2A23A, 0x7A3C5C));
            all.colors.Add(Colors("회색", 0xBDB9BC, 0xC44838));
            all.colors.Add(Colors("남색", 0x2F3B69, 0xE2A23A));
            all.colors.Add(Colors("초록", 0x4E7F55, 0xF4E3C1));

            all.hats.Add(new DMWardrobeData.Piece { displayName = "모자 없음" });
            all.hats.Add(Clothes("고깔모자", new[] { Hat("Cone", DMShape.Cone, new Vector3(0.04f, 0.7f, -0.04f), new Vector3(0.42f, 0.5f, 0.42f)) }));
            all.hats.Add(Clothes("중절모", new[]
            {
                Hat("Brim", DMShape.Cylinder, new Vector3(0f, 0.43f, 0f), new Vector3(0.72f, 0.04f, 0.72f)),
                Hat("Crown", DMShape.Cylinder, new Vector3(0f, 0.57f, 0f), new Vector3(0.46f, 0.26f, 0.46f)),
                Hat("Band", DMShape.Cylinder, new Vector3(0f, 0.47f, 0f), new Vector3(0.47f, 0.06f, 0.47f), dark)
            }));
            all.hats.Add(Clothes("털모자", new[]
            {
                Hat("Cap", DMShape.Sphere, new Vector3(0f, 0.2f, -0.03f), new Vector3(1.02f, 0.75f, 1.02f)),
                Hat("Bobble", DMShape.Sphere, new Vector3(0f, 0.62f, -0.03f), Vector3.one * 0.22f, cream)
            }));
        });

        static DMWardrobeData.Piece Clothes(string name, params DMLookPiece[][] shapes)
        {
            var piece = new DMWardrobeData.Piece { displayName = name };
            foreach (DMLookPiece[] group in shapes)
            {
                piece.shapes.AddRange(group);
            }
            return piece;
        }

        static DMLookPiece[] Pair(DMLookPiece right)
        {
            DMLookPiece left = right;
            left.position.x = -right.position.x;
            left.euler.z = -right.euler.z;
            right.name += "_R";
            left.name += "_L";
            return new[] { left, right };
        }

        static DMLookPiece Shape(string name, DMShape shape, Vector3 position, Vector3 size, Color? own, DMLookPiece.Paint paint) => new DMLookPiece
        {
            name = name,
            shape = shape,
            position = position,
            size = size,
            paint = own.HasValue ? DMLookPiece.Paint.Own : paint,
            ownColor = own ?? Color.white
        };

        /// <summary>The right one; leans outwards by this many degrees.</summary>
        static DMLookPiece Ear(string name, DMShape shape, Vector3 position, Vector3 size, float lean, Color? own = null)
        {
            DMLookPiece ear = Shape(name, shape, position, size, own, DMLookPiece.Paint.Clothes);
            ear.euler = new Vector3(0f, 0f, -lean);
            return ear;
        }

        static DMLookPiece Hat(string name, DMShape shape, Vector3 position, Vector3 size, Color? own = null) => Shape(name, shape, position, size, own, DMLookPiece.Paint.Trim);

        /// <summary>On the back of the clothes, low down.</summary>
        static DMLookPiece Tail(DMShape shape, Vector3 size, float back, Color? own = null)
        {
            DMLookPiece tail = Shape("Tail", shape, new Vector3(0f, -0.45f, back), size, own, DMLookPiece.Paint.Clothes);
            tail.onBody = true;
            tail.euler = shape == DMShape.Cylinder ? new Vector3(-55f, 0f, 0f) : Vector3.zero;
            return tail;
        }

        static DMWardrobeData.ColorSet Colors(string name, int clothes, int trim) => new DMWardrobeData.ColorSet { displayName = name, clothes = Hex(clothes), trim = Hex(trim) };

        static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        // ---- Sound (placeholder recordings, Audio/**/Temp_*) ----

        const string SoundData = Folder + "/Sounds";
        const string SoundListPath = ProjectFolders.Root + "/Resources/" + DMSoundList.ResourceName + ".asset";

        /// <summary>The game's sound list, with an entry and a sound asset for every cue that has none yet.</summary>
        public static DMSoundList Sounds()
        {
            DMSoundList list = Get<DMSoundList>(SoundListPath);
            foreach (DMSoundCue cue in System.Enum.GetValues(typeof(DMSoundCue)))
            {
                bool listed = false;
                foreach (DMSoundList.Entry entry in list.Entries)
                {
                    listed |= entry.cue == cue;
                }
                if (cue != DMSoundCue.None && !listed)
                {
                    list.Set(cue, Get<DMSound>($"{SoundData}/DMSound_{cue}.asset", sound => FirstSound(sound, cue)));
                    EditorUtility.SetDirty(list);
                }
            }
            return list;
        }

        static void FirstSound(DMSound sound, DMSoundCue cue)
        {
            foreach (string guid in AssetDatabase.FindAssets($"Temp_{cue} t:AudioClip", new[] { ProjectFolders.Root + "/Audio" }))
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(guid));
                if (clip.name == $"Temp_{cue}" || clip.name.StartsWith($"Temp_{cue}_"))
                {
                    sound.clips.Add(clip);
                }
            }
            sound.music = cue >= DMSoundCue.MusicMenu && cue <= DMSoundCue.MusicChase;
            sound.flat = sound.music || cue == DMSoundCue.Click || cue == DMSoundCue.Hover || cue == DMSoundCue.Banked || cue == DMSoundCue.MonsterLearned || cue >= DMSoundCue.EscapeOpens && cue <= DMSoundCue.Repair;
            if (sound.flat)
            {
                sound.pitch = Vector2.one;
                sound.atOnce = 2;
            }
            // How far players hear it: about as far as monsters do.
            sound.silentFrom = cue switch
            {
                DMSoundCue.StepWalk => 10f,
                DMSoundCue.StepRun => 14f,
                DMSoundCue.Grab => 8f,
                DMSoundCue.Mop => 8f,
                DMSoundCue.Cleaned => 8f,
                DMSoundCue.Rinsed => 8f,
                DMSoundCue.CartRoll => 10f,
                DMSoundCue.Decoy => 25f,
                DMSoundCue.Point => 60f,
                DMSoundCue.Break => 30f,
                DMSoundCue.ButlerBell => 45f,
                DMSoundCue.HorseStep => 25f,
                DMSoundCue.HorseRear => 30f,
                DMSoundCue.WeaponSwing => 8f,
                DMSoundCue.SlingDraw => 6f,
                DMSoundCue.SlingReady => 6f,
                DMSoundCue.Thrown => 10f,
                DMSoundCue.MonsterDefeated => 30f,
                DMSoundCue.FearBurst => 30f,
                _ => 18f
            };
        }

        // ---- Workshop (first values, for testing) ----

        const string WorkshopData = Folder + "/Workshop";

        public static DMFacilityData Workbench() => Get<DMFacilityData>(WorkshopData + "/DMFacility_Workbench.asset", data =>
        {
            data.displayName = "작업장";
            data.description = "작은 별채. 갖출수록 더 좋은 장비를 살 수 있다.";
            data.levels.Add(new DMFacilityLevel { cost = 2000, unlocks = "장비 1단계" });
            data.levels.Add(new DMFacilityLevel { cost = 10000, unlocks = "장비 2단계" });
        });

        public static DMFacilityData Dispatch() => Get<DMFacilityData>(WorkshopData + "/DMFacility_Dispatch.asset", data =>
        {
            data.displayName = "출동 장치";
            data.description = "꿈으로 데려다주는 장치. 갖출수록 더 깊은 꿈에 갈 수 있다.";
            data.levels.Add(new DMFacilityLevel { cost = 5000, unlocks = "깊은 저택 의뢰" });
            data.levels.Add(new DMFacilityLevel { cost = 24000, unlocks = "가장 깊은 저택 의뢰" });
        });

        public static DMWorkshopRules Workshop()
        {
            DMWorkshopRules rules = NewWorkshop();
            if (rules.equipment == null)
            {
                rules.equipment = Equipment();
                EditorUtility.SetDirty(rules);
            }
            if (rules.worth == null)
            {
                rules.worth = Worth();
                EditorUtility.SetDirty(rules);
            }
            if (rules.strengths == null)
            {
                rules.strengths = Strengths();
                EditorUtility.SetDirty(rules);
            }
            if (rules.patchwork == null)
            {
                rules.patchwork = PatchworkDataBuilder.Settings(rules);
                EditorUtility.SetDirty(rules);
            }
            Effects();
            WornSet(rules);
            return rules;
        }

        const string ToyData = Folder + "/Toys";

        /// <summary>Balls of yarn, to throw about in the workshop. First values for testing.</summary>
        public static DMToySettings Toys() => Get<DMToySettings>(ToyData + "/DMToys_Default.asset", toys =>
        {
            toys.toys.Add(Yarn("Red", "빨간 실뭉치", new Color(0.86f, 0.3f, 0.32f)));
            toys.toys.Add(Yarn("Yellow", "노란 실뭉치", new Color(0.95f, 0.78f, 0.35f)));
            toys.toys.Add(Yarn("Blue", "파란 실뭉치", new Color(0.4f, 0.58f, 0.86f)));
            toys.toys.Add(Yarn("Green", "초록 실뭉치", new Color(0.46f, 0.72f, 0.48f)));
        });

        static DMValuableData Yarn(string file, string name, Color tint) => Get<DMValuableData>($"{ToyData}/DMToy_Yarn{file}.asset", data =>
        {
            data.displayName = name;
            data.value = 0;
            data.massKg = 0.5f;
            data.shape = DMShape.Sphere;
            data.size = Vector3.one * 0.24f;
            data.tint = tint;
            data.roughness = 1f;
        });

        const string StrengthData = Folder + "/Strength";

        /// <summary>First values for testing. Even the strongest stays slower than a walking doll (3.3): a chase can always be won.</summary>
        static DMDreamStrengthSet Strengths() => Get<DMDreamStrengthSet>(StrengthData + "/DMStrengthSet_Default.asset", set =>
        {
            set.strengths.Add(Strength("Calm", "잔잔한 꿈", "몬스터가 느리고 수법을 배우지 않는다.", -20, 0.85f, 0.7f, false));
            set.strengths.Add(set.usual = Strength("Usual", "보통 꿈", "몬스터가 평소 그대로다.", 0, 1f, 1f));
            set.strengths.Add(Strength("Fierce", "사나운 꿈", "몬스터가 빠르고 금방 알아챈다.", 40, 1.15f, 1.4f));
        });

        static DMDreamStrength Strength(string file, string name, string effect, int extraReward, float speed, float notice, bool learns = true) =>
            Get<DMDreamStrength>($"{StrengthData}/DMStrength_{file}.asset", strength =>
            {
                strength.displayName = name;
                strength.effect = effect;
                strength.extraReward = extraReward;
                strength.speed = speed;
                strength.notice = notice;
                strength.learns = learns;
            });

        /// <summary>Whether an antique's worth is told in a dream, and its grades.</summary>
        static DMWorthSettings Worth() => Get<DMWorthSettings>("Assets/_DreamMovers/Data/Worth/DMWorth_Default.asset", worth =>
        {
            worth.grades.Add(new DMWorthGrade { name = "흔함", looks = "평범해 보인다", from = 0, color = new Color(0.85f, 0.8f, 0.72f) });
            worth.grades.Add(new DMWorthGrade { name = "귀함", looks = "귀해 보인다", from = 1200, color = new Color(0.45f, 0.75f, 0.95f) });
            worth.grades.Add(new DMWorthGrade { name = "아주 귀함", looks = "아주 귀해 보인다", from = 2500, color = new Color(1f, 0.76f, 0.25f) });
        });

        static DMWorkshopRules NewWorkshop() => Get<DMWorkshopRules>(WorkshopData + "/DMWorkshopRules_Default.asset", rules =>
        {
            rules.appraisal = Appraisal();
            rules.facilities.Add(Workbench());
            rules.facilities.Add(Dispatch());
            rules.questBoard = QuestBoard();
        });

        /// <summary>The seven kinds; prices, numbers and levels are first values for testing.</summary>
        static DMEquipmentCatalog Equipment() => Get<DMEquipmentCatalog>(WorkshopData + "/DMEquipmentCatalog_Default.asset", catalog =>
        {
            var bench1 = Get<DMFacilityCondition>(WorkshopData + "/DMCondition_Workbench1.asset", c => Set(c, ("facility", Workbench()), ("level", 1)));
            var bench2 = Get<DMFacilityCondition>(WorkshopData + "/DMCondition_Workbench2.asset", c => Set(c, ("facility", Workbench()), ("level", 2)));
            catalog.items.Add(Item("Padding", "완충 포장지", "물건을 감싸 금이 덜 가게 한다.", 200, 8));
            catalog.items.Add(Item("Socks", "조용한 양말", "발소리를 줄인다.", 500, 4));
            catalog.items.Add(Item("Flashlight", "손전등", "어두운 방을 비춘다.", 300, 4));
            catalog.items.Add(Item("Cart", "손수레", "무거운 것을 혼자서도 옮긴다.", 1200, 2, bench1));
            catalog.items.Add(Item("Needle", "응급 바늘", "솜뭉치가 된 친구를 그 자리에서 살린다.", 800, 4, bench1));
            catalog.items.Add(Item("Strap", "담요 끈", "큰 물건을 옮기기 쉽게 묶는다.", 900, 2, bench2));
            catalog.items.Add(Item("Decoy", "미끼 오르골", "소리로 몬스터를 꾀어낸다.", 600, 4, bench2));
        });

        /// <summary>What each kind does. An item that has an effect already keeps it.</summary>
        static void Effects()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(GameplayPrefabBuilder.DecoyPath) == null)
            {
                Debug.LogWarning("[DreamMovers] the cart and decoy prefabs are missing: run Dream Movers > Build Gameplay Prefabs first");
                return;
            }
            Effect("Padding", Get<DMPaddingEffect>(WorkshopData + "/DMEffect_Padding.asset"), DMEquipmentUse.UsedUp, "물건 하나를 감싼다. 금이 갈 충격을 세 번 막는다.");
            Effect("Socks", Get<DMSocksEffect>(WorkshopData + "/DMEffect_Socks.asset"), DMEquipmentUse.Stays, "발소리가 절반 거리까지만 들린다.");
            Effect("Flashlight", Get<DMLampEffect>(WorkshopData + "/DMEffect_Lamp.asset"), DMEquipmentUse.Stays, "어두운 방을 비춘다. 켜면 집사 눈에 더 잘 띈다.");
            Effect("Cart", Get<DMCartEffect>(WorkshopData + "/DMEffect_Cart.asset", c => Set(c, ("cartPrefab", Prefab(GameplayPrefabBuilder.CartPath)))),
                DMEquipmentUse.TakenHome, "여러 개를 싣고 민다. 덜 깨지지만 구르는 소리가 난다.");
            Effect("Needle", Get<DMNeedleEffect>(WorkshopData + "/DMEffect_Needle.asset"), DMEquipmentUse.UsedUp, "가까운 솜뭉치를 그 자리에서 살린다. 한 번 쓰면 없어진다.");
            Effect("Strap", Get<DMStrapEffect>(WorkshopData + "/DMEffect_Strap.asset"), DMEquipmentUse.TakenHome, "무거운 물건에 묶으면 필요한 사람이 한 명 줄어든다.");
            Effect("Decoy", Get<DMDecoyEffect>(WorkshopData + "/DMEffect_Decoy.asset", d => Set(d, ("decoyPrefab", Prefab(GameplayPrefabBuilder.DecoyPath)))),
                DMEquipmentUse.UsedUp, "던지면 10초 동안 소리를 내서 몬스터를 부른다.");
            WeaponItem("KnittingNeedle", "큰 뜨개바늘", "꺼내 들고 휘두른다. 가까이 가야 하지만 닳지 않는다.", 400, GameplayPrefabBuilder.KnittingNeedlePath);
            WeaponItem("LullabyBox", "자장가 태엽통", "꺼내 들고 겁먹은 물건을 달랜다.", 0, GameplayPrefabBuilder.LullabyBoxPath);
            WeaponItem("MapDevice", "지도 기계", "누르고 있는 동안 집의 지도를 펼친다. 물건과 친구가 어디 있는지 보인다. 별 모양일수록 귀한 물건이다.", 500, GameplayPrefabBuilder.MapDevicePath);
            MopItem();
            WeaponItem("Slingshot", "단추 새총", "꺼내 들고 쏜다. 멀리서 맞히지만, 단추는 꿈마다 정해진 개수를 모두 함께 쓴다.", 700, GameplayPrefabBuilder.SlingshotPath);
        }

        /// <summary>The free tools of the first dreams. Not for sale; the list is in the rules.</summary>
        static void WornSet(DMWorkshopRules rules)
        {
            if (rules.startEquipment.Count > 0 || AssetDatabase.LoadAssetAtPath<DMEquipmentData>($"{WorkshopData}/DMEquipment_OldNeedle.asset") != null)
            {
                return;
            }
            DMEquipmentCatalog catalog = Equipment();
            void Old(string file, string name, string description, DMEquipmentEffect effect)
            {
                DMEquipmentData item = Item(file, name, description, 0, 4);
                Effect(file, effect, DMEquipmentUse.TakenHome, description);
                item.forSale = false;
                EditorUtility.SetDirty(item);
                catalog.items.Add(item);
                rules.startEquipment.Add(new DMStartEquipment { item = item, count = 1 });
            }
            Old("OldNeedle", "낡은 뜨개바늘", "끝이 무뎌진 바늘. 꺼내 들고 휘두른다.", AssetDatabase.LoadAssetAtPath<DMEquipmentEffect>($"{WorkshopData}/DMEffect_KnittingNeedle.asset"));
            Old("OldSlingshot", "낡은 새총", "고무줄이 늘어난 새총. 꺼내 들고 쏜다.", AssetDatabase.LoadAssetAtPath<DMEquipmentEffect>($"{WorkshopData}/DMEffect_Slingshot.asset"));
            Old("OldMop", "낡은 대걸레", "꿈에서 내 앞에 세워 놓고, 잡아서 얼룩을 닦는다.",
                Get<DMMopEffect>($"{WorkshopData}/DMEffect_Mop.asset", m => Set(m, ("mopPrefab", Prefab(GameplayPrefabBuilder.OldMopPath)))));
            EditorUtility.SetDirty(catalog);
            EditorUtility.SetDirty(rules);
        }

        public static DMEquipmentData EquipmentOf(string file) => AssetDatabase.LoadAssetAtPath<DMEquipmentData>($"{WorkshopData}/DMEquipment_{file}.asset");

        /// <summary>The mop of a dream with stains, once somebody took it home. Not for sale.</summary>
        static void MopItem()
        {
            if (EquipmentOf("Mop") != null)
            {
                return;
            }
            const string description = "꿈에서 내 앞에 세워 놓고, 잡아서 얼룩을 닦는다.";
            DMEquipmentData item = Item("Mop", "대걸레", description, 0, 4);
            item.forSale = false;
            Effect("Mop", Get<DMMopEffect>($"{WorkshopData}/DMEffect_FoundMop.asset", m => Set(m, ("mopPrefab", Prefab(GameplayPrefabBuilder.MopPath)))), DMEquipmentUse.TakenHome, description);
            DMEquipmentCatalog catalog = Equipment();
            catalog.items.Add(item);
            EditorUtility.SetDirty(item);
            EditorUtility.SetDirty(catalog);
        }

        /// <summary>A tool for the hand on the shelf, for sale when it has a price. It joins the catalog when it is first made; taken off by hand later, it stays off.</summary>
        static void WeaponItem(string file, string name, string description, int price, string prefab)
        {
            if (AssetDatabase.LoadAssetAtPath<DMEquipmentData>($"{WorkshopData}/DMEquipment_{file}.asset") != null)
            {
                return;
            }
            DMEquipmentData item = Item(file, name, description, price, 4);
            Effect(file, Get<DMWeaponEffect>($"{WorkshopData}/DMEffect_{file}.asset", e => Set(e, ("weaponPrefab", Prefab(prefab)))), DMEquipmentUse.TakenHome, description);
            item.forSale = price > 0;
            EditorUtility.SetDirty(item);
            DMEquipmentCatalog catalog = Equipment();
            catalog.items.Add(item);
            EditorUtility.SetDirty(catalog);
        }

        static NetworkObject Prefab(string path) => AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<NetworkObject>();

        static void Effect(string file, DMEquipmentEffect effect, DMEquipmentUse afterUse, string description)
        {
            var item = AssetDatabase.LoadAssetAtPath<DMEquipmentData>($"{WorkshopData}/DMEquipment_{file}.asset");
            if (item == null || item.effect != null)
            {
                return;
            }
            item.effect = effect;
            item.afterUse = afterUse;
            item.description = description;
            EditorUtility.SetDirty(item);
        }

        static DMEquipmentData Item(string file, string name, string description, int price, int most, params DMQuestCondition[] conditions) =>
            Get<DMEquipmentData>($"{WorkshopData}/DMEquipment_{file}.asset", item =>
            {
                item.displayName = name;
                item.description = description;
                item.price = price;
                item.most = most;
                item.conditions.AddRange(conditions);
            });

        static DMQuestBoardSettings QuestBoard() => Get<DMQuestBoardSettings>(WorkshopData + "/DMQuestBoard_Default.asset", board =>
        {
            var facility = Get<DMFacilityCondition>(WorkshopData + "/DMCondition_Dispatch1.asset", c => Set(c, ("facility", Dispatch()), ("level", 1)));
            var facility2 = Get<DMFacilityCondition>(WorkshopData + "/DMCondition_Dispatch2.asset", c => Set(c, ("facility", Dispatch()), ("level", 2)));
            var reputation = Get<DMReputationCondition>(WorkshopData + "/DMCondition_Reputation20.asset", c => Set(c, ("reputation", 20)));
            var players = Get<DMPlayerCountCondition>(WorkshopData + "/DMCondition_Players2.asset", c => Set(c, ("atLeast", 2)));
            var quests = new List<Object>
            {
                Quest("QuietManor", "조용한 저택", "오래 잠든 저택. 서두르지 않아도 된다.", 1, 500, 10,
                    new Vector2Int(2, 2), new Vector2Int(1, 1), 0.34f, new Vector2(0f, 20f), new Vector2Int(50, 65), Mix(2, 2, 2, 2, 0, purify: 0)),
                Quest("StainedManor", "얼룩진 저택", "나쁜 꿈이 바닥에 스며들었다. 물건도 나르고 얼룩도 닦아야 한다.", 2, 900, 12,
                    new Vector2Int(1, 2), new Vector2Int(1, 1), 0.34f, new Vector2(0f, 20f), new Vector2Int(75, 95), Mix(2, 3, 2, 3, 1, always: "clean")),
                Quest("ShallowSleep", "얕은 잠 저택", "얕은 잠 속의 저택. 몬스터를 물리쳐야 돌아올 수 있다.", 3, 1500, 15,
                    new Vector2Int(2, 2), new Vector2Int(1, 2), 0.34f, new Vector2(0f, 20f), new Vector2Int(40, 55), Mix(2, 3, 1, 1, 3, always: "defeat"), reputation),
                Quest("HeavyManor", "큰 물건 저택", "혼자서는 들 수 없는 것이 많다. 둘 이상이 필요하다.", 3, 1800, 15,
                    new Vector2Int(2, 2), new Vector2Int(1, 1), 0.34f, new Vector2(20f, 40f), new Vector2Int(40, 55), Mix(2, 3, 3, 1, 1, always: "carry"), players),
                Quest("DeepManor", "깊은 저택", "더 깊은 곳의 저택. 가져와야 할 것이 많다.", 4, 2500, 20,
                    new Vector2Int(3, 3), new Vector2Int(1, 2), 0.34f, new Vector2(0f, 20f), new Vector2Int(60, 75), Mix(2, 4, 2, 1, 2, 1, 2, purify: 2, mostThings: 2), facility),
                Quest("DeepestManor", "가장 깊은 저택", "가장 깊은 잠. 할 일이 많고 위험하다.", 5, 4000, 30,
                    new Vector2Int(3, 3), new Vector2Int(1, 2), 0.5f, new Vector2(0f, 20f), new Vector2Int(70, 85), Mix(3, 4, 2, 2, 2, 2, 2, purify: 2, things: 2, mostThings: 2), facility2, reputation),
            };
            Set(board, ("quests", quests));
        });

        static DMQuestData Quest(string file, string name, string description, int difficulty, int reward, int reputation,
            Vector2Int carryKinds, Vector2Int carryPieces, float perExtraPlayer, Vector2 carryKg, Vector2Int cleanPercent, TaskMix mix, params DMQuestCondition[] conditions) =>
            Get<DMQuestData>($"{WorkshopData}/DMQuest_{file}.asset", quest =>
        {
            quest.displayName = name;
            quest.description = description;
            quest.difficulty = difficulty;
            quest.reward = reward;
            quest.reputationOnSuccess = reputation;
            quest.valuables = ChapterOne();
            // The first one anybody plays is an ordinary dream.
            quest.weather = file != "QuietManor";
            quest.conditions.AddRange(conditions);
            Set(quest, ("objectives.carry.kinds", carryKinds), ("objectives.carry.pieces", carryPieces), ("objectives.carry.piecesPerExtraPlayer", perExtraPlayer),
                ("objectives.carry.massKg", carryKg), ("objectives.clean.percent", cleanPercent), ("objectives.kindCount", mix.Kinds),
                ("objectives.carry.weight", mix.Carry), ("objectives.clean.weight", mix.Clean), ("objectives.defeat.weight", mix.Defeat),
                ("objectives.defeat.monsters", mix.Monsters), ("objectives.purify.weight", mix.Purify), ("objectives.purify.things", mix.Things));
            if (mix.Always != null)
            {
                Set(quest, ($"objectives.{mix.Always}.always", true));
            }
        });

        /// <summary>How a quest leans: how many kinds of task, the weight of each, and the one that is always there.</summary>
        struct TaskMix
        {
            public Vector2Int Kinds;
            public int Carry;
            public int Clean;
            public int Defeat;
            public Vector2Int Monsters;
            public int Purify;
            public Vector2Int Things;
            public string Always;
        }

        static TaskMix Mix(int fewest, int most, int carry, int clean, int defeat, int monsters = 1, int mostMonsters = 1, string always = null, int purify = 1, int things = 1, int mostThings = 1) => new TaskMix
        {
            Kinds = new Vector2Int(fewest, most), Carry = carry, Clean = clean, Defeat = defeat, Monsters = new Vector2Int(monsters, mostMonsters), Always = always,
            Purify = purify, Things = new Vector2Int(things, mostThings)
        };

        static void Set(ScriptableObject target, params (string Field, object Value)[] values)
        {
            var serialized = new SerializedObject(target);
            foreach ((string field, object value) in values)
            {
                SerializedProperty property = serialized.FindProperty(field);
                switch (value)
                {
                    case int number: property.intValue = number; break;
                    case float number: property.floatValue = number; break;
                    case Vector2 pair: property.vector2Value = pair; break;
                    case Vector2Int range: property.vector2IntValue = range; break;
                    case bool flag: property.boolValue = flag; break;
                    case Object asset: property.objectReferenceValue = asset; break;
                    case List<Object> assets:
                        property.arraySize = assets.Count;
                        for (int i = 0; i < assets.Count; ++i)
                        {
                            property.GetArrayElementAtIndex(i).objectReferenceValue = assets[i];
                        }
                        break;
                }
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Shards differ in color, so their material must read the particle's color.</summary>
        public static Material ShardMaterial() => PieceMaterial("M_Shard", "Universal Render Pipeline/Particles/Simple Lit");
        public static Material SparkMaterial() => PieceMaterial("M_Spark", "Universal Render Pipeline/Particles/Unlit");

        static Material PieceMaterial(string name, string shader)
        {
            string path = $"{ProjectFolders.Root}/Art/VFX/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find(shader)) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            return material;
        }

        internal static T Get<T>(string path, System.Action<T> fill = null) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
            {
                return asset;
            }
            string folder = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(folder))
            {
                AssetDatabase.CreateFolder(System.IO.Path.GetDirectoryName(folder).Replace('\\', '/'), System.IO.Path.GetFileName(folder));
            }
            asset = ScriptableObject.CreateInstance<T>();
            fill?.Invoke(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        /// <summary>Chapter one's antiques (GDD), each placed once on a generated map. Same set and numbers as UE5, in m.</summary>
        public static DMValuableSet ChapterOne()
        {
            const string setPath = Valuables + "/DMValuableSet_ChapterOne.asset";
            var existing = AssetDatabase.LoadAssetAtPath<DMValuableSet>(setPath);
            if (existing != null)
            {
                return existing;
            }

            // UE sizes and speeds were in cm and cm/s.
            DMValuableData Item(string file, string name, DMShape shape, Vector3 sizeCm, float mass, float crackCmPerS, int value, Color tint, float rough = 0.6f, float metal = 0f, string home = "") =>
                Get<DMValuableData>($"{Valuables}/DMValuable_{file}.asset", data =>
                {
                    data.displayName = name;
                    data.shape = shape;
                    // UE (depth X, width Y, height Z) to Unity (width X, height Y, depth Z).
                    data.size = new Vector3(sizeCm.y, sizeCm.z, sizeCm.x) * 0.01f;
                    data.massKg = mass;
                    data.crackSpeed = crackCmPerS * 0.01f;
                    data.value = value;
                    data.tint = tint;
                    data.roughness = rough;
                    data.metallic = metal;
                    data.homeRoom = home;
                });

            Color gold = new Color(0.95f, 0.75f, 0.3f);
            Color glass = new Color(0.7f, 0.85f, 1f);
            Color red = new Color(0.8f, 0.1f, 0.12f);
            Color wood = new Color(0.45f, 0.28f, 0.15f);
            Color brass = new Color(0.75f, 0.55f, 0.25f);

            var items = new List<DMValuableData>
            {
                // Small (S): one hand, light, mostly fragile
                Item("CrystalCoupe", "크리스탈 쿠페 잔", DMShape.Sphere, new Vector3(25f, 25f, 25f), 0.5f, 220f, 1200, glass, 0.05f, home: "GlassGallery"),
                Item("PorcelainTeacup", "도자기 찻잔", DMShape.Cube, new Vector3(22f, 22f, 15f), 0.6f, 260f, 600, new Color(0.95f, 0.85f, 0.9f), home: "TeacupParlor"),
                Item("RabbitKey", "토끼 머리 열쇠", DMShape.Cube, new Vector3(10f, 35f, 8f), 0.4f, 600f, 800, new Color(0.8f, 0.8f, 0.85f), home: "ClockStudy"),
                Item("PocketWatch", "회중시계", DMShape.Cylinder, new Vector3(18f, 18f, 6f), 0.5f, 380f, 700, brass, 0.25f, 1f, home: "ClockStudy"),
                Item("PerfumeBottle", "향수병", DMShape.Cylinder, new Vector3(14f, 14f, 25f), 0.4f, 200f, 900, new Color(1f, 0.6f, 0.75f), 0.05f, home: "GlassGallery"),
                Item("GildedEgg", "금박 달걀", DMShape.Sphere, new Vector3(20f, 20f, 26f), 0.8f, 350f, 1500, gold, 0.2f, 1f, home: "GlassGallery"),
                // Medium (M): one player, heavy-ish
                Item("OilLamp", "황동 오일 램프", DMShape.Cylinder, new Vector3(35f, 35f, 70f), 6f, 330f, 1400, brass, 0.25f, 1f, home: "Chapel"),
                Item("HeartReliquary", "붉은 하트 성물함", DMShape.Sphere, new Vector3(50f, 45f, 55f), 8f, 300f, 2500, red, 0.08f, home: "Chapel"),
                Item("GlassLantern", "유리 랜턴", DMShape.Cube, new Vector3(40f, 40f, 70f), 7f, 300f, 1800, glass, 0.05f, home: "GlassGallery"),
                Item("PorcelainClown", "도자기 광대 인형", DMShape.Cube, new Vector3(35f, 30f, 50f), 5f, 280f, 1100, new Color(0.95f, 0.9f, 0.7f), home: "TeacupParlor"),
                Item("StarGlobe", "별자리 지구본", DMShape.Sphere, new Vector3(55f, 55f, 55f), 9f, 450f, 1000, new Color(0.25f, 0.35f, 0.6f), home: "ClockStudy"),
                // Large (L): two players
                Item("CarouselHorse", "회전목마 말", DMShape.Cube, new Vector3(120f, 40f, 90f), 32f, 400f, 3500, new Color(0.95f, 0.9f, 0.95f)),
                Item("LargeMusicBox", "대형 오르골", DMShape.Cube, new Vector3(100f, 70f, 60f), 35f, 300f, 4000, wood),
                Item("Gramophone", "축음기", DMShape.Cylinder, new Vector3(80f, 80f, 90f), 30f, 400f, 3000, new Color(0.5f, 0.35f, 0.2f)),
                Item("GildedPainting", "금박 액자 그림", DMShape.Cube, new Vector3(10f, 140f, 110f), 25f, 380f, 2800, gold, 0.3f, 1f, home: "Chapel"),
            };
            return Get<DMValuableSet>(setPath, set =>
            {
                var serialized = new SerializedObject(set);
                SerializedProperty list = serialized.FindProperty("items");
                list.arraySize = items.Count;
                for (int i = 0; i < items.Count; ++i)
                {
                    list.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
                }
                serialized.ApplyModifiedPropertiesWithoutUndo();
            });
        }
    }
}
