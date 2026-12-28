using System.Collections;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// The quilt in the workshop, from the synced list of patches. After a dream that went well the new one is sewn in front of
    /// everyone. Put it on a flat mesh as wide and high as the quilt; without <see cref="DMWorkshopRules.Quilt"/> it hides.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public class DMPatchworkWall : MonoBehaviour
    {
        [Tooltip("자수 벽을 끄면 함께 사라지는 것 (틀, 글).")]
        [SerializeField] GameObject[] with = new GameObject[0];

        DMWorkshop workshop;
        DMPatchPainter painter;
        Texture2D picture;
        Material material;
        Coroutine sewing;

        /// <summary>Patches that are all sewn.</summary>
        public int ShownCount { get; private set; }
        public Texture2D Picture => picture;

        void Update()
        {
            // The state arrives with the network, after the scene.
            if (workshop == DMWorkshop.Instance)
            {
                return;
            }
            Unhook();
            workshop = DMWorkshop.Instance;
            if (workshop != null)
            {
                workshop.PatchesChanged += ShowAll;
                Begin();
            }
        }

        void OnDestroy()
        {
            Unhook();
            Destroy(picture);
            Destroy(material);
        }

        void Unhook()
        {
            if (!ReferenceEquals(workshop, null))
            {
                workshop.PatchesChanged -= ShowAll;
            }
            // The room closed while it was being sewn.
            StopSewing();
            workshop = null;
        }

        void Begin()
        {
            DMPatchworkSettings settings = workshop.Rules.Quilt;
            GetComponent<Renderer>().enabled = settings != null;
            foreach (GameObject part in with)
            {
                part.SetActive(settings != null);
            }
            if (settings == null)
            {
                return;
            }
            if (picture == null)
            {
                painter = new DMPatchPainter(settings.columns, settings.rows);
                picture = new Texture2D(painter.Width, painter.Height, TextureFormat.RGBA32, true) { name = "Patchwork", wrapMode = TextureWrapMode.Clamp, anisoLevel = 8 };
                material = GetComponent<Renderer>().material;
                material.mainTexture = picture;
            }
            bool isNew = workshop.LastRound.Success && workshop.Patches.Count > 0 && settings.sewSeconds > 0f && !DMSettings.Current.reduceMotion;
            Paint(isNew ? workshop.Patches.Count - 1 : workshop.Patches.Count);
            if (isNew)
            {
                sewing = StartCoroutine(SewLast(settings));
            }
        }

        /// <summary>The list changed while someone is looking (a run begun afresh, a late first copy).</summary>
        void ShowAll()
        {
            if (painter == null || workshop.Rules.Quilt == null)
            {
                return;
            }
            StopSewing();
            Paint(workshop.Patches.Count);
        }

        void StopSewing()
        {
            if (sewing != null)
            {
                StopCoroutine(sewing);
                sewing = null;
            }
        }

        void Paint(int patches)
        {
            DMPatchworkSettings settings = workshop.Rules.Quilt;
            ShownCount = Mathf.Min(patches, settings.Most);
            for (int place = 0; place < settings.Most; place++)
            {
                if (place < ShownCount)
                {
                    painter.Patch(place, MotifAt(place), SeamAt(place));
                }
                else
                {
                    painter.Empty(place, settings.emptyCloth, settings.emptySeam);
                }
            }
            Upload();
        }

        IEnumerator SewLast(DMPatchworkSettings settings)
        {
            int place = workshop.Patches.Count - 1;
            yield return new WaitUntil(() => !DMOutGameUI.CoversScreen && !DMStationScreens.IsAnyOpen);
            yield return new WaitForSeconds(settings.waitSeconds);
            DMPatchMotif motif = MotifAt(place);
            int all = motif.Stitches().Count;
            int sewn = -1;
            for (float time = 0f; time < settings.sewSeconds; time += Time.deltaTime)
            {
                int now = Mathf.FloorToInt(all * time / settings.sewSeconds);
                if (now != sewn)
                {
                    sewn = now;
                    painter.Patch(place, motif, SeamAt(place), sewn);
                    Upload();
                }
                yield return null;
            }
            sewing = null;
            Paint(workshop.Patches.Count);
            DMSounds.Play(settings.sewnSound, transform.position);
        }

        void Upload()
        {
            picture.SetPixels32(painter.Pixels);
            picture.Apply(true);
        }

        DMPatchMotif MotifAt(int place)
        {
            DMQuestData quest = workshop.QuestOf(workshop.Patches[place]);
            return quest != null && quest.patch != null ? quest.patch : workshop.Rules.Quilt.plain;
        }

        Color SeamAt(int place)
        {
            DMDreamStrength strength = workshop.StrengthOf(workshop.Patches[place]);
            return strength != null ? strength.patchSeam : Color.white;
        }
    }
}
