using UnityEngine;

namespace DreamMovers
{
    /// <summary>Turns on and on (a gear of a machine that works). Only a look.</summary>
    public class DMTurning : MonoBehaviour
    {
        [Tooltip("1초에 도는 각도, 축마다.")]
        [SerializeField] Vector3 degreesPerSecond = new Vector3(0f, 0f, 30f);

        void Update() => transform.Rotate(degreesPerSecond * Time.deltaTime, Space.Self);
    }
}
