using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Part: put beside a <see cref="DMInteractable"/> and it is the way into the dream: the host leaves here with everyone for the
    /// quest chosen on the board (<see cref="DMQuestChoice"/>), and here they stay after all while the seconds run
    /// (<see cref="DMDeparture"/>). The sign, if it has one, tells everybody where it leads.
    /// </summary>
    [RequireComponent(typeof(DMInteractable))]
    public class DMDreamGate : MonoBehaviour, IDMPromptSource
    {
        [Tooltip("고른 의뢰의 이름이 나오는 글. 비워도 된다.")]
        [SerializeField] TextMesh sign;
        [Tooltip("아직 고르지 않았을 때 그 글.")]
        [SerializeField, TextArea] string nothingChosen = "의뢰 게시판에서\n갈 곳을 고르세요";

        DMInteractable interactable;
        DMQuestData shown;
        bool filled;

        public DMInteractable Interactable => interactable;

        static DMQuestData Quest => DMQuestChoice.Instance != null ? DMQuestChoice.Instance.Quest : null;

        static bool IsHost => DMWorkshop.Instance != null && DMWorkshop.Instance.IsServer;

        public string Prompt
        {
            get
            {
                DMQuestData quest = Quest;
                if (quest == null)
                {
                    return DMText.Of("출발하기 (먼저 의뢰 게시판에서 고르기)");
                }
                string name = DMText.Of(quest.displayName);
                if (!IsHost)
                {
                    return DMText.With($"{name} (방장이 여기서 출발한다)");
                }
                return DMDeparture.Instance != null && DMDeparture.Instance.IsCounting ? DMText.Of("출발 취소") : DMText.With($"출발하기 · {name}");
            }
        }

        void Awake() => interactable = GetComponent<DMInteractable>();

        void OnEnable() => interactable.WasUsed += Use;

        void OnDisable() => interactable.WasUsed -= Use;

        void Use()
        {
            DMDeparture departure = DMDeparture.Instance;
            if (Quest == null)
            {
                DMHud.ShowMessage(DMText.Of("먼저 의뢰 게시판에서 갈 곳을 골라야 한다"));
            }
            else if (!IsHost)
            {
                DMHud.ShowMessage(DMText.Of("방장이 여기서 출발시킨다"));
            }
            else if (departure.IsCounting)
            {
                departure.Cancel();
            }
            else if (!departure.Begin(DMQuestChoice.Instance.Place))
            {
                DMHud.ShowMessage(DMText.Of("아직 출발할 수 없다"));
            }
        }

        void Update()
        {
            DMQuestData quest = Quest;
            if (sign == null || (filled && quest == shown))
            {
                return;
            }
            filled = true;
            shown = quest;
            sign.text = DMText.Of(quest != null ? quest.displayName : nothingChosen);
        }
    }
}
