#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;

namespace PitStopPanic.EditorTools
{
    /// <summary>
    /// Detects the Universal Render Pipeline package and adds the PSP_URP scripting define,
    /// which switches on the post-processing code in RenderPolish.cs. Removes it again if URP is absent,
    /// so the project always compiles.
    /// </summary>
    [InitializeOnLoad]
    static class PitStopDefines
    {
        const string Symbol = "PSP_URP";

        static PitStopDefines()
        {
            bool urp = Type.GetType("UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset, Unity.RenderPipelines.Universal.Runtime") != null;
            Apply(NamedBuildTarget.Standalone, urp);
            try
            {
                var current = NamedBuildTarget.FromBuildTargetGroup(EditorUserBuildSettings.selectedBuildTargetGroup);
                if (current.TargetName != NamedBuildTarget.Standalone.TargetName) Apply(current, urp);
            }
            catch (Exception) { /* unusual build target - Standalone is enough */ }
        }

        static void Apply(NamedBuildTarget target, bool want)
        {
            string defs = PlayerSettings.GetScriptingDefineSymbols(target);
            var list = defs.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries).Select(d => d.Trim()).ToList();
            bool has = list.Contains(Symbol);
            if (want == has) return;
            if (want) list.Add(Symbol); else list.Remove(Symbol);
            PlayerSettings.SetScriptingDefineSymbols(target, string.Join(";", list));
        }
    }
}
#endif
