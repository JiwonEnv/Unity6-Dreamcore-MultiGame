using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>Short texts that rise from a spot in the dream and fade ("−210" where an antique cracked). Styles: UI_Hud.uss, "note".</summary>
    public class DMFloatingNotes
    {
        const float Seconds = 1.6f;
        /// <summary>How far it rises (m).</summary>
        const float Rise = 0.6f;

        class Note
        {
            public Label Label;
            public Vector3 From;
            public float StartedAt = float.NegativeInfinity;
        }

        readonly VisualElement layer;
        readonly List<Note> notes = new List<Note>();

        public DMFloatingNotes(VisualElement layer) => this.layer = layer;

        public void Add(string text, Vector3 from)
        {
            Note note = notes.Find(n => Time.time - n.StartedAt >= Seconds);
            if (note == null)
            {
                note = new Note { Label = new Label { pickingMode = PickingMode.Ignore, usageHints = UsageHints.DynamicTransform } };
                note.Label.AddToClassList("note");
                layer.Add(note.Label);
                notes.Add(note);
            }
            note.Label.text = text;
            note.From = from;
            note.StartedAt = Time.time;
        }

        /// <summary>After the camera has moved.</summary>
        public void Update(Camera view)
        {
            foreach (Note note in notes)
            {
                float age = (Time.time - note.StartedAt) / Seconds;
                Vector3 at = note.From + Vector3.up * (Rise * age);
                bool visible = age < 1f && view != null && layer.panel != null && Vector3.Dot(at - view.transform.position, view.transform.forward) > 0.05f;
                note.Label.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
                if (visible)
                {
                    Vector2 panel = RuntimePanelUtils.CameraTransformWorldToPanel(layer.panel, at, view);
                    note.Label.style.translate = new Translate(panel.x, panel.y);
                    note.Label.style.opacity = Mathf.Clamp01((1f - age) * 2.5f);
                }
            }
        }
    }
}
