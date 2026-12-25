using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers.Editor
{
    /// <summary>
    /// The screens' styles: text sizes must be the --dm-size-… variables, or the text size option would not reach them, and
    /// none may be too small to read. Times must be the --dm-time-… variables, or "reduce motion" would not reach them.
    /// </summary>
    static class StyleCheck
    {
        const string UiFolder = ProjectFolders.Root + "/Art/UI";

        static readonly Regex FixedText = new Regex(@"font-size:\s*[\d.]+", RegexOptions.Compiled);
        /// <summary>A color outside a variable ("--name: rgb(…)"); fully clear is no color.</summary>
        static readonly Regex FixedColor = new Regex(@"^(?!\s*--).*rgba?\((?!0, 0, 0, 0\))|^(?!\s*--).*:\s*#[0-9a-fA-F]{3}", RegexOptions.Compiled);
        /// <summary>A time outside a variable; "0s" (at once) needs none.</summary>
        static readonly Regex FixedTime = new Regex(@"transition(-duration|-delay)?:[^;]*(?<![\w.])(?!0m?s)[\d.]+m?s\b", RegexOptions.Compiled);
        static readonly Regex Used = new Regex(@"var\((--dm-size-[\w-]+)\)", RegexOptions.Compiled);
        static readonly Regex TextVariable = new Regex(@"font-size:\s*var\((--dm-size-[\w-]+)\)", RegexOptions.Compiled);

        public static void Run(ProjectCheckReport report)
        {
            Dictionary<string, int> sizes = SizeStepsBuilder.Sizes();
            if (!SizeStepsBuilder.IsUpToDate())
            {
                report.Fail("UI_Sizes.uss를 바꿨는데 단계가 예전 것이에요. 메뉴 Dream Movers > 글자 크기 단계 다시 만들기를 눌러 주세요", AssetDatabase.LoadAssetAtPath<Object>(SizeStepsBuilder.SizesPath));
            }
            float smallest = DMScreenSettings.Current.smallestText;
            var files = Directory.GetFiles(UiFolder, "*.*", SearchOption.AllDirectories).Where(f => f.EndsWith(".uss") || f.EndsWith(".uxml")).Select(f => f.Replace('\\', '/'));
            foreach (string path in files)
            {
                string[] lines = File.ReadAllLines(path);
                var asset = AssetDatabase.LoadAssetAtPath<Object>(path);
                if (path.EndsWith(".uxml"))
                {
                    // Unity only logs it while importing, and the screen is simply empty in the game.
                    try
                    {
                        System.Xml.Linq.XDocument.Load(path);
                    }
                    catch (System.Xml.XmlException e)
                    {
                        report.Fail($"{Path.GetFileName(path)}를 읽을 수 없어서 화면이 비어요: {e.Message}", asset);
                    }
                }
                for (int i = 0; i < lines.Length; i++)
                {
                    string at = $"{Path.GetFileName(path)} {i + 1}번째 줄";
                    if (FixedText.IsMatch(lines[i]))
                    {
                        report.Fail($"{at}: 글자 크기를 숫자로 적었어요. var(--dm-size-…)를 써야 설정의 글자 크기를 따라가요", asset);
                    }
                    // A line of its own may set a variable for one place (".dm-contrast .dm-stitch { --dm-stitch-color: … }").
                    if (FixedColor.IsMatch(lines[i]) && !lines[i].Contains("{ --"))
                    {
                        report.Fail($"{at}: 색을 숫자로 적었어요. UI_Palette.uss의 이름을 써야 한 곳에서 바꾸고 고대비도 따라가요", asset);
                    }
                    if (FixedTime.IsMatch(lines[i]))
                    {
                        report.Fail($"{at}: 움직이는 시간을 숫자로 적었어요. UI_Motion.uss의 var(--dm-time-…)를 써야 한 곳에서 바꾸고 움직임 줄이기도 따라가요", asset);
                    }
                    foreach (Match match in Used.Matches(lines[i]))
                    {
                        if (!sizes.ContainsKey(match.Groups[1].Value))
                        {
                            report.Fail($"{at}: {match.Groups[1].Value}가 UI_Sizes.uss에 없어요", asset);
                        }
                    }
                    foreach (Match match in TextVariable.Matches(lines[i]))
                    {
                        if (sizes.TryGetValue(match.Groups[1].Value, out int size) && size < smallest)
                        {
                            report.Fail($"{at}: 글자가 {size}px이에요 ({smallest:0}px보다 작으면 읽기 어려워요)", asset);
                        }
                    }
                }
            }
            foreach (PanelSettings panel in AssetDatabase.FindAssets("t:PanelSettings", new[] { ProjectFolders.Root }).Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<PanelSettings>))
            {
                if (!Mathf.Approximately(panel.scale, 1f))
                {
                    report.Fail($"{panel.name}: Scale이 {panel.scale}이에요. 1이어야 해요 (게임이 설정의 화면 크기로 바꿔요)", panel);
                }
            }
        }
    }
}
