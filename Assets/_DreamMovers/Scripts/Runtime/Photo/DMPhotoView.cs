using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// The screen for taking pictures (UI_Photo.uxml): one line of keys. Everything else on the screen is gone while it is
    /// open, and the line, too, on the picture itself.
    /// </summary>
    public class DMPhotoView
    {
        /// <summary>All there is to see of this screen.</summary>
        readonly VisualElement lines;
        readonly MonoBehaviour runner;
        readonly Label hint;
        readonly Label note;
        readonly List<VisualElement> hidden = new List<VisualElement>();
        DMPhotoCamera camera;
        float noteUntil;
        bool shooting;

        /// <param name="runner">Runs the few frames a picture takes.</param>
        public DMPhotoView(VisualElement root, MonoBehaviour runner)
        {
            lines = root.Q("photo-screen");
            this.runner = runner;
            hint = root.Q<Label>("photo-hint");
            note = root.Q<Label>("photo-note");
            DMScreenKit.SetVisible(note, false);
        }

        public static bool IsPossible => DMPhotoSettings.Current.on && DMViewCamera.Instance != null && DMSession.InRoom;
        public bool IsOpen => camera != null;
        /// <summary>The last picture (automated runs look at it).</summary>
        public string LastPath { get; private set; }

        public void SetOpen(bool open)
        {
            if (open == IsOpen)
            {
                return;
            }
            if (!open)
            {
                camera.Close();
                camera = null;
                foreach (VisualElement other in hidden)
                {
                    other.style.opacity = StyleKeyword.Null;
                }
                hidden.Clear();
                return;
            }
            camera = DMViewCamera.Instance.Photo;
            camera.Open(DMViewCamera.Instance.Camera);
            DMPhotoKeys.Enable();
            DMScreenKit.SetVisible(note, false);
            var mine = runner.GetComponent<UIDocument>();
            foreach (UIDocument document in UnityEngine.Object.FindObjectsByType<UIDocument>(FindObjectsSortMode.None))
            {
                if (document != mine && document.rootVisualElement != null)
                {
                    document.rootVisualElement.style.opacity = 0f;
                    hidden.Add(document.rootVisualElement);
                }
            }
            DMMenuCursor.GiveToCamera();
        }

        /// <summary>Every frame while open.</summary>
        public void Tick()
        {
            string words = DMPhotoKeys.Hint();
            if (hint.text != words)
            {
                hint.text = words;
            }
            if (note.style.display != DisplayStyle.None && Time.unscaledTime > noteUntil)
            {
                DMScreenKit.SetVisible(note, false);
            }
            if (DMPhotoKeys.Shoot)
            {
                // Back from another window the first click only takes the mouse.
                if (UnityEngine.Cursor.lockState == CursorLockMode.Locked)
                {
                    Shoot();
                }
                else
                {
                    DMMenuCursor.GiveToCamera();
                }
            }
            if (DMPhotoKeys.OpenFolder && LastPath != null)
            {
                DMPhotoFiles.OpenFolder();
            }
        }

        public void Shoot()
        {
            if (!shooting)
            {
                shooting = true;
                runner.StartCoroutine(Take());
            }
        }

        IEnumerator Take()
        {
            // Not by fading: it has to be gone at once.
            DMScreenKit.SetVisible(lines, false);
            yield return null;
            yield return new WaitForEndOfFrame();
            Texture2D picture = ScreenCapture.CaptureScreenshotAsTexture(DMPhotoSettings.Current.sizeTimes);
            DMScreenKit.SetVisible(lines, true);
            bool saved = DMPhotoFiles.TrySave(picture.EncodeToPNG(), DateTime.Now, out string path);
            UnityEngine.Object.Destroy(picture);
            shooting = false;
            if (saved)
            {
                LastPath = path;
                DMSounds.Play(DMSoundCue.Click);
            }
            note.text = !saved ? DMText.Of("사진을 저장하지 못했어요. 디스크에 자리가 있는지 봐 주세요.")
                : DMLastInput.IsPad ? DMText.Of("사진을 저장했어요") : DMText.Of("사진을 저장했어요. F를 누르면 폴더가 열려요.");
            DMScreenKit.SetVisible(note, true);
            noteUntil = Time.unscaledTime + DMPhotoSettings.Current.noteSeconds;
        }
    }
}
