using System.Collections.Generic;
using UnityEngine;

namespace PitStopPanic
{
    /// <summary>Team livery and UI colours (fictional "Volta Racing" team).</summary>
    public static class Palette
    {
        public static readonly Color Teal = new Color(0.00f, 0.55f, 0.60f);
        public static readonly Color Orange = new Color(1.00f, 0.45f, 0.05f);
        public static readonly Color Carbon = new Color(0.08f, 0.08f, 0.09f);
        public static readonly Color White = new Color(0.92f, 0.92f, 0.92f);
        public static readonly Color Rubber = new Color(0.07f, 0.07f, 0.07f);
        public static readonly Color WornRubber = new Color(0.22f, 0.19f, 0.17f);
        public static readonly Color Steel = new Color(0.62f, 0.64f, 0.67f);
        public static readonly Color Gold = new Color(0.85f, 0.68f, 0.20f);
        public static readonly Color Concrete = new Color(0.55f, 0.55f, 0.53f);
        public static readonly Color Asphalt = new Color(0.17f, 0.17f, 0.18f);
        public static readonly Color GarageFloor = new Color(0.38f, 0.40f, 0.43f);
        public static readonly Color Wall = new Color(0.80f, 0.81f, 0.83f);
        public static readonly Color Yellow = new Color(1.00f, 0.82f, 0.10f);
        public static readonly Color Red = new Color(0.90f, 0.12f, 0.10f);
        public static readonly Color Green = new Color(0.15f, 0.80f, 0.30f);
        public static readonly Color Skin = new Color(0.85f, 0.65f, 0.50f);

        public static Color CompoundColor(Compound c)
        {
            switch (c)
            {
                case Compound.Soft: return new Color(0.95f, 0.10f, 0.12f);
                case Compound.Medium: return new Color(1.00f, 0.84f, 0.05f);
                case Compound.Hard: return new Color(0.95f, 0.95f, 0.95f);
                default: return Color.grey;
            }
        }
    }

    /// <summary>
    /// Creates materials at runtime by copying the render pipeline's default material
    /// (Built-in Standard or URP Lit), so colours work in every pipeline and in builds
    /// without any material assets.
    /// </summary>
    public static class Mat
    {
        static Material _base, _particle;
        static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();

        /// <summary>
        /// The material every runtime material is copied from.
        /// 1. Resources/PitStopBaseMaterial.mat - a saved URP Lit material. Because it is an asset in a
        ///    Resources folder, Unity always includes it (and its shader) in the standalone build.
        ///    The build menu creates it automatically before building.
        /// 2. The URP Lit shader, if that is available.
        /// 3. The default material of a primitive cube (works in the editor).
        /// Without (1), runtime materials can render bright pink in a build because their shader is stripped.
        /// </summary>
        static Material Base
        {
            get
            {
                if (_base == null) _base = Resources.Load<Material>("PitStopBaseMaterial");
                if (_base == null)
                {
                    var lit = Shader.Find("Universal Render Pipeline/Lit");
                    if (lit != null) _base = new Material(lit);
                }
                if (_base == null)
                {
                    var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    _base = g.GetComponent<Renderer>().sharedMaterial;
                    Object.Destroy(g);
                }
                return _base;
            }
        }

        public static Material Get(Color c, float smoothness = 0.35f, float metallic = 0f)
        {
            string key = c.ToString("F3") + smoothness.ToString("F2") + metallic.ToString("F2");
            if (Cache.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Base) { name = "PSP_" + key };
            SetColor(m, c);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            Cache[key] = m;
            return m;
        }

        /// <summary>Textured variant (texture tinted by colour, tiled).</summary>
        public static Material Get(Color c, float smoothness, float metallic, Texture2D tex, float tileX, float tileY)
        {
            string key = c.ToString("F3") + smoothness.ToString("F2") + metallic.ToString("F2") + (tex != null ? tex.name : "") + tileX.ToString("F1") + tileY.ToString("F1");
            if (Cache.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Get(c, smoothness, metallic)) { name = "PSP_T_" + key };
            if (tex != null)
            {
                var scale = new Vector2(tileX, tileY);
                if (m.HasProperty("_BaseMap")) { m.SetTexture("_BaseMap", tex); m.SetTextureScale("_BaseMap", scale); }
                if (m.HasProperty("_MainTex")) { m.SetTexture("_MainTex", tex); m.SetTextureScale("_MainTex", scale); }
            }
            Cache[key] = m;
            return m;
        }

        /// <summary>
        /// Unlit glowing material (light strips, screens, hot brakes). Uses "Sprites/Default", which is always
        /// included in builds; colours above 1 bloom when URP post-processing is active.
        /// </summary>
        public static Material Glow(Color c, float intensity = 1.6f)
        {
            string key = "glow" + c.ToString("F3") + intensity.ToString("F2");
            if (Cache.TryGetValue(key, out var m) && m != null) return m;
            var sh = Shader.Find("Sprites/Default");
            m = sh != null ? new Material(sh) : new Material(Get(c));
            m.name = "PSP_" + key;
            var hdr = new Color(c.r * intensity, c.g * intensity, c.b * intensity, 1f);
            if (m.HasProperty("_Color")) m.SetColor("_Color", hdr);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", hdr);
            Cache[key] = m;
            return m;
        }

        public static void SetColor(Material m, Color c)
        {
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        }

        public static Color GetColor(Material m)
        {
            if (m.HasProperty("_BaseColor")) return m.GetColor("_BaseColor");
            if (m.HasProperty("_Color")) return m.GetColor("_Color");
            return Color.white;
        }

        /// <summary>Unlit vertex-coloured material for particles ("Sprites/Default" is always included in builds).</summary>
        public static Material Particle
        {
            get
            {
                if (_particle == null)
                {
                    var sh = Shader.Find("Sprites/Default");
                    _particle = sh != null ? new Material(sh) : new Material(Base);
                }
                return _particle;
            }
        }
    }

    /// <summary>Procedural textures generated once at start-up (no image files needed).</summary>
    public static class Tex
    {
        static readonly Dictionary<string, Texture2D> Cache = new Dictionary<string, Texture2D>();

        static Texture2D Make(string name, int w, int h, System.Func<int, int, Color> f)
        {
            if (Cache.TryGetValue(name, out var t) && t != null) return t;
            t = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = name, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++) px[y * w + x] = f(x, y);
            t.SetPixels(px);
            t.Apply(true);
            return Cache[name] = t;
        }

        static float Hash(int x, int y) { unchecked { int n = x * 374761393 + y * 668265263; n = (n ^ (n >> 13)) * 1274126177; return ((n ^ (n >> 16)) & 0xffff) / 65535f; } }

        /// <summary>2x2 twill carbon-fibre weave (use with a dark tint).</summary>
        public static Texture2D Carbon => Make("carbon", 128, 128, (x, y) =>
        {
            int cx = x / 8, cy = y / 8;
            bool warp = ((cx + cy) & 1) == 0;
            float u = warp ? (x % 8) / 8f : (y % 8) / 8f;
            float v = 0.55f + 0.45f * Mathf.Sin(u * Mathf.PI);
            return new Color(v, v, v, 1f);
        });

        /// <summary>Epoxy garage floor tiles with grout lines and subtle mottling.</summary>
        public static Texture2D FloorTiles => Make("floor", 256, 256, (x, y) =>
        {
            bool grout = (x % 128) < 2 || (y % 128) < 2;
            float n = 0.92f + 0.08f * Mathf.PerlinNoise(x * 0.05f, y * 0.05f) + 0.04f * (Hash(x, y) - 0.5f);
            float v = grout ? 0.55f : n;
            return new Color(v, v, v, 1f);
        });

        /// <summary>Speckled asphalt.</summary>
        public static Texture2D Asphalt => Make("asphalt", 256, 256, (x, y) =>
        {
            float v = 0.8f + 0.25f * (Hash(x, y) - 0.5f) + 0.15f * (Mathf.PerlinNoise(x * 0.03f, y * 0.03f) - 0.5f);
            return new Color(v, v, v * 1.02f, 1f);
        });

        /// <summary>Concrete with stains.</summary>
        public static Texture2D Concrete => Make("concrete", 256, 256, (x, y) =>
        {
            float v = 0.85f + 0.1f * (Mathf.PerlinNoise(x * 0.02f, y * 0.02f) - 0.5f) + 0.06f * (Hash(x, y) - 0.5f);
            return new Color(v, v, v, 1f);
        });

        /// <summary>A grandstand full of spectators (random coloured dots).</summary>
        public static Texture2D Crowd => Make("crowd", 256, 64, (x, y) =>
        {
            int cx = x / 3, cy = y / 4;
            float h = Hash(cx, cy);
            if ((x % 3 == 2) || (y % 4 == 3) || h < 0.12f) return new Color(0.12f, 0.12f, 0.14f, 1f);
            return Color.HSVToRGB(Hash(cx + 7, cy * 3), 0.35f + 0.5f * Hash(cx, cy + 9), 0.55f + 0.45f * h);
        });

        /// <summary>Red/white kerb stripes.</summary>
        public static Texture2D Kerb => Make("kerb", 64, 8, (x, y) => (x / 16) % 2 == 0 ? new Color(0.85f, 0.1f, 0.1f) : Color.white);

        /// <summary>Corrugated metal ceiling panels.</summary>
        public static Texture2D Panels => Make("panels", 128, 128, (x, y) =>
        {
            float v = 0.8f + 0.15f * Mathf.Sin(x * Mathf.PI / 8f) - ((y % 64) < 2 ? 0.3f : 0f);
            return new Color(v, v, v, 1f);
        });

        /// <summary>Telemetry screen: grid + traces.</summary>
        public static Texture2D Telemetry => Make("telemetry", 128, 64, (x, y) =>
        {
            float bg = ((x % 16) == 0 || (y % 16) == 0) ? 0.25f : 0.08f;
            float trace1 = 32f + 18f * Mathf.Sin(x * 0.12f) + 6f * Mathf.Sin(x * 0.5f);
            float trace2 = 20f + 10f * Mathf.Sin(x * 0.07f + 1f);
            if (Mathf.Abs(y - trace1) < 1.2f) return new Color(0.2f, 1f, 0.5f, 1f);
            if (Mathf.Abs(y - trace2) < 1.2f) return new Color(1f, 0.55f, 0.1f, 1f);
            return new Color(bg * 0.5f, bg, bg * 1.2f, 1f);
        });
    }

    /// <summary>Helpers that build the low-poly world out of Unity primitives.</summary>
    public static class Shapes
    {
        public static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale,
            Color color, bool collider = true, Vector3? euler = null, float smooth = 0.35f, float metal = 0f)
        {
            var g = GameObject.CreatePrimitive(type);
            g.name = name;
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localRotation = Quaternion.Euler(euler ?? Vector3.zero);
            g.transform.localScale = scale;
            g.GetComponent<Renderer>().sharedMaterial = Mat.Get(color, smooth, metal);
            if (!collider) Object.Destroy(g.GetComponent<Collider>());
            return g;
        }

        public static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 scale, Color color,
            bool collider = true, Vector3? euler = null, float smooth = 0.35f, float metal = 0f)
            => Prim(PrimitiveType.Cube, name, parent, pos, scale, color, collider, euler, smooth, metal);

        public static GameObject Cyl(string name, Transform parent, Vector3 pos, Vector3 scale, Color color,
            bool collider = true, Vector3? euler = null, float smooth = 0.35f, float metal = 0f)
            => Prim(PrimitiveType.Cylinder, name, parent, pos, scale, color, collider, euler, smooth, metal);

        public static GameObject Ball(string name, Transform parent, Vector3 pos, float size, Color color,
            bool collider = true, float smooth = 0.5f)
            => Prim(PrimitiveType.Sphere, name, parent, pos, Vector3.one * size, color, collider, null, smooth);

        public static GameObject Capsule(string name, Transform parent, Vector3 pos, Vector3 scale, Color color,
            bool collider = true)
            => Prim(PrimitiveType.Capsule, name, parent, pos, scale, color, collider);

        public static GameObject Empty(string name, Transform parent, Vector3 pos, Vector3? euler = null)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localRotation = Quaternion.Euler(euler ?? Vector3.zero);
            return g;
        }

        /// <summary>Invisible wall that keeps the player inside the play area.</summary>
        public static void Blocker(Transform parent, Vector3 center, Vector3 size)
        {
            var g = new GameObject("Blocker");
            g.transform.SetParent(parent, false);
            g.transform.localPosition = center;
            g.AddComponent<BoxCollider>().size = size;
        }

        /// <summary>Removes every collider below root (used for visual-only models).</summary>
        public static void StripColliders(GameObject root)
        {
            foreach (var c in root.GetComponentsInChildren<Collider>()) Object.Destroy(c);
        }

        /// <summary>
        /// Solid 3D sign lettering (see BlockFont). charSize keeps the old TextMesh scale:
        /// letters are charSize x 3.5 metres tall. Faces -Z unless rotated by euler.
        /// </summary>
        public static GameObject Label(string text, Transform parent, Vector3 pos, float charSize, Color color, Vector3 euler)
        {
            var g = MeshKit.Obj("Label_" + text, parent, BlockFont.Build(text, charSize * 3.5f), Mat.Get(color, 0.45f), pos, euler);
            g.layer = 2; // never blocks interaction rays
            return g;
        }
    }
}