using UnityEngine;

namespace DreamMovers.Editor
{
    /// <summary>
    /// Stand-in titles for the result screen (Data/Titles): the words are not decided yet, change them in the assets. As with
    /// the other data, an asset that exists is never touched.
    /// </summary>
    public static class TitleDataBuilder
    {
        const string Folder = GameDataBuilder.Folder + "/Titles";

        public static DMTitleSet Set() => GameDataBuilder.Get<DMTitleSet>(Folder + "/DMTitleSet_Default.asset", set =>
        {
            set.titles.AddRange(new[]
            {
                Title("Revived", "가장 많이 구해 준 인형", "친구를 {0}번 일으켰다", DMDeed.Revived),
                Title("Broke", "가장 많이 깨뜨린 인형", "골동품 {0}개를 깨뜨렸다", DMDeed.Broke),
                Title("Soothed", "가장 많이 달랜 인형", "겁먹은 물건 {0}개를 달랬다", DMDeed.Soothed),
                Title("Hit", "가장 용감한 인형", "몬스터를 {0}번 맞혔다", DMDeed.Hit, 2),
                Title("Cleaned", "가장 깨끗이 닦은 인형", "얼룩 {0}개를 지웠다", DMDeed.Cleaned, 2),
                Title("Delivered", "가장 많이 나른 인형", "오르골에 {0}개를 올렸다", DMDeed.Delivered),
                Title("Caught", "가장 많이 잡힌 인형", "솜이 {0}번 터졌다", DMDeed.Caught),
                Title("Emoted", "가장 신난 인형", "몸짓을 {0}번 했다", DMDeed.Emoted, 5),
                Title("Hid", "가장 잘 숨은 인형", "{0}초 동안 숨어 있었다", DMDeed.Hid, 20),
                Title("Carried", "가장 힘쓴 인형", "골동품을 들고 {0}m를 걸었다", DMDeed.Carried, 30),
                Title("Walked", "가장 많이 돌아다닌 인형", "{0}m를 돌아다녔다", DMDeed.Walked, 150),
                Title("Spare1", "조용한 인형", "말없이 곁에 있었다", DMDeed.None),
                Title("Spare2", "꿈구경 온 인형", "저택이 마음에 들었다", DMDeed.None),
                Title("Spare3", "수수께끼 인형", "무엇을 했는지 아무도 모른다", DMDeed.None),
                Title("Spare4", "솜이 푹신한 인형", "그것만으로도 충분하다", DMDeed.None),
            });
        });

        static DMTitle Title(string file, string displayName, string note, DMDeed deed, int least = 1) =>
            GameDataBuilder.Get<DMTitle>($"{Folder}/DMTitle_{file}.asset", title =>
            {
                title.displayName = displayName;
                title.note = note;
                title.deed = deed;
                title.least = least;
            });
    }
}
