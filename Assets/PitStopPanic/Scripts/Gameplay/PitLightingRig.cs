using UnityEngine;

namespace PitStopPanic
{
    /// <summary>
    /// Sits on the "LightingRig" object that "Pit Stop Panic > 4. Add Lighting Rig" places in the scene.
    /// The lights themselves are normal scene objects you can move and tweak in the Inspector;
    /// this script only makes some of them react to the game:
    ///   - pit status light: RED while the car is in the box (blinks in the last 10 s), GREEN on release
    ///   - amber beacons spin while a team-radio warning is active or a brake is overheating
    ///   - a red flash over the pit box on every mistake
    ///   - an orange glow under any overheating brake
    /// </summary>
    public class PitLightingRig : MonoBehaviour
    {
        [Header("Pit status light")]
        public Light statusRed;
        public Light statusGreen;
        public Renderer redLens, greenLens;
        public Material redOn, greenOn, lensOff;

        [Header("Warning beacons")]
        public Transform[] beaconRotors;
        public Light[] beaconLights;
        public Renderer[] beaconDomes;
        public Material amberOn, amberOff;
        public float beaconSpeed = 360f;   // degrees per second

        [Header("Feedback lights")]
        public Light mistakeLight;
        public float mistakeIntensity = 6f;
        public Light brakeGlow;
        public float brakeGlowIntensity = 3f;

        float[] _statusIntensity = new float[2];
        float[] _beaconIntensity;

        void Start()
        {
            _statusIntensity[0] = statusRed ? statusRed.intensity : 0f;
            _statusIntensity[1] = statusGreen ? statusGreen.intensity : 0f;
            _beaconIntensity = new float[beaconLights != null ? beaconLights.Length : 0];
            for (int i = 0; i < _beaconIntensity.Length; i++)
                _beaconIntensity[i] = beaconLights[i] ? beaconLights[i].intensity : 0f;
        }

        void Update()
        {
            var gm = GameManager.I;
            if (gm == null) return;
            float now = Time.unscaledTime;
            var state = gm.State;

            // ---- pit status light (red / green) ----
            bool inBox = state == GameState.Playing || state == GameState.Paused || (state == GameState.Results && !gm.Won);
            bool go = state == GameState.Releasing || (state == GameState.Results && gm.Won);
            bool blink = state == GameState.Playing && gm.TimeLeft < 10f && Mathf.Repeat(now, 0.5f) > 0.25f;
            SetLamp(statusRed, redLens, redOn, inBox && !blink, _statusIntensity[0]);
            SetLamp(statusGreen, greenLens, greenOn, go, _statusIntensity[1]);

            // ---- amber beacons ----
            bool brakeHot = false;
            Vector3 hotPos = Vector3.zero;
            if (gm.Car != null)
                foreach (var hub in gm.Car.Hubs)
                    if (hub != null && hub.BrakeHot) { brakeHot = true; hotPos = hub.transform.position; break; }

            bool warning = (state == GameState.Playing || state == GameState.Releasing) && (now < gm.RadioUntil || brakeHot);
            if (beaconRotors != null)
                foreach (var r in beaconRotors)
                    if (r && warning) r.Rotate(0f, beaconSpeed * Time.deltaTime, 0f, Space.Self);
            for (int i = 0; i < _beaconIntensity.Length; i++)
                if (beaconLights[i]) beaconLights[i].intensity = warning ? _beaconIntensity[i] : 0f;
            if (beaconDomes != null)
                foreach (var d in beaconDomes)
                    if (d) d.sharedMaterial = warning ? amberOn : amberOff;

            // ---- red flash on a mistake ----
            if (mistakeLight)
            {
                float t = gm.FlashUntil + 0.3f - now;               // fades out over ~0.6 s
                mistakeLight.intensity = t > 0f ? mistakeIntensity * Mathf.Clamp01(t / 0.6f) : 0f;
            }

            // ---- glow under an overheating brake ----
            if (brakeGlow)
            {
                brakeGlow.enabled = brakeHot && state != GameState.Menu;
                if (brakeHot)
                {
                    brakeGlow.transform.position = hotPos + Vector3.up * 0.15f;
                    brakeGlow.intensity = brakeGlowIntensity * (0.75f + 0.25f * Mathf.PerlinNoise(now * 6f, 0f));
                }
            }
        }

        void SetLamp(Light l, Renderer lens, Material on, bool lit, float intensity)
        {
            if (l) l.intensity = lit ? intensity : 0f;
            if (lens && on && lensOff) lens.sharedMaterial = lit ? on : lensOff;
        }
    }
}
