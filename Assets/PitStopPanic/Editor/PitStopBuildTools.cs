#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PitStopPanic.EditorTools
{
    /// <summary>
    /// Adds a "Pit Stop Panic" menu to the Unity Editor:
    ///   1. Create Game Scene      - makes Assets/PitStopPanic/Scenes/PitStopPanic.unity and adds it to Build Settings
    ///   2. Build Windows Player   - Builds/Windows/PitStopPanic.exe
    ///   3. Build macOS Player     - Builds/macOS/PitStopPanic.app
    /// </summary>
    public static class PitStopBuildTools
    {
        const string SceneDir = "Assets/PitStopPanic/Scenes";
        const string ScenePath = SceneDir + "/PitStopPanic.unity";

        [MenuItem("Pit Stop Panic/1. Create Game Scene", priority = 1)]
        public static void CreateScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Directory.CreateDirectory(SceneDir);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("PitStopGame").AddComponent<GameManager>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            PlayerSettings.productName = "Pit Stop Panic";
            PlayerSettings.companyName = "Mariam Kerzazi";
            Debug.Log("[Pit Stop Panic] Scene created at " + ScenePath + " and added to Build Settings. Press Play to test.");
        }

        [MenuItem("Pit Stop Panic/2. Build Windows Player", priority = 20)]
        public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64, "Builds/Windows/PitStopPanic.exe");

        [MenuItem("Pit Stop Panic/3. Build macOS Player", priority = 21)]
        public static void BuildMac() => Build(BuildTarget.StandaloneOSX, "Builds/macOS/PitStopPanic.app");

        const string BaseMaterialPath = "Assets/PitStopPanic/Resources/PitStopBaseMaterial.mat";

        /// <summary>
        /// Makes sure Resources/PitStopBaseMaterial.mat exists. Every material the game creates at runtime is
        /// copied from it, and because it lives in a Resources folder its shader is always included in the build
        /// (otherwise the whole world renders bright pink in the standalone player).
        /// </summary>
        [MenuItem("Pit Stop Panic/5. Prepare Materials for Build", priority = 22)]
        public static void EnsureBaseMaterial()
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(BaseMaterialPath);
            if (mat == null)
            {
                if (!AssetDatabase.IsValidFolder("Assets/PitStopPanic/Resources"))
                    AssetDatabase.CreateFolder("Assets/PitStopPanic", "Resources");
                mat = new Material(shader) { name = "PitStopBaseMaterial" };
                AssetDatabase.CreateAsset(mat, BaseMaterialPath);
                Debug.Log("[Pit Stop Panic] Created " + BaseMaterialPath + " (" + shader.name + ").");
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
                EditorUtility.SetDirty(mat);
            }
            AssetDatabase.SaveAssets();
        }

        static void Build(BuildTarget target, string path)
        {
            if (!File.Exists(ScenePath)) CreateScene();
            EnsureBaseMaterial();
            EditorSceneManager.SaveOpenScenes();
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = path,
                target = target,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                Debug.Log($"[Pit Stop Panic] Build succeeded: {path} ({report.summary.totalSize / (1024 * 1024)} MB)");
                EditorUtility.RevealInFinder(path);
            }
            else
            {
                Debug.LogError("[Pit Stop Panic] Build failed: " + report.summary.result +
                               ". If the target platform is missing, install it via Unity Hub > Installs > Add modules.");
            }
        }
    }
}
#endif