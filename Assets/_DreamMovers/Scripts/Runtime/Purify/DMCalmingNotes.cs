using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Bits of light that leave a playing <see cref="DMPurifier"/>: into the frightened antique it reaches, or up and away
    /// when it reaches none. So everyone sees who calms what, and that it works. Only a look, each machine draws its own.
    /// </summary>
    public sealed class DMCalmingNotes
    {
        readonly DMPurifierData data;
        Transform notes;
        /// <summary>0 nothing plays, 1 all of them fly.</summary>
        float shown;
        Vector3 end;
        bool hadTarget;

        public DMCalmingNotes(DMPurifierData data) => this.data = data;

        /// <param name="target">Where they go, or null.</param>
        public void Fly(bool plays, Vector3 from, Vector3? target)
        {
            shown = Mathf.MoveTowards(shown, plays ? 1f : 0f, Time.deltaTime * 4f);
            if (shown <= 0f)
            {
                Hide();
                return;
            }
            if (notes == null)
            {
                Make();
            }
            notes.gameObject.SetActive(true);
            // While they fade out they keep going where they went.
            if (plays)
            {
                Vector3 wanted = target ?? from + Vector3.up * 0.45f;
                // From one end to another they swing over, they do not jump.
                end = hadTarget ? Vector3.Lerp(end, wanted, 1f - Mathf.Exp(-10f * Time.deltaTime)) : wanted;
                hadTarget = true;
            }
            float along = Time.time / data.noteSeconds;
            Vector3 side = Vector3.Cross(Vector3.up, end - from).normalized;
            for (int i = 0; i < notes.childCount; i++)
            {
                float t = Mathf.Repeat(along + (float)i / notes.childCount, 1f);
                float turn = t * Mathf.PI * 2f + i * 2.1f;
                // Widest halfway, together at both ends.
                float spread = Mathf.Sin(t * Mathf.PI) * data.noteSpread;
                Transform note = notes.GetChild(i);
                note.position = Vector3.Lerp(from, end, t) + (side * Mathf.Sin(turn) + Vector3.up * (0.6f + Mathf.Cos(turn))) * spread;
                note.localScale = Vector3.one * (data.noteSize * Mathf.Sin(t * Mathf.PI) * shown);
            }
        }

        public void Hide()
        {
            shown = 0f;
            hadTarget = false;
            if (notes != null)
            {
                notes.gameObject.SetActive(false);
            }
        }

        public void Destroy()
        {
            if (notes != null)
            {
                Object.Destroy(notes.gameObject);
                notes = null;
            }
        }

        void Make()
        {
            notes = new GameObject("Calming Notes").transform;
            for (int i = 0; i < data.notes; i++)
            {
                MeshRenderer note = DMShapes.AddPart(notes, "Note", DMShape.Sphere, Vector3.zero, Vector3.one, data.noteColor);
                note.sharedMaterial = DMShapes.GlowingMaterial;
                note.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
    }
}
