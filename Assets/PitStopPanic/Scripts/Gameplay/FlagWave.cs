using UnityEngine;

namespace PitStopPanic
{
    /// <summary>Gentle flag waving.</summary>
    public class FlagWave : MonoBehaviour
    {
        float _p;
        void Start() { _p = Random.Range(0f, 6f); }
        void Update() { transform.localRotation = Quaternion.Euler(0, 20f * Mathf.Sin(Time.time * 2.2f + _p), 4f * Mathf.Sin(Time.time * 3.1f + _p)); }
    }
}
