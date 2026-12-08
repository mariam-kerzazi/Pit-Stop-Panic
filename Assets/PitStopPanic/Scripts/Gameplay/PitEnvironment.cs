using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PitStopPanic
{
    /// <summary>
    /// Builds the 3D pit garage, pit lane, pit wall, circuit surroundings, crew and lighting.
    /// World layout: garage interior x[-8,8] z[-8,0]; pit box in front of it (car at z=1.8 facing +X);
    /// pit wall at z=6.7; track, barriers and grandstand beyond.
    /// </summary>
    public static class PitEnvironment
    {
        public static readonly Vector3 CarPosition = new Vector3(0f, 0f, 1.8f);
        public const float CarYaw = 90f;
        public static readonly Vector3 PlayerStart = new Vector3(0f, 0.05f, -3.2f);

        static Material M(Color c, float smooth = 0.4f, float metal = 0f) => Mat.Get(c, smooth, metal);
        static void SetMat(GameObject g, Material m) => g.GetComponent<Renderer>().sharedMaterial = m;

        public static ReleaseLever Build(Transform root, Dictionary<ToolType, ToolPickup> tools)
        {
            var env = Shapes.Empty("Environment", root, Vector3.zero).transform;
            Lighting(env);
            Ground(env);
            Garage(env);
            Ceiling(env);
            Bench(env, tools);
            TyreStacks(env);
            Props(env);
            PitWall(env);
            Surroundings(env);
            Crew(env);

            var leverGo = Shapes.Empty("ReleaseLever", env, new Vector3(4.2f, 0f, 5.9f));
            var lever = leverGo.AddComponent<ReleaseLever>();
            lever.Build();
            return lever;
        }

        // ------------------------------------------------------------------ lighting
        static void Lighting(Transform env)
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.70f, 0.82f);
            RenderSettings.ambientEquatorColor = new Color(0.50f, 0.50f, 0.52f);
            RenderSettings.ambientGroundColor = new Color(0.26f, 0.24f, 0.22f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.66f, 0.74f, 0.84f);
            RenderSettings.fogStartDistance = 50f;
            RenderSettings.fogEndDistance = 220f;

            var sun = Shapes.Empty("Sun", env, Vector3.zero, new Vector3(42f, -38f, 0f)).AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.25f;
            sun.color = new Color(1f, 0.95f, 0.86f);
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;
            RenderSettings.sun = sun;

            Vector3[] lamps = { new Vector3(-4.5f, 4.0f, -5f), new Vector3(4.5f, 4.0f, -5f), new Vector3(-4.5f, 4.0f, -1.8f), new Vector3(4.5f, 4.0f, -1.8f) };
            foreach (var p in lamps)
            {
                var l = Shapes.Empty("GarageLight", env, p).AddComponent<Light>();
                l.type = LightType.Point;
                l.range = 10f;
                l.intensity = 1.8f;
                l.color = new Color(1f, 0.97f, 0.92f);
            }
            var pitLight = Shapes.Empty("PitBoxLight", env, new Vector3(0, 6f, 2.2f), new Vector3(90, 0, 0)).AddComponent<Light>();
            pitLight.type = LightType.Spot;
            pitLight.spotAngle = 85f;
            pitLight.range = 12f;
            pitLight.intensity = 2.2f;
            pitLight.shadows = LightShadows.Soft;

            // Reflection probe so the glossy paint, visors and floor pick up their surroundings.
            var probeGo = Shapes.Empty("ReflectionProbe", env, new Vector3(0, 2.2f, 0f));
            var probe = probeGo.AddComponent<ReflectionProbe>();
            probe.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime;
            probe.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.ViaScripting;
            probe.timeSlicingMode = UnityEngine.Rendering.ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            probe.size = new Vector3(40f, 14f, 30f);
            probe.resolution = 256;
            probe.boxProjection = false;
            probeGo.AddComponent<ProbeRefresher>();
        }

        // ------------------------------------------------------------------ ground
        static void Ground(Transform env)
        {
            var asphalt = Mat.Get(new Color(0.24f, 0.24f, 0.25f), 0.25f, 0f, Tex.Asphalt, 40f, 14f);
            SetMat(Shapes.Box("Asphalt", env, new Vector3(0, -0.05f, 10f), new Vector3(140f, 0.1f, 44f), Palette.Asphalt), asphalt);
            var floor = Mat.Get(new Color(0.42f, 0.44f, 0.47f), 0.72f, 0f, Tex.FloorTiles, 8f, 4f);
            SetMat(Shapes.Box("GarageFloor", env, new Vector3(0, -0.035f, -4f), new Vector3(16f, 0.1f, 8f), Palette.GarageFloor), floor);

            // team logo painted on the garage floor
            Shapes.Cyl("LogoRing", env, new Vector3(0, 0.016f, -4.6f), new Vector3(2.6f, 0.002f, 2.6f), Palette.Orange, false, null, 0.7f);
            Shapes.Cyl("LogoDisc", env, new Vector3(0, 0.018f, -4.6f), new Vector3(2.35f, 0.002f, 2.35f), Palette.Teal, false, null, 0.7f);
            Shapes.Box("LogoV1", env, new Vector3(-0.28f, 0.02f, -4.6f), new Vector3(0.18f, 0.002f, 1.5f), Color.white, false, new Vector3(0, -18, 0));
            Shapes.Box("LogoV2", env, new Vector3(0.28f, 0.02f, -4.6f), new Vector3(0.18f, 0.002f, 1.5f), Color.white, false, new Vector3(0, 18, 0));

            // hazard stripes along the garage threshold
            for (int i = 0; i < 32; i++)
                Shapes.Box("Hazard", env, new Vector3(-7.75f + i * 0.5f, 0.017f, -0.15f), new Vector3(0.25f, 0.003f, 0.22f), i % 2 == 0 ? Palette.Yellow : Color.black, false, new Vector3(0, 35, 0));

            // painted pit box with the team colour, outline and car number
            Shapes.Box("PitBoxPaint", env, new Vector3(0, 0.006f, 1.8f), new Vector3(6.6f, 0.004f, 2.8f), new Color(0.0f, 0.28f, 0.31f), false, null, 0.35f);
            Color y = Palette.Yellow;
            Shapes.Box("BoxLineA", env, new Vector3(0, 0.012f, 0.4f), new Vector3(6.7f, 0.006f, 0.1f), y, false);
            Shapes.Box("BoxLineB", env, new Vector3(0, 0.012f, 3.2f), new Vector3(6.7f, 0.006f, 0.1f), y, false);
            Shapes.Box("BoxLineC", env, new Vector3(-3.3f, 0.012f, 1.8f), new Vector3(0.1f, 0.006f, 2.9f), y, false);
            Shapes.Box("BoxLineD", env, new Vector3(3.3f, 0.012f, 1.8f), new Vector3(0.1f, 0.006f, 2.9f), y, false);
            Shapes.Box("FastLaneLine", env, new Vector3(0, 0.012f, 4.3f), new Vector3(140f, 0.006f, 0.12f), Palette.White, false);
            foreach (var x in new[] { -1.3f, 1.6f })
                foreach (var z in new[] { 0.75f, 2.85f })
                    Shapes.Box("WheelMark", env, new Vector3(x, 0.013f, z), new Vector3(0.5f, 0.006f, 0.06f), Palette.White, false);
            Shapes.Label("27", env, new Vector3(-2.7f, 0.02f, 1.8f), 0.12f, Palette.Yellow, new Vector3(90, 90, 0));
        }

        // ------------------------------------------------------------------ garage shell
        static void Garage(Transform env)
        {
            var wallUpper = M(Palette.Wall, 0.3f);
            var wallLower = M(new Color(0.18f, 0.19f, 0.21f), 0.55f, 0.2f);
            // walls: dark lower panels, light upper panels
            SetMat(Shapes.Box("BackWall", env, new Vector3(0, 2.3f, -8.15f), new Vector3(16.6f, 4.6f, 0.3f), Palette.Wall), wallUpper);
            SetMat(Shapes.Box("LeftWall", env, new Vector3(-8.15f, 2.3f, -4f), new Vector3(0.3f, 4.6f, 8.3f), Palette.Wall), wallUpper);
            SetMat(Shapes.Box("RightWall", env, new Vector3(8.15f, 2.3f, -4f), new Vector3(0.3f, 4.6f, 8.3f), Palette.Wall), wallUpper);
            SetMat(Shapes.Box("BackLower", env, new Vector3(0, 0.6f, -7.99f), new Vector3(16f, 1.2f, 0.02f), Palette.Carbon, false), wallLower);
            SetMat(Shapes.Box("LeftLower", env, new Vector3(-7.99f, 0.6f, -4f), new Vector3(0.02f, 1.2f, 8f), Palette.Carbon, false), wallLower);
            SetMat(Shapes.Box("RightLower", env, new Vector3(7.99f, 0.6f, -4f), new Vector3(0.02f, 1.2f, 8f), Palette.Carbon, false), wallLower);
            Shapes.Box("StripeL", env, new Vector3(-7.98f, 1.25f, -4f), new Vector3(0.02f, 0.1f, 8f), Palette.Orange, false, null, 0.8f);
            Shapes.Box("StripeR", env, new Vector3(7.98f, 1.25f, -4f), new Vector3(0.02f, 0.1f, 8f), Palette.Orange, false, null, 0.8f);
            Shapes.Box("StripeB", env, new Vector3(0f, 1.25f, -7.98f), new Vector3(16f, 0.1f, 0.02f), Palette.Orange, false, null, 0.8f);

            // front header with an LED strip and the team name
            Shapes.Box("Header", env, new Vector3(0, 4.15f, 0.05f), new Vector3(16.6f, 1.0f, 0.3f), Palette.Teal, true, null, 0.7f, 0.2f);
            SetMat(Shapes.Box("HeaderLED", env, new Vector3(0, 3.66f, 0.21f), new Vector3(16.4f, 0.04f, 0.02f), Color.white, false), Mat.Glow(new Color(0.5f, 0.95f, 1f), 2.2f));
            Shapes.Label("VOLTA RACING", env, new Vector3(0, 4.15f, 0.22f), 0.12f, Color.white, new Vector3(0, 180, 0));

            // back-wall banner with a logo
            Shapes.Box("Banner", env, new Vector3(0, 3.35f, -7.97f), new Vector3(8f, 1.3f, 0.04f), Palette.Teal, false, null, 0.6f);
            Shapes.Box("BannerEdge", env, new Vector3(0, 2.68f, -7.95f), new Vector3(8f, 0.06f, 0.04f), Palette.Orange, false);
            Shapes.Cyl("BannerLogo", env, new Vector3(-3.2f, 3.35f, -7.93f), new Vector3(0.9f, 0.01f, 0.9f), Palette.Orange, false, new Vector3(90, 0, 0));
            Shapes.Label("V", env, new Vector3(-3.2f, 3.35f, -7.9f), 0.15f, Color.white, new Vector3(0, 180, 0));
            Shapes.Label("VOLTA RACING  #27", env, new Vector3(0.5f, 3.35f, -7.93f), 0.09f, Color.white, new Vector3(0, 180, 0));

            // telemetry screens (glowing) on the left wall
            var screenMat = Mat.Get(Color.white, 0.9f, 0f, Tex.Telemetry, 1f, 1f);
            for (int i = 0; i < 3; i++)
            {
                float z = -6.2f + i * 1.9f;
                Shapes.Box("ScreenFrame", env, new Vector3(-7.95f, 2.4f, z), new Vector3(0.08f, 1.0f, 1.6f), Palette.Carbon, true, null, 0.8f);
                var scr = Shapes.Box("Screen", env, new Vector3(-7.905f, 2.4f, z), new Vector3(0.01f, 0.86f, 1.46f), Color.white, false);
                SetMat(scr, screenMat);
            }
            // invisible play-area limits (pit lane ends)
            Shapes.Blocker(env, new Vector3(-11.5f, 2f, 3.3f), new Vector3(1f, 4f, 7f));
            Shapes.Blocker(env, new Vector3(11.5f, 2f, 3.3f), new Vector3(1f, 4f, 7f));
        }

        static void Ceiling(Transform env)
        {
            SetMat(Shapes.Box("Ceiling", env, new Vector3(0, 4.7f, -4f), new Vector3(16.6f, 0.2f, 8.3f), Palette.Wall),
                Mat.Get(new Color(0.42f, 0.44f, 0.47f), 0.4f, 0.4f, Tex.Panels, 10f, 5f));
            // light fixtures with glowing tubes
            var glow = Mat.Glow(new Color(1f, 0.98f, 0.92f), 2.4f);
            for (int r = 0; r < 2; r++)
                for (int c = 0; c < 3; c++)
                {
                    var p = new Vector3(-5f + c * 5f, 4.45f, -5.6f + r * 3.4f);
                    Shapes.Box("Fixture", env, p, new Vector3(2.6f, 0.08f, 0.35f), new Color(0.25f, 0.25f, 0.27f), false, null, 0.6f, 0.6f);
                    SetMat(Shapes.Box("Tube", env, p + new Vector3(0, -0.05f, -0.08f), new Vector3(2.4f, 0.03f, 0.05f), Color.white, false), glow);
                    SetMat(Shapes.Box("Tube", env, p + new Vector3(0, -0.05f, 0.08f), new Vector3(2.4f, 0.03f, 0.05f), Color.white, false), glow);
                }
            // cable trays
            for (int i = 0; i < 2; i++)
                Shapes.Box("CableTray", env, new Vector3(-6f + i * 12f, 4.35f, -4f), new Vector3(0.3f, 0.06f, 8f), Palette.Steel, false, null, 0.6f, 0.7f);

            // overhead service boom reaching over the car, with air lines dropping to each wheel
            var steel = M(new Color(0.55f, 0.57f, 0.6f), 0.6f, 0.8f);
            SetMat(Shapes.Box("BoomArm", env, new Vector3(0.15f, 4.05f, 0.9f), new Vector3(0.22f, 0.22f, 2.4f), Palette.Steel, false), steel);
            SetMat(Shapes.Box("Boom", env, new Vector3(0.15f, 3.9f, 1.8f), new Vector3(5.4f, 0.18f, 0.25f), Palette.Steel, false), steel);
            Shapes.Box("BoomStripe", env, new Vector3(0.15f, 3.9f, 1.66f), new Vector3(5.4f, 0.06f, 0.01f), Palette.Orange, false);
            var hose = M(new Color(0.1f, 0.1f, 0.1f), 0.5f);
            var pts = new[] { new Vector3(-1.3f, 0, 0.75f), new Vector3(1.6f, 0, 0.75f), new Vector3(-1.3f, 0, 2.85f), new Vector3(1.6f, 0, 2.85f) };
            for (int i = 0; i < pts.Length; i++)
            {
                var w = pts[i];
                float outward = w.z < 1.8f ? -0.25f : 0.25f;
                var path = MeshKit.Smooth(new[] { new Vector3(w.x, 3.82f, 1.8f), new Vector3(w.x, 3.1f, 1.8f + outward), new Vector3(w.x + 0.1f, 2.2f, w.z + outward * 1.4f), new Vector3(w.x, 1.75f, w.z + outward * 1.8f) });
                MeshKit.Obj("AirLine", env, MeshKit.Tube("airline" + i, path, 0.025f, 8), hose, Vector3.zero);
                Shapes.Cyl("Coupling", env, path[path.Length - 1], new Vector3(0.07f, 0.05f, 0.07f), Palette.Yellow, false, null, 0.7f, 0.6f);
            }
        }

        // ------------------------------------------------------------------ tools & tyres
        static void Bench(Transform env, Dictionary<ToolType, ToolPickup> tools)
        {
            Shapes.Box("Workbench", env, new Vector3(-1f, 0.45f, -7.45f), new Vector3(10.5f, 0.9f, 1.0f), new Color(0.75f, 0.12f, 0.1f), true, null, 0.7f, 0.3f);
            for (int i = 0; i < 7; i++)
            {
                float x = -5.6f + i * 1.53f;
                Shapes.Box("DrawerLine", env, new Vector3(x, 0.45f, -6.945f), new Vector3(0.02f, 0.85f, 0.01f), new Color(0.3f, 0.05f, 0.05f), false);
                Shapes.Box("Handle", env, new Vector3(x + 0.75f, 0.7f, -6.94f), new Vector3(0.9f, 0.025f, 0.02f), Palette.Steel, false, null, 0.8f, 0.9f);
                Shapes.Box("Handle", env, new Vector3(x + 0.75f, 0.35f, -6.94f), new Vector3(0.9f, 0.025f, 0.02f), Palette.Steel, false, null, 0.8f, 0.9f);
            }
            Shapes.Box("BenchTop", env, new Vector3(-1f, 0.91f, -7.45f), new Vector3(10.6f, 0.04f, 1.05f), Palette.Steel, false, null, 0.75f, 0.6f);
            Shapes.Box("Pegboard", env, new Vector3(-1f, 1.9f, -7.95f), new Vector3(10.5f, 1.8f, 0.06f), new Color(0.22f, 0.23f, 0.25f), false, null, 0.5f, 0.3f);
            SetMat(Shapes.Box("BenchLight", env, new Vector3(-1f, 2.85f, -7.85f), new Vector3(10.2f, 0.04f, 0.05f), Color.white, false), Mat.Glow(Color.white, 1.8f));
            Shapes.Label("TOOLS", env, new Vector3(-1f, 2.6f, -7.9f), 0.08f, Color.white, new Vector3(0, 180, 0));

            ToolType[] order = { ToolType.CarJack, ToolType.WheelGun, ToolType.FuelRig, ToolType.WingKit, ToolType.AirBlower, ToolType.CoolantSpray };
            for (int i = 0; i < order.Length; i++)
            {
                float x = -5.4f + i * 1.75f;
                var go = Shapes.Empty("Tool_" + order[i], env, new Vector3(x, 0.98f, -7.35f));
                var pick = go.AddComponent<ToolPickup>();
                pick.Init(order[i]);
                tools[order[i]] = pick;
                Shapes.Box("ToolTag", env, new Vector3(x, 1.55f, -7.9f), new Vector3(1.4f, 0.3f, 0.02f), Models.ToolColor(order[i]), false, null, 0.6f);
                Shapes.Label(Names.Tool(order[i]).ToUpper(), env, new Vector3(x, 1.55f, -7.88f), 0.028f, Palette.Carbon, new Vector3(0, 180, 0));
            }
        }

        static void TyreStacks(Transform env)
        {
            Compound[] cs = { Compound.Soft, Compound.Medium, Compound.Hard };
            for (int i = 0; i < 3; i++)
            {
                var pos = new Vector3(4.6f + i * 1.25f, 0f, -2.4f);
                var go = Shapes.Empty("TyreStack_" + cs[i], env, pos);
                go.AddComponent<TyreStack>().Init(cs[i]);
                Shapes.Box("Sign", env, pos + new Vector3(0, 1.95f, 0), new Vector3(0.9f, 0.28f, 0.03f), Palette.CompoundColor(cs[i]), false, null, 0.6f);
                Shapes.Label(Names.Tyre(cs[i]), env, pos + new Vector3(0, 1.95f, 0.02f), 0.04f, cs[i] == Compound.Hard ? Palette.Carbon : Color.white, new Vector3(0, 180, 0));
            }
            Shapes.Label("NEW TYRES", env, new Vector3(5.85f, 2.4f, -2.4f), 0.06f, Color.white, new Vector3(0, 180, 0));
        }

        static void Props(Transform env)
        {
            // rolling tool chests on the left wall
            for (int i = 0; i < 3; i++)
            {
                var p = new Vector3(-7.45f, 0.6f, -1.2f - i * 1.0f);
                Shapes.Box("Chest", env, p, new Vector3(0.7f, 1.1f, 0.92f), Palette.Red, true, null, 0.75f, 0.3f);
                for (int d = 0; d < 4; d++)
                    Shapes.Box("Drawer", env, p + new Vector3(0.352f, -0.38f + d * 0.25f, 0), new Vector3(0.01f, 0.02f, 0.6f), Palette.Steel, false, null, 0.8f, 0.9f);
                Shapes.Box("ChestTop", env, p + new Vector3(0, 0.56f, 0), new Vector3(0.72f, 0.03f, 0.94f), Palette.Carbon, false, null, 0.6f);
            }
            // tyre-warmer rack with blanketed tyres
            var blanket = M(new Color(0.45f, 0.06f, 0.08f), 0.25f);
            Shapes.Box("WarmerRack", env, new Vector3(5.8f, 0.55f, -5.4f), new Vector3(3.6f, 0.05f, 0.9f), Palette.Steel, true, null, 0.6f, 0.8f);
            for (int i = 0; i < 4; i++)
            {
                var b = Shapes.Cyl("BlanketTyre", env, new Vector3(4.45f + i * 0.9f, 0.95f, -5.4f), new Vector3(0.76f, 0.2f, 0.76f), Color.red, false, new Vector3(0, 0, 90));
                SetMat(b, blanket);
                Shapes.Cyl("Band", env, new Vector3(4.45f + i * 0.9f, 0.95f, -5.4f), new Vector3(0.78f, 0.05f, 0.78f), Color.black, false, new Vector3(0, 0, 90));
                SetMat(Shapes.Box("Led", env, new Vector3(4.45f + i * 0.9f, 1.36f, -5.0f), new Vector3(0.05f, 0.05f, 0.02f), Color.green, false), Mat.Glow(Palette.Green, 2f));
            }
            for (int i = 0; i < 2; i++)
                Shapes.Box("RackLeg", env, new Vector3(4.1f + i * 3.4f, 0.27f, -5.4f), new Vector3(0.06f, 0.55f, 0.8f), Palette.Steel, false, null, 0.6f, 0.8f);
            // fuel rig drums and an extinguisher
            Shapes.Cyl("Drum", env, new Vector3(7.4f, 0.45f, -7.3f), new Vector3(0.6f, 0.45f, 0.6f), Palette.Teal, true, null, 0.7f, 0.3f);
            Shapes.Cyl("Drum", env, new Vector3(6.6f, 0.45f, -7.4f), new Vector3(0.6f, 0.45f, 0.6f), Palette.Orange, true, null, 0.7f, 0.3f);
            Shapes.Cyl("Extinguisher", env, new Vector3(-7.6f, 0.35f, -6.9f), new Vector3(0.18f, 0.32f, 0.18f), Palette.Red, true, null, 0.85f);
            // spare front wings on wall hooks
            for (int i = 0; i < 2; i++)
                MeshKit.Obj("SpareWing", env, MeshKit.Airfoil("fwMain", 1.9f, 0.42f, 0.11f), Mat.Get(Palette.Orange, 0.88f, 0.3f),
                    new Vector3(-7.85f, 3.0f + i * 0.5f, -4.6f), new Vector3(90, 90, 0));
        }

        // ------------------------------------------------------------------ pit wall
        static void PitWall(Transform env)
        {
            var concrete = Mat.Get(Palette.Concrete, 0.2f, 0f, Tex.Concrete, 30f, 1f);
            SetMat(Shapes.Box("PitWall", env, new Vector3(0, 0.55f, 6.7f), new Vector3(140f, 1.1f, 0.4f), Palette.Concrete), concrete);
            Shapes.Box("PitWallTop", env, new Vector3(0, 1.13f, 6.7f), new Vector3(140f, 0.06f, 0.42f), Palette.Orange, false, null, 0.6f);
            // fictional sponsor boards
            string[] boards = { "VOLTA", "GRAND PRIX", "PIT LANE", "VOLTA", "SPEED LIMIT 80", "VOLTA" };
            Color[] bc = { Palette.Teal, Color.white, Palette.Orange };
            for (int i = 0; i < 12; i++)
            {
                float x = -27.5f + i * 5f;
                Shapes.Box("Board", env, new Vector3(x, 0.6f, 6.49f), new Vector3(4.6f, 0.7f, 0.02f), bc[i % 3], false, null, 0.5f);
                Shapes.Label(boards[i % boards.Length], env, new Vector3(x, 0.6f, 6.475f), 0.07f, i % 3 == 1 ? Palette.Teal : Color.white, Vector3.zero);
            }
            for (int i = -17; i <= 17; i++)
                Shapes.Box("FencePost", env, new Vector3(i * 4f, 2.6f, 6.75f), new Vector3(0.08f, 3f, 0.08f), Palette.Steel, false, null, 0.6f, 0.6f);
            for (int r = 0; r < 6; r++)
                Shapes.Box("FenceCable", env, new Vector3(0, 1.5f + r * 0.5f, 6.75f), new Vector3(140f, 0.012f, 0.012f), Palette.Steel, false, null, 0.6f, 0.8f);
            // team stand on the pit wall
            Shapes.Box("Gantry", env, new Vector3(4.2f, 1.6f, 7.4f), new Vector3(3.0f, 0.1f, 1.0f), Palette.Carbon);
            Shapes.Box("GantryRoof", env, new Vector3(4.2f, 3.2f, 7.4f), new Vector3(3.2f, 0.08f, 1.2f), Palette.Teal, true, null, 0.7f);
            for (int i = 0; i < 3; i++)
            {
                Shapes.Box("Monitor", env, new Vector3(3.2f + i * 1.0f, 2.05f, 7.15f), new Vector3(0.8f, 0.5f, 0.05f), Palette.Carbon, false, null, 0.8f);
                SetMat(Shapes.Box("MonitorScreen", env, new Vector3(3.2f + i * 1.0f, 2.05f, 7.12f), new Vector3(0.72f, 0.42f, 0.01f), Color.white, false),
                    Mat.Get(Color.white, 0.9f, 0f, Tex.Telemetry, 1f, 1f));
            }
            // pit-lane speed sign
            Shapes.Cyl("SignPost", env, new Vector3(-9.5f, 1.2f, 5.9f), new Vector3(0.08f, 1.2f, 0.08f), Palette.Steel, true, null, 0.6f, 0.7f);
            Shapes.Cyl("SignRing", env, new Vector3(-9.5f, 2.6f, 5.88f), new Vector3(0.7f, 0.02f, 0.7f), Palette.Red, false, new Vector3(90, 0, 0));
            Shapes.Cyl("SignFace", env, new Vector3(-9.5f, 2.6f, 5.86f), new Vector3(0.55f, 0.02f, 0.55f), Color.white, false, new Vector3(90, 0, 0));
            Shapes.Label("80", env, new Vector3(-9.5f, 2.6f, 5.83f), 0.08f, Color.black, Vector3.zero);
        }

        // ------------------------------------------------------------------ circuit
        static void Surroundings(Transform env)
        {
            // neighbouring (fictional) team garages
            Color[] teams = { new Color(0.15f, 0.25f, 0.6f), new Color(0.55f, 0.1f, 0.15f), new Color(0.2f, 0.45f, 0.2f), new Color(0.4f, 0.4f, 0.42f) };
            for (int i = 0; i < 4; i++)
            {
                float x = (i < 2 ? -1 : 1) * (16.3f + (i % 2) * 16.3f);
                Shapes.Box("NeighbourFacade", env, new Vector3(x, 2.3f, -0.1f), new Vector3(16.3f, 4.6f, 0.3f), Palette.Wall, true, null, 0.3f);
                Shapes.Box("NeighbourDoor", env, new Vector3(x, 1.9f, 0.06f), new Vector3(14f, 3.8f, 0.05f), teams[i] * 0.6f, false, null, 0.5f, 0.3f);
                Shapes.Box("NeighbourHeader", env, new Vector3(x, 4.15f, 0.1f), new Vector3(16.3f, 1.0f, 0.3f), teams[i], false, null, 0.7f);
                SetMat(Shapes.Box("NeighbourLED", env, new Vector3(x, 3.66f, 0.27f), new Vector3(16f, 0.04f, 0.02f), Color.white, false), Mat.Glow(teams[i] + new Color(0.3f, 0.3f, 0.3f), 1.8f));
            }
            // garage roof line + hospitality level
            Shapes.Box("Roof", env, new Vector3(0, 5.3f, -4f), new Vector3(100f, 1.2f, 8.6f), new Color(0.85f, 0.86f, 0.88f), false, null, 0.5f, 0.3f);
            Shapes.Box("RoofGlass", env, new Vector3(0, 5.3f, 0.32f), new Vector3(100f, 0.8f, 0.02f), new Color(0.2f, 0.3f, 0.4f), false, null, 0.95f, 0.6f);

            // track with kerbs, barrier and run-off
            Shapes.Box("Track", env, new Vector3(0, 0.003f, 13f), new Vector3(140f, 0.006f, 10f), new Color(0.2f, 0.2f, 0.21f), false, null, 0.3f);
            Shapes.Box("TrackLineA", env, new Vector3(0, 0.008f, 8.3f), new Vector3(140f, 0.004f, 0.15f), Color.white, false);
            Shapes.Box("TrackLineB", env, new Vector3(0, 0.008f, 17.7f), new Vector3(140f, 0.004f, 0.15f), Color.white, false);
            SetMat(Shapes.Box("Kerb", env, new Vector3(0, 0.02f, 18.2f), new Vector3(140f, 0.04f, 0.8f), Color.white, false), Mat.Get(Color.white, 0.4f, 0f, Tex.Kerb, 70f, 1f));
            Shapes.Box("Grass", env, new Vector3(0, 0.003f, 21.5f), new Vector3(140f, 0.006f, 5.5f), new Color(0.24f, 0.48f, 0.2f), false, null, 0.15f);
            Shapes.Box("Barrier", env, new Vector3(0, 0.55f, 24f), new Vector3(140f, 1.1f, 0.3f), Color.white, false, null, 0.5f);
            for (int i = 0; i < 28; i++)
                Shapes.Box("BarrierAd", env, new Vector3(-67.5f + i * 5f, 0.55f, 23.84f), new Vector3(4.6f, 0.8f, 0.02f), i % 2 == 0 ? Palette.Teal : Palette.Orange, false, null, 0.5f);

            // grandstand with crowd
            var crowd = Mat.Get(Color.white, 0.1f, 0f, Tex.Crowd, 30f, 1f);
            for (int r = 0; r < 7; r++)
            {
                Shapes.Box("Step", env, new Vector3(0, 1.4f + r * 0.6f, 26f + r * 1.0f), new Vector3(90f, 0.6f, 1.0f), new Color(0.35f, 0.38f, 0.45f), false);
                SetMat(Shapes.Box("Crowd", env, new Vector3(0, 1.9f + r * 0.6f, 25.6f + r * 1.0f), new Vector3(90f, 0.45f, 0.02f), Color.white, false), crowd);
            }
            Shapes.Box("StandBack", env, new Vector3(0, 3.5f, 33.2f), new Vector3(90f, 7f, 0.4f), new Color(0.3f, 0.32f, 0.38f), false);
            Shapes.Box("StandRoof", env, new Vector3(0, 7.6f, 29.5f), new Vector3(92f, 0.3f, 8f), Palette.White, false, null, 0.6f, 0.4f);
            for (int i = 0; i < 10; i++)
                Shapes.Box("RoofPillar", env, new Vector3(-44f + i * 9.8f, 4.5f, 33f), new Vector3(0.3f, 6.2f, 0.3f), Palette.Steel, false);
            Shapes.Label("VOLTA GRAND PRIX", env, new Vector3(0, 7.0f, 25.6f), 0.4f, Palette.Orange, Vector3.zero);
            // flags on the stand roof
            Color[] flagCols = { Palette.Teal, Palette.Orange, Color.white, Palette.Yellow };
            for (int i = 0; i < 12; i++)
            {
                var pole = new Vector3(-40f + i * 7.2f, 7.75f, 26f);
                Shapes.Cyl("FlagPole", env, pole + new Vector3(0, 1.2f, 0), new Vector3(0.06f, 1.2f, 0.06f), Palette.Steel, false);
                var flag = Shapes.Empty("FlagPivot", env, pole + new Vector3(0, 2.1f, 0));
                Shapes.Box("Flag", flag.transform, new Vector3(0.6f, 0, 0), new Vector3(1.2f, 0.7f, 0.02f), flagCols[i % flagCols.Length], false);
                flag.AddComponent<FlagWave>();
            }
            // distant trees
            var rnd = new System.Random(5);
            for (int i = 0; i < 26; i++)
            {
                float x = -70f + i * 5.6f + (float)rnd.NextDouble() * 2f;
                float h = 4f + (float)rnd.NextDouble() * 3f;
                Shapes.Cyl("Trunk", env, new Vector3(x, 1f, 40f), new Vector3(0.3f, 1f, 0.3f), new Color(0.35f, 0.25f, 0.15f), false);
                Shapes.Ball("Canopy", env, new Vector3(x, 2f + h * 0.5f, 40f), h, new Color(0.18f, 0.38f + (float)rnd.NextDouble() * 0.1f, 0.16f), false, 0.1f);
            }
        }

        static void Crew(Transform env)
        {
            CrewMember.Build(env, new Vector3(-6.6f, 0, -5.2f), 60f, Palette.Teal);
            CrewMember.Build(env, new Vector3(7.0f, 0, -6.6f), -110f, Palette.Teal);
            CrewMember.Build(env, new Vector3(-4.8f, 0, 5.2f), 160f, Palette.Teal);
            CrewMember.Build(env, new Vector3(2.6f, 0, 6.0f), 200f, Palette.Teal, true);
            CrewMember.Build(env, new Vector3(3.6f, 1.65f, 7.6f), 180f, new Color(0.15f, 0.2f, 0.25f)); // engineer on the pit-wall stand
        }
    }
}
