using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>A new cosmetic came into the collection: what it is and how, for a few seconds, one after another. Layout: UI_CollectionNote.uxml.</summary>
    [RequireComponent(typeof(UIDocument))]
    public class DMCollectionNote : MonoBehaviour
    {
        [Tooltip("장식품 하나가 화면에 떠 있는 시간 (초).")]
        [SerializeField, Min(1f)] float seconds = 4f;

        readonly Queue<(DMCosmetic Cosmetic, DMCosmeticWay Way)> waiting = new Queue<(DMCosmetic, DMCosmeticWay)>();
        VisualElement note;
        VisualElement photo;
        Label way;
        Label title;
        float until;

        public bool IsShowing => note != null && note.style.display == DisplayStyle.Flex;

        void OnEnable()
        {
            VisualElement root = DMScreenScale.Attach(GetComponent<UIDocument>());
            root.pickingMode = PickingMode.Ignore;
            note = root.Q("gained");
            photo = root.Q("gained-photo");
            way = root.Q<Label>("gained-way");
            title = root.Q<Label>("gained-name");
            note.style.display = DisplayStyle.None;
            DMCollection.Gained += OnGained;
        }

        void OnDisable() => DMCollection.Gained -= OnGained;

        /// <summary>Not behind the loading screen, where nobody would see it, nor over a window; the dealer's leaves room for it.</summary>
        static bool MustWait => DMOutGameUI.CoversScreen || (DMStationScreens.IsAnyOpen && !DMStationScreens.Instance.Merchant.IsOpen);

        void OnGained(DMCosmetic cosmetic, DMCosmeticWay how) => waiting.Enqueue((cosmetic, how));

        void Update()
        {
            if (Time.unscaledTime < until)
            {
                return;
            }
            if (waiting.Count == 0 || MustWait)
            {
                note.style.display = DisplayStyle.None;
                return;
            }
            (DMCosmetic cosmetic, DMCosmeticWay how) = waiting.Dequeue();
            until = Time.unscaledTime + seconds;
            note.style.display = DisplayStyle.Flex;
            title.text = cosmetic.displayName;
            way.text = how == DMCosmeticWay.Dream ? "꾸러미에서 나온 새 장식품" : how == DMCosmeticWay.Trader ? "골동품상에게 산 새 장식품" : "도전에 성공해 얻은 새 장식품";
            RenderTexture picture = DMCosmeticPhotos.Of(cosmetic);
            if (picture != null)
            {
                photo.style.backgroundImage = Background.FromRenderTexture(picture);
            }
            DMSounds.Play(DMSoundCue.Coins);
        }
    }
}
