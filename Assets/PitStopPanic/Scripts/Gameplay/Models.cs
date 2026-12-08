using UnityEngine;

namespace PitStopPanic
{
    /// <summary>Low-poly models for tools and tyres, built from primitives. Models have no colliders.</summary>
    public static class Models
    {
        public static Color ToolColor(ToolType t)
        {
            switch (t)
            {
                case ToolType.WheelGun: return Palette.Orange;
                case ToolType.CarJack: return Palette.Red;
                case ToolType.FuelRig: return new Color(0.2f, 0.65f, 0.25f);
                case ToolType.WingKit: return new Color(0.25f, 0.45f, 0.9f);
                case ToolType.AirBlower: return new Color(0.2f, 0.85f, 0.9f);
                case ToolType.CoolantSpray: return new Color(0.75f, 0.85f, 1f);
                default: return Color.grey;
            }
        }

        /// <summary>Tool model pointing along +Z, roughly hand-sized.</summary>
        public static GameObject Tool(ToolType t, Transform parent)
        {
            var root = Shapes.Empty("Tool_" + t, parent, Vector3.zero).transform;
            var col = ToolColor(t);
            switch (t)
            {
                case ToolType.WheelGun:
                    Shapes.Cyl("Body", root, new Vector3(0, 0, 0.05f), new Vector3(0.13f, 0.14f, 0.13f), col, false, new Vector3(90, 0, 0), 0.8f, 0.3f);
                    Shapes.Cyl("Socket", root, new Vector3(0, 0, 0.24f), new Vector3(0.07f, 0.06f, 0.07f), Palette.Steel, false, new Vector3(90, 0, 0), 0.8f, 0.8f);
                    Shapes.Box("Grip", root, new Vector3(0, -0.11f, -0.02f), new Vector3(0.05f, 0.16f, 0.06f), Palette.Carbon, false);
                    Shapes.Box("Grip2", root, new Vector3(0.12f, 0, 0.02f), new Vector3(0.14f, 0.04f, 0.04f), Palette.Carbon, false);
                    break;
                case ToolType.CarJack:
                    Shapes.Box("Bar", root, new Vector3(0, 0, 0.1f), new Vector3(0.06f, 0.06f, 0.8f), col, false, null, 0.5f);
                    Shapes.Box("Handle", root, new Vector3(0, 0, -0.3f), new Vector3(0.3f, 0.04f, 0.04f), Palette.Carbon, false);
                    Shapes.Box("Lift", root, new Vector3(0, 0.03f, 0.5f), new Vector3(0.22f, 0.08f, 0.12f), Palette.Steel, false, null, 0.7f, 0.7f);
                    break;
                case ToolType.FuelRig:
                    Shapes.Box("Nozzle", root, new Vector3(0, 0, 0.08f), new Vector3(0.1f, 0.12f, 0.3f), col, false);
                    Shapes.Cyl("Tip", root, new Vector3(0, 0, 0.27f), new Vector3(0.06f, 0.06f, 0.06f), Palette.Steel, false, new Vector3(90, 0, 0), 0.8f, 0.8f);
                    Shapes.Box("Grip", root, new Vector3(0, -0.1f, 0), new Vector3(0.05f, 0.14f, 0.05f), Palette.Carbon, false);
                    Shapes.Cyl("Hose", root, new Vector3(0, 0, -0.2f), new Vector3(0.05f, 0.15f, 0.05f), Palette.Carbon, false, new Vector3(90, 0, 0));
                    break;
                case ToolType.WingKit:
                    Shapes.Box("Case", root, new Vector3(0, 0, 0.05f), new Vector3(0.28f, 0.14f, 0.18f), col, false);
                    Shapes.Box("Wrench", root, new Vector3(0, 0.1f, 0.05f), new Vector3(0.04f, 0.02f, 0.3f), Palette.Steel, false, null, 0.8f, 0.8f);
                    Shapes.Box("Latch", root, new Vector3(0, 0, 0.145f), new Vector3(0.06f, 0.04f, 0.01f), Palette.Yellow, false);
                    break;
                case ToolType.AirBlower:
                    Shapes.Cyl("Body", root, new Vector3(0, 0, 0.02f), new Vector3(0.12f, 0.12f, 0.12f), col, false, new Vector3(90, 0, 0));
                    Shapes.Cyl("Nozzle", root, new Vector3(0, 0, 0.22f), new Vector3(0.04f, 0.1f, 0.04f), Palette.Carbon, false, new Vector3(90, 0, 0));
                    Shapes.Box("Grip", root, new Vector3(0, -0.1f, -0.02f), new Vector3(0.05f, 0.14f, 0.05f), Palette.Carbon, false);
                    break;
                case ToolType.CoolantSpray:
                    Shapes.Cyl("Can", root, new Vector3(0, 0, 0), new Vector3(0.11f, 0.13f, 0.11f), col, false, null, 0.7f);
                    Shapes.Cyl("Cap", root, new Vector3(0, 0.15f, 0), new Vector3(0.07f, 0.03f, 0.07f), new Color(0.1f, 0.3f, 0.9f), false);
                    Shapes.Box("Nozzle", root, new Vector3(0, 0.17f, 0.05f), new Vector3(0.02f, 0.02f, 0.08f), Palette.Carbon, false);
                    break;
            }
            return root.gameObject;
        }

        static readonly Vector2[] TreadProfile =
        {
            new Vector2(0.236f, -0.172f), new Vector2(0.265f, -0.186f), new Vector2(0.300f, -0.191f),
            new Vector2(0.330f, -0.188f), new Vector2(0.350f, -0.178f), new Vector2(0.360f, -0.158f),
            new Vector2(0.364f, -0.110f), new Vector2(0.365f, 0f), new Vector2(0.364f, 0.110f),
            new Vector2(0.360f, 0.158f), new Vector2(0.350f, 0.178f), new Vector2(0.330f, 0.188f),
            new Vector2(0.300f, 0.191f), new Vector2(0.265f, 0.186f), new Vector2(0.236f, 0.172f)
        };

        /// <summary>
        /// Race tyre (lathed mesh) with coloured compound bands on both sidewalls, a dark rim,
        /// livery wheel covers and a gold centre-lock nut. The wheel axis is local X.
        /// Radius 0.365 m, width 0.38 m (scale 1).
        /// </summary>
        public static GameObject Tyre(Transform parent, Compound c, bool worn, float scale = 1f)
        {
            var root = Shapes.Empty("Tyre_" + c, parent, Vector3.zero).transform;
            root.localScale = Vector3.one * scale;
            var stripe = Palette.CompoundColor(c);
            if (worn) stripe = Color.Lerp(stripe, new Color(0.45f, 0.4f, 0.35f), 0.5f);

            var rubber = worn ? Mat.Get(Palette.WornRubber, 0.08f) : Mat.Get(Palette.Rubber, 0.32f);
            MeshKit.Obj("Rubber", root, MeshKit.Lathe("tyre", TreadProfile, 48), rubber, Vector3.zero);
            var band = Mat.Get(stripe, 0.4f);
            MeshKit.Obj("BandL", root, MeshKit.Lathe("bandL", new[] { new Vector2(0.272f, -0.1935f), new Vector2(0.318f, -0.1935f) }, 48), band, Vector3.zero);
            MeshKit.Obj("BandR", root, MeshKit.Lathe("bandR", new[] { new Vector2(0.318f, 0.1935f), new Vector2(0.272f, 0.1935f) }, 48), band, Vector3.zero);
            // rim lip + barrel
            var rim = Mat.Get(new Color(0.16f, 0.16f, 0.18f), 0.75f, 0.85f);
            MeshKit.Obj("RimL", root, MeshKit.Lathe("rimL", new[] { new Vector2(0.200f, -0.176f), new Vector2(0.240f, -0.176f) }, 40), rim, Vector3.zero);
            MeshKit.Obj("RimR", root, MeshKit.Lathe("rimR", new[] { new Vector2(0.240f, 0.176f), new Vector2(0.200f, 0.176f) }, 40), rim, Vector3.zero);
            // wheel covers (carbon with a teal ring)
            var cover = Mat.Get(Palette.Carbon * 1.6f, 0.8f, 0.2f, Tex.Carbon, 2f, 2f);
            MeshKit.Obj("CoverL", root, MeshKit.Lathe("coverL", new[] { new Vector2(0.0f, -0.174f), new Vector2(0.205f, -0.174f) }, 40), cover, Vector3.zero);
            MeshKit.Obj("CoverR", root, MeshKit.Lathe("coverR", new[] { new Vector2(0.205f, 0.174f), new Vector2(0.0f, 0.174f) }, 40), cover, Vector3.zero);
            var ring = Mat.Get(Palette.Teal, 0.8f, 0.3f);
            MeshKit.Obj("RingL", root, MeshKit.Lathe("ringL", new[] { new Vector2(0.150f, -0.1755f), new Vector2(0.175f, -0.1755f) }, 40), ring, Vector3.zero);
            MeshKit.Obj("RingR", root, MeshKit.Lathe("ringR", new[] { new Vector2(0.175f, 0.1755f), new Vector2(0.150f, 0.1755f) }, 40), ring, Vector3.zero);
            // orange accent bar across both covers (makes the spin visible)
            Shapes.Box("Accent", root, Vector3.zero, new Vector3(0.352f, 0.028f, 0.27f), Palette.Orange, false);
            Shapes.Cyl("Nut", root, Vector3.zero, new Vector3(0.085f, 0.192f, 0.085f), Palette.Gold, false, new Vector3(0, 0, 90), 0.85f, 0.9f);
            return root.gameObject;
        }
    }
}
