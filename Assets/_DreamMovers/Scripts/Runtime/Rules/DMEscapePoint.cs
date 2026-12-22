using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Where the dolls gather to leave the dream once every task is done. A dream without one ends the moment its tasks
    /// are done. It only knows its box and its lid; the rule is in <see cref="DMGameMode"/>, names and looks in
    /// <see cref="DMEscapeSettings"/>.
    /// </summary>
    public class DMEscapePoint : MonoBehaviour
    {
        public static DMEscapePoint Instance { get; private set; }

        [SerializeField] DMEscapeSettings settings;
        [Tooltip("모여야 하는 공간(m). 이 오브젝트가 중심이다.")]
        [SerializeField] Vector3 size = new Vector3(3f, 2f, 3f);
        [Tooltip("모델이 놓이는 곳 (중심에서, m).")]
        [SerializeField] Vector3 modelOffset = new Vector3(0f, -1f, -1.75f);

        Transform lid;
        Quaternion closed;
        float opened;

        public DMEscapeSettings Settings => settings;
        /// <summary>0 shut, 1 fully open (looks only).</summary>
        public float LidOpen => opened;

        void Awake()
        {
            Instance = this;
            BuildModel();
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public bool Contains(Vector3 point)
        {
            Vector3 local = transform.InverseTransformPoint(point);
            return Mathf.Abs(local.x) <= size.x * 0.5f && Mathf.Abs(local.y) <= size.y * 0.5f && Mathf.Abs(local.z) <= size.z * 0.5f;
        }

        void BuildModel()
        {
            if (settings != null && settings.modelPrefab != null)
            {
                GameObject model = Instantiate(settings.modelPrefab, transform);
                model.transform.localPosition = modelOffset;
                foreach (Transform child in model.GetComponentsInChildren<Transform>(true))
                {
                    if (child.name == "Lid")
                    {
                        lid = child;
                        break;
                    }
                }
            }
            else
            {
                // Placeholder: a low box at the head of the pad with a lid hinged at the back.
                Color color = settings != null ? settings.color : Color.gray;
                var box = new Vector3(2.2f, 0.45f, 0.5f);
                DMShapes.AddPart(transform, "Box", DMShape.Cube, modelOffset + Vector3.up * (box.y * 0.5f), box, color);
                lid = new GameObject("Lid").transform;
                lid.SetParent(transform, false);
                lid.localPosition = modelOffset + new Vector3(0f, box.y, -box.z * 0.5f);
                DMShapes.AddPart(lid, "LidTop", DMShape.Cube, new Vector3(0f, 0.04f, box.z * 0.5f), new Vector3(box.x + 0.06f, 0.08f, box.z + 0.06f), Color.Lerp(color, Color.white, 0.25f));
            }
            if (lid != null)
            {
                closed = lid.localRotation;
            }
        }

        void Update()
        {
            if (lid == null || settings == null)
            {
                return;
            }
            bool open = DMGameState.Instance != null && DMGameState.Instance.EscapeOpen;
            float next = Mathf.MoveTowards(opened, open ? 1f : 0f, Time.deltaTime / settings.openSeconds);
            if (!Mathf.Approximately(next, opened))
            {
                opened = next;
                lid.localRotation = closed * Quaternion.Euler(-settings.openAngle * Mathf.SmoothStep(0f, 1f, opened), 0f, 0f);
            }
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.55f, 1f, 0.6f, 0.6f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(Vector3.zero, size);
        }
    }
}
