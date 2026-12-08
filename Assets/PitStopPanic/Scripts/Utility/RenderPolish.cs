using UnityEngine;
#if PSP_URP
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
#endif

namespace PitStopPanic
{
    /// <summary>
    /// Cinematic post-processing for the Universal Render Pipeline: bloom (makes the light tubes,
    /// LED strips and hot brakes glow), ACES tonemapping, colour grading, vignette and SMAA anti-aliasing.
    /// The PSP_URP symbol is added automatically by Editor/PitStopDefines.cs when URP is installed;
    /// in a Built-in pipeline project this simply turns on MSAA instead.
    /// </summary>
    public static class RenderPolish
    {
        public static void Apply(Camera cam, Transform parent)
        {
            cam.allowHDR = true;
            QualitySettings.shadowDistance = Mathf.Max(QualitySettings.shadowDistance, 60f);
#if PSP_URP
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.High;
            data.renderShadows = true;

            var go = new GameObject("PostProcessVolume");
            go.transform.SetParent(parent, false);
            var vol = go.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 50f;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            vol.sharedProfile = profile;

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(0.9f);
            bloom.scatter.Override(0.65f);

            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);

            var grade = profile.Add<ColorAdjustments>(true);
            grade.postExposure.Override(0.35f);
            grade.contrast.Override(14f);
            grade.saturation.Override(10f);

            var vig = profile.Add<Vignette>(true);
            vig.intensity.Override(0.24f);
            vig.smoothness.Override(0.45f);
#else
            cam.allowMSAA = true;
#endif
        }
    }
}
