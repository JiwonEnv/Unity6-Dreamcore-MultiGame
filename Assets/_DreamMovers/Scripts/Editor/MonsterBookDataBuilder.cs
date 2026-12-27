using UnityEngine;

namespace DreamMovers.Editor
{
    /// <summary>
    /// The first pages of the monster notebook (Data/MonsterBook, Resources/DMMonsterPages). They say what the monsters do now:
    /// when one learns something new, its page has to be written on by hand. An asset that exists is never touched.
    /// </summary>
    public static class MonsterBookDataBuilder
    {
        const string Folder = GameDataBuilder.Folder + "/MonsterBook";

        public static DMMonsterPages Pages(GameObject butler, GameObject bellHorse) =>
            GameDataBuilder.Get<DMMonsterPages>(ProjectFolders.Root + "/Resources/" + DMMonsterPages.ResourceName + ".asset", book =>
            {
                book.pages.Add(Page("CandleButler", butler, page =>
                {
                    page.kind = "눈으로 찾는다";
                    page.notices.Add("가까이는 옆까지 넓게, 멀리는 앞만 좁게 본다. 등 뒤는 못 본다.");
                    page.notices.Add("밝은 곳에 있거나, 달리거나, 큰 물건을 들면 빨리 들킨다. 어두운 곳에서 웅크리면 늦게 들킨다.");
                    page.notices.Add("소리는 듣지 못한다.");
                    page.abilities.Add("이상하면 멈춰서 바라보다가 확인하러 온다. 같은 곳에서 또 보이면 금방 들킨다.");
                    page.abilities.Add("물건이 옮겨져 있으면 와서 둘레를 살핀다. 누가 옮겼는지는 모른다.");
                    page.abilities.Add("찾으면 손에 든 종을 울려 종 달린 말을 부르고 쫓아온다.");
                    page.abilities.Add("서랍장에 숨는 모습을 봤으면 와서 문을 연다.");
                    page.abilities.Add("멀리서 누군가의 목소리를 흉내 낸다. 솜에 눌린 듯 먹먹하고, 때에 맞지 않는 말을 한다.");
                    page.answers.Add("벽과 가구 뒤로 다니고, 등 뒤로 돌아간다.");
                    page.answers.Add("숨으려면 눈에서 벗어난 다음에 숨는다.");
                    page.answers.Add("일부러 물건을 옮겨 놓아 그쪽으로 꾀어낸다.");
                    page.answers.Add("종을 들어 올릴 때 맞히면 종이 울리지 않는다.");
                    page.answers.Add("손을 뻗을 때 얼른 물러나면 잡히지 않는다.");
                    page.answers.Add("먹먹한 목소리가 들리면 이름 옆에 말하는 표시가 있는지 본다.");
                }));
                book.pages.Add(Page("BellHorse", bellHorse, page =>
                {
                    page.kind = "귀로 찾는다";
                    page.notices.Add("눈이 없다. 소리만 듣고 온다.");
                    page.notices.Add("발소리나 살짝 부딪힌 소리에는 고개를 돌린다. 곧 또 들리면 달려온다.");
                    page.notices.Add("달리는 소리, 서랍장 문소리, 깨지는 소리에는 바로 달려온다. 벽 너머에서 나면 덜 들린다.");
                    page.abilities.Add("소리가 난 곳으로 세게 달려든다. 그 전에 잠깐 멈춰 서서 종을 요란하게 울린다.");
                    page.abilities.Add("집사의 종소리는 아주 멀리서도 듣고 온다.");
                    page.abilities.Add("달린 다음에는 숨이 차서 잠깐 아무도 잡지 못한다.");
                    page.abilities.Add("소리가 난 곳에 아무도 없으면 그 둘레를 두어 군데 더 찾아본다.");
                    page.answers.Add("웅크려 걸으면 발소리가 나지 않는다.");
                    page.answers.Add("종이 요란하게 울리면 그 자리를 떠난다. 소리가 난 곳으로 올 뿐이다.");
                    page.answers.Add("물건을 멀리 던져 다른 곳으로 꾀어낸다.");
                    page.answers.Add("소리를 냈으면 멀리 비켜서 말이 제자리로 돌아갈 때까지 조용히 있는다.");
                    page.answers.Add("숨이 찬 동안 지나가거나 맞힌다.");
                }));
            });

        static DMMonsterPage Page(string file, GameObject prefab, System.Action<DMMonsterPage> write) =>
            GameDataBuilder.Get<DMMonsterPage>($"{Folder}/DMMonsterPage_{file}.asset", page =>
            {
                page.monster = prefab.GetComponent<DMMonster>();
                write(page);
            });
    }
}
