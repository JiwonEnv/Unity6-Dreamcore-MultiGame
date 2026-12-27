using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>What <see cref="DMPrompts"/> tells about monsters: a mark over the head, the horse's bells, a hand reaching out.</summary>
    public class DMMonsterCues
    {
        readonly DMPrompts prompts;
        readonly VisualElement layer;
        readonly DMNoticeRing ring;
        readonly float jingleDistance;
        readonly List<DMMonsterMark> marks = new List<DMMonsterMark>();

        /// <param name="layer">The marks are put here.</param>
        /// <param name="jingleDistance">The bells are told of within this distance (m).</param>
        /// <param name="ring">Which of them notice this player.</param>
        public DMMonsterCues(DMPrompts prompts, VisualElement layer, DMNoticeRing ring, float jingleDistance)
        {
            this.prompts = prompts;
            this.layer = layer;
            this.ring = ring;
            this.jingleDistance = jingleDistance;
        }

        public void Fill(Camera view)
        {
            int used = 0;
            ring.Begin();
            bool showsNotice = DMSettings.Current.noticeRing && DMDoll.Local != null && !DMDoll.Local.IsHiding && !DMResultView.IsShowing;
            bool jingles = false;
            bool charging = false;
            bool grabbing = false;
            foreach (DMMonster monster in DMMonster.All)
            {
                if (monster.Health != null && monster.Health.IsDefeated)
                {
                    continue;
                }
                // Reaching for this player's doll: the moment to get away.
                grabbing |= NetworkManager.Singleton != null && monster.IsReachingFor(NetworkManager.Singleton.LocalClientId);
                if (showsNotice)
                {
                    ring.Point(view.transform, monster.transform.position, monster.NoticeOf(DMDoll.Local.OwnerClientId));
                }
                if (used == marks.Count)
                {
                    marks.Add(new DMMonsterMark());
                    layer.Add(marks[used]);
                }
                marks[used++].Show(monster, view);
                // Its bells ring while it moves (charging, searching, walking back), not while it stands listening.
                if (monster is DMBellHorse && monster.State != DMMonsterState.Idle && monster.State != DMMonsterState.Alert
                    && Vector3.Distance(view.transform.position, monster.transform.position) < jingleDistance)
                {
                    jingles = true;
                    charging |= monster.State == DMMonsterState.Charge;
                }
            }
            for (int i = used; i < marks.Count; i++)
            {
                marks[i].style.display = DisplayStyle.None;
            }
            // Under the result its own words stand there.
            if (jingles && !DMResultView.IsShowing)
            {
                prompts.Line("nearby").Say(charging ? DMText.Of("딸랑딸랑딸랑! 종소리가 달려온다") : DMText.Of("딸랑… 딸랑…"), charging ? DMPromptTone.Warn : DMPromptTone.Plain);
            }
            if (grabbing)
            {
                prompts.Line("danger").Say(DMText.Of("손이 뻗어 온다! 피해!"), DMPromptTone.Warn);
            }
        }
    }
}
