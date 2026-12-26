using System.Globalization;
using System.IO;
using UnityEngine;

namespace DreamMovers.Sandbox
{
    /// <summary>
    /// For later, with real people: put it on something that walks and is steered by a player, in the editor, and it
    /// writes what the net needs (wall distances and how they moved) to a CSV in the project's Temp folder. No names and no
    /// places are written. Only in the editor; the game itself never records.
    /// </summary>
    public class MimicRecorder : MonoBehaviour
    {
        [Tooltip("눈높이(m). 여기서 벽까지의 거리를 잰다.")]
        [SerializeField] float eyeHeight = 1f;
        [Tooltip("벽으로 치는 레이어.")]
        [SerializeField] LayerMask walls = 1;

        readonly MimicSenses senses = new MimicSenses();
        readonly float[] input = new float[MimicSenses.Size];
        StreamWriter file;
        Vector3 lastPosition;
        float lastYaw;
        float nextStep;

        void OnEnable()
        {
            Directory.CreateDirectory("Temp/MimicRecordings");
            file = new StreamWriter($"Temp/MimicRecordings/{System.DateTime.Now:MMdd_HHmmss}.csv");
            lastPosition = transform.position;
            lastYaw = transform.eulerAngles.y;
            nextStep = Time.time + MimicStep.Seconds;
        }

        void Update()
        {
            if (Time.time < nextStep)
            {
                return;
            }
            float passed = Time.time - nextStep + MimicStep.Seconds;
            nextStep = Time.time + MimicStep.Seconds;
            // Seen first, then done: the net has to say the second from the first.
            senses.Write(input, Distance);
            Vector3 moved = transform.position - lastPosition;
            moved.y = 0f;
            float yaw = transform.eulerAngles.y;
            MimicStep step = MimicStep.Closest(moved.magnitude / passed, Mathf.DeltaAngle(lastYaw, yaw) / passed);
            foreach (float value in input)
            {
                file.Write(value.ToString("0.###", CultureInfo.InvariantCulture));
                file.Write(',');
            }
            file.WriteLine($"{step.Speed},{step.Turn}");
            senses.Did(step);
            lastPosition = transform.position;
            lastYaw = yaw;
        }

        /// <summary>From where it was a step ago: that is what it decided on.</summary>
        float Distance(float angle)
        {
            Vector3 along = Quaternion.Euler(0f, lastYaw + angle, 0f) * Vector3.forward;
            return Physics.Raycast(lastPosition + Vector3.up * eyeHeight, along, out RaycastHit hit, 100f, walls, QueryTriggerInteraction.Ignore) ? hit.distance : 100f;
        }

        void OnDisable() => file?.Dispose();
    }
}
