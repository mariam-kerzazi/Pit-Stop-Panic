using System.Collections;
using UnityEngine;

namespace PitStopPanic
{
    /// <summary>Renders the realtime reflection probe once the scene is built (and again after level loads).</summary>
    public class ProbeRefresher : MonoBehaviour
    {
        IEnumerator Start()
        {
            yield return null;
            yield return null;
            Refresh();
        }

        public static ProbeRefresher Instance;
        void Awake() { Instance = this; }

        public void RefreshSoon() { if (isActiveAndEnabled) StartCoroutine(Start()); }

        public void Refresh()
        {
            var p = GetComponent<ReflectionProbe>();
            if (p != null) p.RenderProbe();
        }
    }
}
