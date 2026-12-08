#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PitStopPanic.EditorTools
{
    /// <summary>
    /// "Pit Stop Panic > 4. Add Lighting Rig" places real light fixtures into the open scene:
    /// visible lamp housings + Light components, saved with the scene, editable in the Inspector.
    ///   - Pit status light (red / green) on a pole by the pit wall
    ///   - Two rotating amber warning beacons on the garage header
    ///   - Two floodlights on stands aimed at the car
    ///   - Two pendant lamps hanging in the garage
    ///   - Teal and orange LED accent strips along the side walls
    ///   - A red "mistake" flash light over the pit box and an orange brake-glow light
    /// Materials are saved as assets in Assets/PitStopPanic/Materials/Lighting.
    /// Run it again to rebuild the rig (the old one is replaced).
    /// </summary>
    public static class PitStopLightingTools
    {
        const string MatFolder = "Assets/PitStopPanic/Materials/Lighting";
        const string RigName = "LightingRig";

        [MenuItem("Pit Stop Panic/4. Add Lighting Rig", priority = 4)]
        public static void AddLightingRig()
        {
            var existing = GameObject.Find(RigName);
            if (existing != null)
            {
                if (!EditorUtility.DisplayDialog("Lighting Rig", "A LightingRig is already in the scene. Replace it with a fresh one?", "Replace", "Cancel"))
                    return;
                Undo.DestroyObjectImmediate(existing);
            }

            // ---------- materials (saved as assets) ----------
            var metal = MakeMat("LR_DarkMetal", new Color(0.12f, 0.13f, 0.14f), Color.black, 0.6f, 0.8f);
            var steel = MakeMat("LR_Steel", new Color(0.6f, 0.62f, 0.65f), Color.black, 0.6f, 0.9f);
            var teamTeal = MakeMat("LR_Teal", new Color(0f, 0.55f, 0.6f), Color.black, 0.6f, 0.2f);
            var lensOff = MakeMat("LR_LensOff", new Color(0.08f, 0.08f, 0.09f), Color.black, 0.9f, 0f);
            var redOn = MakeMat("LR_RedOn", new Color(1f, 0.1f, 0.08f), new Color(1f, 0.08f, 0.05f) * 4f, 0.9f, 0f);
            var greenOn = MakeMat("LR_GreenOn", new Color(0.1f, 1f, 0.25f), new Color(0.1f, 1f, 0.2f) * 4f, 0.9f, 0f);
            var amberOn = MakeMat("LR_AmberOn", new Color(1f, 0.6f, 0.05f), new Color(1f, 0.55f, 0.05f) * 4f, 0.9f, 0f);
            var amberOff = MakeMat("LR_AmberOff", new Color(0.45f, 0.28f, 0.05f), Color.black, 0.9f, 0f);
            var floodLens = MakeMat("LR_FloodLens", Color.white, new Color(0.9f, 0.95f, 1f) * 3f, 0.9f, 0f);
            var warmBulb = MakeMat("LR_WarmBulb", new Color(1f, 0.9f, 0.7f), new Color(1f, 0.85f, 0.6f) * 3f, 0.9f, 0f);
            var ledTeal = MakeMat("LR_LedTeal", new Color(0.3f, 0.95f, 1f), new Color(0.2f, 0.9f, 1f) * 3f, 0.9f, 0f);
            var ledOrange = MakeMat("LR_LedOrange", new Color(1f, 0.5f, 0.1f), new Color(1f, 0.45f, 0.05f) * 3f, 0.9f, 0f);
            AssetDatabase.SaveAssets();

            var rig = new GameObject(RigName);
            Undo.RegisterCreatedObjectUndo(rig, "Add Lighting Rig");
            var comp = rig.AddComponent<PitLightingRig>();
            comp.redOn = redOn; comp.greenOn = greenOn; comp.lensOff = lensOff;
            comp.amberOn = amberOn; comp.amberOff = amberOff;

            // ---------- 1. pit status light (red / green) by the pit wall ----------
            var status = Group("PitStatusLight", rig.transform, new Vector3(2.6f, 0f, 6.25f));
            Prim(PrimitiveType.Cylinder, "Pole", status, new Vector3(0, 1.4f, 0), new Vector3(0.09f, 1.4f, 0.09f), steel, true);
            Prim(PrimitiveType.Cube, "Housing", status, new Vector3(0, 3.0f, 0), new Vector3(0.36f, 0.78f, 0.26f), metal);
            Prim(PrimitiveType.Cube, "Visor", status, new Vector3(0, 3.42f, -0.16f), new Vector3(0.38f, 0.04f, 0.14f), metal);
            var red = Prim(PrimitiveType.Cylinder, "RedLens", status, new Vector3(0, 3.18f, -0.135f), new Vector3(0.24f, 0.02f, 0.24f), lensOff, false, new Vector3(90, 0, 0));
            var green = Prim(PrimitiveType.Cylinder, "GreenLens", status, new Vector3(0, 2.82f, -0.135f), new Vector3(0.24f, 0.02f, 0.24f), lensOff, false, new Vector3(90, 0, 0));
            comp.redLens = red.GetComponent<Renderer>();
            comp.greenLens = green.GetComponent<Renderer>();
            comp.statusRed = AddLight("RedLight", status, new Vector3(0, 3.18f, -0.5f), LightType.Point, new Color(1f, 0.15f, 0.1f), 2.5f, 5f);
            comp.statusGreen = AddLight("GreenLight", status, new Vector3(0, 2.82f, -0.5f), LightType.Point, new Color(0.2f, 1f, 0.3f), 2.5f, 5f);

            // ---------- 2. amber warning beacons on the front of the garage header ----------
            var rotors = new Transform[2];
            var beaconLights = new Light[2];
            var domes = new Renderer[2];
            float[] bx = { -7.2f, 7.2f };
            for (int i = 0; i < 2; i++)
            {
                var b = Group("WarningBeacon" + (i == 0 ? "L" : "R"), rig.transform, new Vector3(bx[i], 4.25f, 0.38f));
                Prim(PrimitiveType.Cube, "Bracket", b, new Vector3(0, -0.08f, -0.1f), new Vector3(0.22f, 0.04f, 0.3f), metal);
                Prim(PrimitiveType.Cylinder, "Base", b, new Vector3(0, 0, 0), new Vector3(0.22f, 0.04f, 0.22f), metal);
                var dome = Prim(PrimitiveType.Sphere, "Dome", b, new Vector3(0, 0.1f, 0), new Vector3(0.2f, 0.22f, 0.2f), amberOff);
                domes[i] = dome.GetComponent<Renderer>();
                var rotor = Group("Rotor", b, new Vector3(0, 0.1f, 0));
                rotors[i] = rotor;
                var spot = AddLight("BeaconSpot", rotor, Vector3.zero, LightType.Spot, new Color(1f, 0.6f, 0.1f), 6f, 14f);
                spot.transform.localRotation = Quaternion.Euler(12f, 0f, 0f);   // sweeps around, angled slightly down
                spot.spotAngle = 35f;
                beaconLights[i] = spot;
            }
            comp.beaconRotors = rotors; comp.beaconLights = beaconLights; comp.beaconDomes = domes;

            // ---------- 3. floodlights on stands, aimed at the car ----------
            Vector3 carTarget = new Vector3(0f, 0.6f, 1.8f);
            float[] fx = { -7.35f, 7.35f };
            for (int i = 0; i < 2; i++)
            {
                var stand = Group("Floodlight" + (i == 0 ? "L" : "R"), rig.transform, new Vector3(fx[i], 0f, -0.25f));
                Prim(PrimitiveType.Cylinder, "Mast", stand, new Vector3(0, 1.6f, 0), new Vector3(0.07f, 1.6f, 0.07f), steel, true);
                for (int leg = 0; leg < 3; leg++)
                {
                    float a = leg * 120f;
                    Prim(PrimitiveType.Cube, "Leg", stand, Quaternion.Euler(0, a, 0) * new Vector3(0, 0.05f, 0.3f), new Vector3(0.05f, 0.05f, 0.6f), steel, false, new Vector3(0, a, 0));
                }
                var head = Group("Head", stand, new Vector3(0, 3.3f, 0));
                head.rotation = Quaternion.LookRotation(carTarget - head.position);
                Prim(PrimitiveType.Cube, "Housing", head, Vector3.zero, new Vector3(0.55f, 0.4f, 0.22f), metal);
                Prim(PrimitiveType.Cube, "Lens", head, new Vector3(0, 0, 0.115f), new Vector3(0.48f, 0.33f, 0.01f), floodLens);
                var flood = AddLight("FloodSpot", head, new Vector3(0, 0, 0.2f), LightType.Spot, new Color(0.88f, 0.93f, 1f), 3.5f, 16f);
                flood.spotAngle = 50f;
                flood.shadows = LightShadows.Soft;
            }

            // ---------- 4. pendant lamps in the garage ----------
            float[] px = { -2.5f, 2.5f };
            for (int i = 0; i < 2; i++)
            {
                var pend = Group("PendantLamp" + (i == 0 ? "L" : "R"), rig.transform, new Vector3(px[i], 3.7f, -3.9f));
                Prim(PrimitiveType.Cylinder, "Cable", pend, new Vector3(0, 0.45f, 0), new Vector3(0.02f, 0.45f, 0.02f), metal);
                Prim(PrimitiveType.Cylinder, "Shade", pend, Vector3.zero, new Vector3(0.6f, 0.12f, 0.6f), teamTeal);
                Prim(PrimitiveType.Sphere, "Bulb", pend, new Vector3(0, -0.12f, 0), new Vector3(0.2f, 0.2f, 0.2f), warmBulb);
                var down = AddLight("PendantSpot", pend, new Vector3(0, -0.15f, 0), LightType.Spot, new Color(1f, 0.88f, 0.7f), 2.2f, 8f);
                down.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                down.spotAngle = 100f;
            }

            // ---------- 5. LED accent strips along the side walls ----------
            for (int side = 0; side < 2; side++)
            {
                float x = side == 0 ? -7.96f : 7.96f;
                var mat = side == 0 ? ledTeal : ledOrange;
                Color col = side == 0 ? new Color(0.2f, 0.85f, 1f) : new Color(1f, 0.5f, 0.1f);
                var strip = Group(side == 0 ? "LedStripLeft" : "LedStripRight", rig.transform, new Vector3(x, 4.3f, -4f));
                Prim(PrimitiveType.Cube, "Strip", strip, Vector3.zero, new Vector3(0.03f, 0.05f, 7.8f), mat);
                for (int k = 0; k < 3; k++)
                    AddLight("StripGlow", strip, new Vector3(side == 0 ? 0.5f : -0.5f, -0.2f, -2.6f + k * 2.6f), LightType.Point, col, 0.9f, 4.5f);
            }

            // ---------- 6. gameplay feedback lights ----------
            comp.mistakeLight = AddLight("MistakeFlash", rig.transform, new Vector3(0f, 3.0f, 1.8f), LightType.Point, new Color(1f, 0.1f, 0.05f), 0f, 10f);
            comp.brakeGlow = AddLight("BrakeGlow", rig.transform, new Vector3(0f, 0.3f, 1.8f), LightType.Point, new Color(1f, 0.45f, 0.1f), 0f, 2.5f);

            Selection.activeGameObject = rig;
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log("[Pit Stop Panic] Lighting rig added. Save the scene (Ctrl/Cmd+S). Select any light under 'LightingRig' to move it or change its colour/intensity.");
        }

        // ---------------- helpers ----------------
        static Shader LitShader()
        {
            var s = Shader.Find("Universal Render Pipeline/Lit");
            return s != null ? s : Shader.Find("Standard");
        }

        static Material MakeMat(string name, Color baseColor, Color emission, float smooth, float metal)
        {
            if (!AssetDatabase.IsValidFolder("Assets/PitStopPanic/Materials"))
                AssetDatabase.CreateFolder("Assets/PitStopPanic", "Materials");
            if (!AssetDatabase.IsValidFolder(MatFolder))
                AssetDatabase.CreateFolder("Assets/PitStopPanic/Materials", "Lighting");
            string path = MatFolder + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(LitShader());
                AssetDatabase.CreateAsset(m, path);
            }
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", baseColor);
            if (m.HasProperty("_Color")) m.SetColor("_Color", baseColor);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
            bool glow = emission.maxColorComponent > 0.001f;
            if (glow)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            else
            {
                m.DisableKeyword("_EMISSION");
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.black);
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        static Transform Group(string name, Transform parent, Vector3 localPos)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = localPos;
            return g.transform;
        }

        static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat,
                               bool keepCollider = false, Vector3? euler = null)
        {
            var g = GameObject.CreatePrimitive(type);
            g.name = name;
            g.transform.SetParent(parent, false);
            g.transform.localPosition = localPos;
            g.transform.localRotation = Quaternion.Euler(euler ?? Vector3.zero);
            g.transform.localScale = scale;
            g.GetComponent<Renderer>().sharedMaterial = mat;
            if (!keepCollider) Object.DestroyImmediate(g.GetComponent<Collider>());
            return g;
        }

        static Light AddLight(string name, Transform parent, Vector3 localPos, LightType type, Color color, float intensity, float range)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = localPos;
            var l = g.AddComponent<Light>();
            l.type = type;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
            return l;
        }
    }
}
#endif
