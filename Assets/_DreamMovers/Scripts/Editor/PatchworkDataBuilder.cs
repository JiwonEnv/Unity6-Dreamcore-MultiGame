using System.Linq;
using UnityEditor;
using UnityEngine;

namespace DreamMovers.Editor
{
    /// <summary>First versions of the quilt's numbers and of the patch each quest leaves (Data/Patchwork). What already exists is never touched.</summary>
    static class PatchworkDataBuilder
    {
        const string Data = GameDataBuilder.Folder + "/Patchwork";

        public static DMPatchworkSettings Settings(DMWorkshopRules rules) => GameDataBuilder.Get<DMPatchworkSettings>(Data + "/DMPatchwork_Default.asset", settings =>
        {
            settings.plain = Motif("Star", new Color(0.36f, 0.4f, 0.62f), new Color(0.98f, 0.86f, 0.5f), new Color(1f, 0.96f, 0.84f),
                ".....#.....",
                ".....#.....",
                "....#o#....",
                "....#o#....",
                "####ooo####",
                ".##ooooo##.",
                "...#ooo#...",
                "...#ooo#...",
                "..##o#o##..",
                "..##...##..",
                ".#.......#.");
            Give(rules, "QuietManor", Motif("Moon", new Color(0.3f, 0.33f, 0.52f), new Color(0.98f, 0.88f, 0.58f), new Color(0.85f, 0.88f, 1f),
                "...####....",
                "..####...o.",
                ".####......",
                ".###.......",
                "####....o..",
                "####.......",
                "####.......",
                ".###......#",
                ".#####..##.",
                "..#######..",
                "...#####..."));
            Give(rules, "StainedManor", Motif("Drop", new Color(0.9f, 0.84f, 0.76f), new Color(0.45f, 0.3f, 0.58f), new Color(0.72f, 0.58f, 0.85f),
                ".....#.....",
                ".....#.....",
                "....###....",
                "....###....",
                "...#####...",
                "..#######..",
                "..#o#####..",
                ".##o######.",
                ".##oo#####.",
                "..##oo###..",
                "...#####..."));
            Give(rules, "ShallowSleep", Motif("Button", new Color(0.7f, 0.82f, 0.78f), new Color(0.8f, 0.36f, 0.4f), new Color(0.98f, 0.93f, 0.85f),
                "...#####...",
                "..#######..",
                ".#########.",
                "###oo#oo###",
                "###oo#oo###",
                "###########",
                "###oo#oo###",
                "###oo#oo###",
                ".#########.",
                "..#######..",
                "...#####..."));
            Give(rules, "HeavyManor", Motif("Vase", new Color(0.94f, 0.82f, 0.6f), new Color(0.32f, 0.5f, 0.68f), new Color(0.98f, 0.97f, 0.92f),
                "...#####...",
                "....###....",
                "....###....",
                "...#####...",
                "..#######..",
                ".#ooooooo#.",
                ".##o#o#o##.",
                ".#ooooooo#.",
                "..#######..",
                "...#####...",
                "..#######.."));
            Give(rules, "DeepManor", Motif("Key", new Color(0.42f, 0.28f, 0.4f), new Color(0.93f, 0.74f, 0.4f), new Color(0.98f, 0.9f, 0.7f),
                "...#####...",
                "..##...##..",
                "..#..o..#..",
                "..##...##..",
                "...#####...",
                ".....#.....",
                ".....#.....",
                ".....###...",
                ".....#.....",
                ".....####..",
                ".....#....."));
            Give(rules, "DeepestManor", Motif("Heart", new Color(0.22f, 0.18f, 0.3f), new Color(0.86f, 0.3f, 0.42f), new Color(1f, 0.78f, 0.8f),
                "...........",
                "..##...##..",
                ".####.####.",
                "##o########",
                "##o########",
                "###o#######",
                ".#########.",
                "..#######..",
                "...#####...",
                "....###....",
                ".....#....."));
            Seam(rules, "DMStrength_Calm", new Color(0.62f, 0.8f, 0.95f));
            Seam(rules, "DMStrength_Fierce", new Color(1f, 0.55f, 0.3f));
        });

        static DMPatchMotif Motif(string file, Color cloth, Color thread, Color second, params string[] rows) =>
            GameDataBuilder.Get<DMPatchMotif>($"{Data}/DMPatch_{file}.asset", motif =>
            {
                motif.cloth = cloth;
                motif.thread = thread;
                motif.secondThread = second;
                motif.picture = string.Join("\n", rows);
            });

        static void Give(DMWorkshopRules rules, string file, DMPatchMotif motif)
        {
            DMQuestData quest = rules.questBoard.Find("DMQuest_" + file);
            if (quest != null && quest.patch == null)
            {
                quest.patch = motif;
                EditorUtility.SetDirty(quest);
            }
        }

        static void Seam(DMWorkshopRules rules, string asset, Color thread)
        {
            DMDreamStrength strength = rules.strengths.strengths.FirstOrDefault(s => s != null && s.name == asset);
            if (strength != null)
            {
                strength.patchSeam = thread;
                EditorUtility.SetDirty(strength);
            }
        }
    }
}
