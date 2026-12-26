using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// Part: writes down what is heard and from which side, for players who turned that on in the settings. A sound has a caption
    /// when its asset has one (<see cref="DMSound.caption"/>). Sits next to a UIDocument whose layout has a "sound-captions" box
    /// (UI_Friends.uxml); without this component there are none.
    /// </summary>
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(UIDocument))]
    public class DMSoundCaptions : MonoBehaviour
    {
        [Tooltip("한 줄이 남아 있는 시간(초).")]
        [SerializeField, Min(0.5f)] float seconds = 2.5f;
        [Tooltip("한꺼번에 보이는 줄 수. 넘으면 가장 오래된 줄이 없어진다. 위험한 소리는 끝까지 남는다.")]
        [SerializeField, Min(1)] int most = 4;
        [Tooltip("이 거리(m)보다 가까운 소리는 내가 낸 소리로 보고 적지 않는다. 위험한 소리는 적는다.")]
        [SerializeField, Min(0f)] float ownWithin = 1.2f;

        readonly List<DMSoundCaptionLine> lines = new List<DMSoundCaptionLine>();
        VisualElement box;

        /// <summary>The captions that are up now, oldest first.</summary>
        public IReadOnlyList<DMSoundCaptionLine> Lines => lines;

        static Camera View => DMViewCamera.Instance != null ? DMViewCamera.Instance.Camera : null;

        void OnEnable()
        {
            box = GetComponent<UIDocument>().rootVisualElement.Q("sound-captions");
            lines.Clear();
            DMSounds.Heard += Write;
        }

        void OnDisable() => DMSounds.Heard -= Write;

        void Write(DMSound sound, Vector3 at)
        {
            Camera view = View;
            if (box == null || view == null || !DMSettings.Current.soundCaptions || string.IsNullOrEmpty(sound.caption)
                || (!sound.flat && !sound.captionDanger && Vector3.Distance(view.transform.position, at) < ownWithin))
            {
                return;
            }
            // The same again (steps, a bell): its line stays and turns to where it is now.
            DMSoundCaptionLine line = lines.Find(l => l.Sound == sound);
            if (line == null)
            {
                if (lines.Count >= most)
                {
                    Remove(lines.Find(l => !l.Sound.captionDanger) ?? lines[0]);
                }
                line = new DMSoundCaptionLine(sound);
                lines.Add(line);
                box.Add(line);
                DMMotion.Enter(line);
            }
            line.HeardAt(at);
        }

        // After the camera has moved.
        void LateUpdate()
        {
            if (box == null)
            {
                return;
            }
            bool menu = DMOutGameUI.Instance != null && DMOutGameUI.Instance.Current != DMOutGameScreen.None;
            box.style.display = menu || DMStationScreens.IsAnyOpen || !DMSettings.Current.soundCaptions ? DisplayStyle.None : DisplayStyle.Flex;
            Camera view = View;
            for (int i = lines.Count - 1; i >= 0; i--)
            {
                if (view == null || lines[i].Age >= seconds)
                {
                    Remove(lines[i]);
                }
                else
                {
                    lines[i].Turn(view.transform);
                }
            }
        }

        void Remove(DMSoundCaptionLine line)
        {
            lines.Remove(line);
            line.RemoveFromHierarchy();
        }
    }
}
