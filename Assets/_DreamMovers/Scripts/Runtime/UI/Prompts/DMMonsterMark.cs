using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// Over one monster's head: "?" while it is noticing someone, "?!" when it is nearly sure or searching, "!" once it has;
    /// and what is left of it for a few seconds after a blow. It pops when it turns to something worse.
    /// </summary>
    public class DMMonsterMark : VisualElement
    {
        const float HealthSeconds = 3f;
        const float LeastSuspicion = 0.05f;
        /// <summary>Close up the head is behind the task list and the news: then it stands right under the crosshair.</summary>
        const float HighestPart = 0.46f;
        const float CloseUpPart = 0.54f;

        readonly Label sign = new Label();
        readonly Label health = new Label();
        int shownHealth = -1;

        public DMMonsterMark()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("mark");
            foreach (Label label in new[] { sign, health })
            {
                label.pickingMode = PickingMode.Ignore;
                Add(label);
            }
            sign.AddToClassList("mark-sign");
            health.AddToClassList("mark-health");
        }

        public void Show(DMMonster monster, Camera view)
        {
            Vector3 head = monster.transform.position + Vector3.up * (monster.Height + 0.5f);
            bool ahead = view.transform.InverseTransformPoint(head).z > 0.05f && panel != null;
            bool noticed = ahead && ShowSign(monster);
            bool hurt = ahead && ShowHealth(monster.Health);
            sign.style.display = noticed ? DisplayStyle.Flex : DisplayStyle.None;
            health.style.display = hurt ? DisplayStyle.Flex : DisplayStyle.None;
            style.display = noticed || hurt ? DisplayStyle.Flex : DisplayStyle.None;
            if (!noticed && !hurt)
            {
                return;
            }
            Vector2 at = RuntimePanelUtils.CameraTransformWorldToPanel(panel, head, view);
            float height = panel.visualTree.layout.height;
            if (hurt && at.y < height * HighestPart)
            {
                at.y = height * CloseUpPart;
            }
            style.translate = new Translate(at.x, at.y);
        }

        bool ShowSign(DMMonster monster)
        {
            DMMonsterState state = monster.State;
            bool chasing = state == DMMonsterState.Chase;
            bool wary = state == DMMonsterState.Wary || state == DMMonsterState.Search;
            bool uneasy = wary || state == DMMonsterState.Suspicious;
            // Only the butler notices bit by bit.
            float suspicion = monster is DMButler butler ? butler.Suspicion : 0f;
            if (monster is not DMButler || (!chasing && !uneasy && suspicion < LeastSuspicion))
            {
                return false;
            }
            string now = chasing ? "!" : wary ? "?!" : "?";
            if (sign.text != now)
            {
                sign.text = now;
                DMMotion.Pop(sign);
            }
            EnableInClassList("mark--uneasy", wary);
            EnableInClassList("mark--alarm", chasing);
            sign.style.opacity = uneasy || chasing ? 1f : Mathf.Lerp(0.35f, 0.8f, suspicion / 0.25f);
            return true;
        }

        bool ShowHealth(DMMonsterHealth of)
        {
            float since = of != null ? Time.time - of.LastHurt : HealthSeconds;
            if (since >= HealthSeconds)
            {
                return false;
            }
            int now = of.Left * 100 + of.Max;
            if (now != shownHealth)
            {
                shownHealth = now;
                health.text = new string('●', of.Left) + new string('○', of.Max - of.Left);
                DMMotion.Pop(health);
            }
            EnableInClassList("mark--good", of.IsStaggered);
            health.style.opacity = Mathf.Clamp01((HealthSeconds - since) * 2f);
            return true;
        }
    }
}
