using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>The pop-up (UI_Popup.uxml): a title, a message and one or two buttons. What it says is in <see cref="DMRoomQuestions"/>.</summary>
    public class DMPopup
    {
        VisualElement root;
        Label title;
        Label message;
        Button ok;
        Button cancel;
        Action onOk;
        Action onCancel;
        bool onCancelShown;

        public bool IsOpen { get; private set; }
        public VisualElement Root => root;
        /// <summary>Where the arrow keys start: on the answer that changes nothing, if there is one.</summary>
        public VisualElement FirstChoice => onCancelShown ? cancel : ok;
        public string Text => message != null ? message.text : string.Empty;

        public void Bind(VisualElement holder)
        {
            root = holder;
            title = root?.Q<Label>("popup-title");
            message = root?.Q<Label>("popup-message");
            ok = root?.Q<Button>("popup-ok");
            cancel = root?.Q<Button>("popup-cancel");
            if (ok != null)
            {
                ok.clicked += () => Close(true);
            }
            if (cancel != null)
            {
                cancel.clicked += () => Close(false);
            }
            DMScreenKit.SetVisible(root, false);
        }

        /// <summary>Without a cancel text there is only the one button. Without a layout the answer is yes.</summary>
        public void Show(string titleText, string messageText, string okText, Action whenOk, string cancelText = null, Action whenCancel = null)
        {
            if (root == null)
            {
                Debug.Log($"[DreamMovers] {titleText}: {messageText}");
                whenOk?.Invoke();
                return;
            }
            title.text = titleText;
            message.text = messageText;
            ok.text = okText;
            DMScreenKit.SetVisible(cancel, cancelText != null);
            if (cancelText != null)
            {
                cancel.text = cancelText;
            }
            onCancelShown = cancel != null && cancelText != null;
            onOk = whenOk;
            onCancel = whenCancel;
            IsOpen = true;
            DMScreenKit.SetVisible(root, true);
            DMScreenKit.FadeIn(root);
        }

        public void Close(bool agreed)
        {
            if (!IsOpen)
            {
                return;
            }
            IsOpen = false;
            DMScreenKit.SetVisible(root, false);
            DMScreenKit.DropFocus(root);
            Action action = agreed ? onOk : onCancel;
            onOk = null;
            onCancel = null;
            // Last: the answer may put up the next pop-up.
            action?.Invoke();
        }
    }
}
