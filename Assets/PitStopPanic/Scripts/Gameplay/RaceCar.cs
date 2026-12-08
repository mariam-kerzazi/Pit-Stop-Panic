using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PitStopPanic
{
    /// <summary>
    /// The fictional "Volta Racing #27" open-wheel race car, built from primitives.
    /// Local +Z is the front of the car. Owns all serviceable components.
    /// </summary>
    public class RaceCar : MonoBehaviour
    {
        public Transform Chassis;
        public readonly WheelHub[] Hubs = new WheelHub[4];
        public CarPart FrontWing, RearWing, FuelPort, SidepodL, SidepodR;
        public JackPoint Jack;
        public bool Raised { get; private set; }

        GameObject _jackVisual;
        Transform _rearFlap;
        float _lift;
        bool _driving;

        static readonly Vector3[] HubPos =
        {
            new Vector3(-0.85f, 0.36f, 1.6f), new Vector3(0.85f, 0.36f, 1.6f),
            new Vector3(-0.85f, 0.36f, -1.3f), new Vector3(0.85f, 0.36f, -1.3f)
        };

        public IEnumerable<CarPart> Parts
        {
            get { yield return FrontWing; yield return RearWing; yield return FuelPort; yield return SidepodL; yield return SidepodR; }
        }

        public static RaceCar Build(Transform parent, Vector3 pos, float yaw, Scenario s)
        {
            var root = Shapes.Empty("RaceCar_27", parent, pos, new Vector3(0, yaw, 0));
            var car = root.AddComponent<RaceCar>();
            car.BuildBody();
            car.Configure(s);
            return car;
        }

        static Material Paint => Mat.Get(Palette.Teal, 0.88f, 0.35f);
        static Material Accent => Mat.Get(Palette.Orange, 0.88f, 0.3f);
        static Material CarbonMat => Mat.Get(new Color(0.16f, 0.16f, 0.18f), 0.82f, 0.15f, Tex.Carbon, 6f, 6f);

        void BuildBody()
        {
            Chassis = Shapes.Empty("Chassis", transform, Vector3.zero).transform;
            var c = Chassis;
            Color orange = Palette.Orange, carbon = Palette.Carbon;

            // ---- Sculpted monocoque, engine cover and nose (one lofted mesh) ----
            var S = new[]
            {
                new MeshKit.Section(-2.15f, 0.38f, 0.13f, 0.11f),
                new MeshKit.Section(-1.75f, 0.44f, 0.20f, 0.19f),
                new MeshKit.Section(-1.20f, 0.53f, 0.27f, 0.30f),
                new MeshKit.Section(-0.55f, 0.58f, 0.33f, 0.34f),
                new MeshKit.Section( 0.05f, 0.52f, 0.36f, 0.27f),
                new MeshKit.Section( 0.85f, 0.47f, 0.33f, 0.23f),
                new MeshKit.Section( 1.45f, 0.41f, 0.25f, 0.18f),
                new MeshKit.Section( 2.20f, 0.33f, 0.15f, 0.12f),
            };
            MeshKit.Obj("Body", c, MeshKit.Loft("body", S, 32), Paint, Vector3.zero);
            var tip = new[]
            {
                new MeshKit.Section(2.19f, 0.33f, 0.151f, 0.121f),
                new MeshKit.Section(2.60f, 0.29f, 0.11f, 0.09f),
                new MeshKit.Section(2.90f, 0.26f, 0.06f, 0.06f, 0f, 2.4f),
            };
            MeshKit.Obj("NoseTip", c, MeshKit.Loft("nosetip", tip, 32), Accent, Vector3.zero);
            // airbox / roll hoop flowing into the engine cover
            var air = new[]
            {
                new MeshKit.Section(-1.50f, 0.72f, 0.05f, 0.10f),
                new MeshKit.Section(-0.70f, 0.90f, 0.12f, 0.11f),
                new MeshKit.Section(-0.10f, 0.99f, 0.14f, 0.12f),
            };
            MeshKit.Obj("Airbox", c, MeshKit.Loft("airbox", air, 24), Paint, Vector3.zero);
            Shapes.Ball("Intake", c, new Vector3(0, 1.0f, -0.08f), 1f, Color.black, false).transform.localScale = new Vector3(0.2f, 0.17f, 0.03f);
            Shapes.Box("TCam", c, new Vector3(0, 1.13f, -0.2f), new Vector3(0.12f, 0.04f, 0.05f), orange, false, null, 0.8f);
            Shapes.Box("SharkFin", c, new Vector3(0, 0.98f, -1.25f), new Vector3(0.015f, 0.26f, 1.2f), orange, false, new Vector3(-6, 0, 0), 0.8f);
            // floor, bargeboards, diffuser
            MeshKit.Obj("Floor", c, MeshKit.Loft("floor", new[] {
                new MeshKit.Section(-2.0f, 0.11f, 0.55f, 0.012f, 0f, 6f),
                new MeshKit.Section(-0.5f, 0.11f, 0.72f, 0.012f, 0f, 6f),
                new MeshKit.Section( 1.0f, 0.11f, 0.62f, 0.012f, 0f, 6f),
                new MeshKit.Section( 1.6f, 0.11f, 0.30f, 0.012f, 0f, 6f) }, 24), CarbonMat, Vector3.zero);
            Shapes.Box("Diffuser", c, new Vector3(0, 0.19f, -2.05f), new Vector3(1.0f, 0.02f, 0.4f), carbon, false, new Vector3(-18, 0, 0)).GetComponent<Renderer>().sharedMaterial = CarbonMat;
            for (int i = -1; i <= 1; i += 2)
            {
                Shapes.Box("Bargeboard", c, new Vector3(i * 0.5f, 0.26f, 0.85f), new Vector3(0.015f, 0.22f, 0.55f), carbon, false, new Vector3(0, i * 6f, 0)).GetComponent<Renderer>().sharedMaterial = CarbonMat;
                // mirrors
                MeshKit.Obj("MirrorStalk", c, MeshKit.Tube("mirrorStalk" + i, new[] { new Vector3(i * 0.30f, 0.70f, 0.95f), new Vector3(i * 0.42f, 0.80f, 0.97f) }, 0.012f, 8), CarbonMat, Vector3.zero);
                Shapes.Box("Mirror", c, new Vector3(i * 0.46f, 0.82f, 0.97f), new Vector3(0.13f, 0.06f, 0.035f), Palette.Teal, false, null, 0.9f);
            }

            // ---- Cockpit, driver and halo ----
            Shapes.Ball("Cockpit", c, new Vector3(0, 0.735f, 0.62f), 1f, new Color(0.03f, 0.03f, 0.04f), false).transform.localScale = new Vector3(0.44f, 0.08f, 0.78f);
            Shapes.Ball("Helmet", c, new Vector3(0, 0.82f, 0.52f), 0.26f, Palette.Yellow, false, 0.95f);
            Shapes.Ball("Visor", c, new Vector3(0, 0.83f, 0.585f), 1f, new Color(0.05f, 0.05f, 0.08f), false, 0.98f).transform.localScale = new Vector3(0.2f, 0.07f, 0.14f);
            Shapes.Box("HelmetStripe", c, new Vector3(0, 0.945f, 0.52f), new Vector3(0.04f, 0.012f, 0.22f), Palette.Teal, false);
            Shapes.Box("Headrest", c, new Vector3(0, 0.76f, 0.33f), new Vector3(0.4f, 0.1f, 0.12f), new Color(0.1f, 0.2f, 0.5f), false);
            var haloL = MeshKit.Smooth(new[] { new Vector3(0, 0.66f, 1.12f), new Vector3(0, 0.88f, 1.02f), new Vector3(-0.2f, 0.95f, 0.78f), new Vector3(-0.26f, 0.92f, 0.48f), new Vector3(-0.25f, 0.8f, 0.24f), new Vector3(-0.24f, 0.66f, 0.18f) });
            var haloR = MeshKit.Smooth(new[] { new Vector3(0, 0.66f, 1.12f), new Vector3(0, 0.88f, 1.02f), new Vector3(0.2f, 0.95f, 0.78f), new Vector3(0.26f, 0.92f, 0.48f), new Vector3(0.25f, 0.8f, 0.24f), new Vector3(0.24f, 0.66f, 0.18f) });
            MeshKit.Obj("HaloL", c, MeshKit.Tube("haloL", haloL, 0.028f, 12), CarbonMat, Vector3.zero);
            MeshKit.Obj("HaloR", c, MeshKit.Tube("haloR", haloR, 0.028f, 12), CarbonMat, Vector3.zero);

            // ---- Livery text ----
            Shapes.Label("27", c, new Vector3(0, 0.556f, 1.75f), 0.05f, Color.white, new Vector3(90, 180, 0));

            // Solid body so the player can't walk through the car (Ignore Raycast layer,
            // so it never blocks interaction rays aimed at the serviceable parts).
            var body = Shapes.Empty("BodyCollider", c, Vector3.zero);
            body.layer = 2;
            var bodyCol = body.AddComponent<BoxCollider>();
            bodyCol.center = new Vector3(0, 0.5f, 0.2f);
            bodyCol.size = new Vector3(0.8f, 0.8f, 5.0f);

            // ---- Suspension (carbon wishbones + push rods) ----
            foreach (var hp in HubPos)
            {
                float sd = Mathf.Sign(hp.x), z = hp.z;
                string k = "susp" + hp.x.ToString("F2") + z.ToString("F2");
                MeshKit.Obj("UpperA", c, MeshKit.Tube(k + "ua", new[] { new Vector3(sd * 0.27f, 0.50f, z + 0.18f), new Vector3(sd * 0.70f, 0.46f, z) }, 0.016f, 8), CarbonMat, Vector3.zero);
                MeshKit.Obj("UpperB", c, MeshKit.Tube(k + "ub", new[] { new Vector3(sd * 0.27f, 0.50f, z - 0.18f), new Vector3(sd * 0.70f, 0.46f, z) }, 0.016f, 8), CarbonMat, Vector3.zero);
                MeshKit.Obj("LowerA", c, MeshKit.Tube(k + "la", new[] { new Vector3(sd * 0.22f, 0.26f, z + 0.22f), new Vector3(sd * 0.70f, 0.25f, z) }, 0.016f, 8), CarbonMat, Vector3.zero);
                MeshKit.Obj("LowerB", c, MeshKit.Tube(k + "lb", new[] { new Vector3(sd * 0.22f, 0.26f, z - 0.22f), new Vector3(sd * 0.70f, 0.25f, z) }, 0.016f, 8), CarbonMat, Vector3.zero);
                MeshKit.Obj("PushRod", c, MeshKit.Tube(k + "pr", new[] { new Vector3(sd * 0.68f, 0.28f, z), new Vector3(sd * 0.24f, 0.62f, z - 0.05f) }, 0.013f, 8), CarbonMat, Vector3.zero);
                Shapes.Box("Upright", c, new Vector3(sd * 0.68f, 0.36f, z), new Vector3(0.05f, 0.26f, 0.08f), new Color(0.3f, 0.3f, 0.32f), false, null, 0.7f, 0.8f);
            }

            // ---- Front wing (serviceable) ----
            var fw = Shapes.Empty("FrontWing", c, new Vector3(0, 0.15f, 2.95f));
            var fwT = fw.transform;
            var fwMain = MeshKit.Obj("Main", fwT, MeshKit.Airfoil("fwMain", 1.9f, 0.42f, 0.11f), Accent, Vector3.zero, new Vector3(-4, 0, 0));
            var fwFlap = Shapes.Empty("Flaps", fwT, new Vector3(0, 0.06f, -0.14f));
            MeshKit.Obj("Flap1", fwFlap.transform, MeshKit.Airfoil("fwFlap1", 1.76f, 0.2f, 0.1f), CarbonMat, Vector3.zero, new Vector3(-14, 0, 0));
            MeshKit.Obj("Flap2", fwFlap.transform, MeshKit.Airfoil("fwFlap2", 1.62f, 0.16f, 0.1f), CarbonMat, new Vector3(0, 0.06f, -0.1f), new Vector3(-26, 0, 0));
            var epL = Shapes.Box("EndplateL", fwT, new Vector3(-0.955f, 0.08f, -0.02f), new Vector3(0.02f, 0.26f, 0.56f), Palette.Teal, false, null, 0.85f);
            Shapes.Box("EndplateR", fwT, new Vector3(0.955f, 0.08f, -0.02f), new Vector3(0.02f, 0.26f, 0.56f), Palette.Teal, false, null, 0.85f);
            Shapes.Box("Pylons", fwT, new Vector3(0, 0.08f, 0.05f), new Vector3(0.2f, 0.12f, 0.2f), carbon, false);
            FrontWing = fw.AddComponent<CarPart>();
            FrontWing.DisplayName = "Front Wing";
            FrontWing.FixTool = ToolType.WingKit;
            FrontWing.FixSeconds = 2.2f;
            FrontWing.FixLabel = "Replace front wing";
            FrontWing.TaskText = "Replace front wing";
            FrontWing.DoneMessage = "Front wing replaced";
            FrontWing.ProblemReport = "Left endplate snapped and main plane bent. REPLACE with the Wing Kit.";
            FrontWing.OkReport = "Front wing undamaged.";
            var mainR = fwMain.GetComponent<Renderer>();
            FrontWing.OnVisual = broken =>
            {
                epL.SetActive(!broken);
                fwMain.transform.localRotation = Quaternion.Euler(-4f, 0, broken ? 7f : 0f);
                mainR.sharedMaterial = broken ? Mat.Get(new Color(0.5f, 0.28f, 0.12f), 0.3f) : Accent;
                fwFlap.transform.localRotation = Quaternion.Euler(broken ? -16f : 0f, broken ? 8f : 0f, 0);
            };

            // ---- Rear wing (serviceable - can come loose mid-stop) ----
            var rw = Shapes.Empty("RearWing", c, new Vector3(0, 0.98f, -1.95f));
            var rwT = rw.transform;
            Shapes.Box("Pylon", rwT, new Vector3(0, -0.3f, 0.05f), new Vector3(0.06f, 0.55f, 0.14f), carbon, false).GetComponent<Renderer>().sharedMaterial = CarbonMat;
            MeshKit.Obj("Main", rwT, MeshKit.Airfoil("rwMain", 1.0f, 0.34f, 0.1f, 0.06f), Accent, Vector3.zero, new Vector3(-6, 0, 0));
            var flapPivot = Shapes.Empty("FlapPivot", rwT, new Vector3(0, 0.1f, -0.13f));
            _rearFlap = flapPivot.transform;
            MeshKit.Obj("Flap", _rearFlap, MeshKit.Airfoil("rwFlap", 0.98f, 0.2f, 0.1f), CarbonMat, Vector3.zero, new Vector3(-22, 0, 0));
            MeshKit.Obj("BeamWing", rwT, MeshKit.Airfoil("beam", 0.8f, 0.16f, 0.1f), CarbonMat, new Vector3(0, -0.55f, 0.05f), new Vector3(-10, 0, 0));
            Shapes.Box("EndplateL", rwT, new Vector3(-0.5f, 0.0f, -0.05f), new Vector3(0.02f, 0.46f, 0.6f), Palette.Teal, false, null, 0.85f);
            Shapes.Box("EndplateR", rwT, new Vector3(0.5f, 0.0f, -0.05f), new Vector3(0.02f, 0.46f, 0.6f), Palette.Teal, false, null, 0.85f);
            Shapes.Box("EndplateTopL", rwT, new Vector3(-0.5f, 0.235f, -0.05f), new Vector3(0.025f, 0.02f, 0.6f), orange, false);
            Shapes.Box("EndplateTopR", rwT, new Vector3(0.5f, 0.235f, -0.05f), new Vector3(0.025f, 0.02f, 0.6f), orange, false);
            Shapes.Box("Actuator", rwT, new Vector3(0, 0.08f, 0.02f), new Vector3(0.06f, 0.1f, 0.08f), carbon, false);
            var rainLight = Shapes.Box("RainLight", c, new Vector3(0, 0.36f, -2.17f), new Vector3(0.12f, 0.06f, 0.02f), Palette.Red, false);
            rainLight.GetComponent<Renderer>().sharedMaterial = Mat.Glow(Palette.Red, 2.2f);
            _rainLight = rainLight;
            RearWing = rw.AddComponent<CarPart>();
            RearWing.DisplayName = "Rear Wing";
            RearWing.FixTool = ToolType.WingKit;
            RearWing.FixSeconds = 1.5f;
            RearWing.FixLabel = "Secure rear wing flap";
            RearWing.TaskText = "Secure rear wing flap";
            RearWing.DoneMessage = "Rear wing secured";
            RearWing.ProblemReport = "Flap mounting bolt is loose!";
            RearWing.OkReport = "Rear wing secure.";
            RearWing.CanBeInspected = false; // only fails as a mid-stop event

            // ---- Sidepods (debris) ----
            SidepodL = BuildSidepod(c, -1f);
            SidepodR = BuildSidepod(c, 1f);

            // ---- Fuel port (left side behind cockpit) ----
            var fp = Shapes.Empty("FuelPort", c, new Vector3(-0.38f, 0.72f, -0.35f));
            Shapes.Cyl("Flap", fp.transform, Vector3.zero, new Vector3(0.14f, 0.02f, 0.14f), Palette.Yellow, false, new Vector3(0, 0, 90), 0.8f);
            Shapes.Cyl("Cap", fp.transform, new Vector3(-0.015f, 0, 0), new Vector3(0.08f, 0.02f, 0.08f), Color.black, false, new Vector3(0, 0, 90), 0.8f, 0.6f);
            FuelPort = fp.AddComponent<CarPart>();
            FuelPort.DisplayName = "Fuel Port";
            FuelPort.FixTool = ToolType.FuelRig;
            FuelPort.FixSeconds = 3.0f;
            FuelPort.FixLabel = "Refuel (hold)";
            FuelPort.TaskText = "Refuel the car";
            FuelPort.DoneMessage = "Fuel tank full";
            FuelPort.WorkSound = Sfx.Fuel;
            FuelPort.ProblemReport = "Fuel at 9% - not enough to finish. REFUEL with the Fuel Rig.";
            FuelPort.OkReport = "Fuel load sufficient (64%).";

            // ---- Jack point at the nose + jack visual ----
            var jp = Shapes.Empty("JackPoint", c, new Vector3(0, 0.2f, 3.3f));
            Shapes.Box("Bracket", jp.transform, Vector3.zero, new Vector3(0.22f, 0.12f, 0.12f), Palette.Yellow, false);
            Shapes.Box("Stripe", jp.transform, new Vector3(0, 0, 0.061f), new Vector3(0.08f, 0.12f, 0.005f), Color.black, false);
            Jack = jp.AddComponent<JackPoint>();
            Jack.Init(this);
            _jackVisual = Shapes.Empty("FrontJack", transform, new Vector3(0, 0, 3.55f));
            Shapes.Box("JackBar", _jackVisual.transform, new Vector3(0, 0.15f, 0.4f), new Vector3(0.07f, 0.07f, 0.9f), Palette.Red, false, new Vector3(-12, 0, 0), 0.7f);
            Shapes.Box("JackHead", _jackVisual.transform, new Vector3(0, 0.22f, -0.1f), new Vector3(0.25f, 0.12f, 0.15f), Palette.Steel, false, null, 0.8f, 0.8f);
            Shapes.Cyl("JackWheelL", _jackVisual.transform, new Vector3(-0.1f, 0.05f, 0.05f), new Vector3(0.1f, 0.02f, 0.1f), Color.black, false, new Vector3(0, 0, 90));
            Shapes.Cyl("JackWheelR", _jackVisual.transform, new Vector3(0.1f, 0.05f, 0.05f), new Vector3(0.1f, 0.02f, 0.1f), Color.black, false, new Vector3(0, 0, 90));
            _jackVisual.SetActive(false);

            // ---- Wheels ----
            for (int i = 0; i < 4; i++)
            {
                var h = Shapes.Empty("Hub_" + Names.CornerShort[i], c, HubPos[i]);
                Hubs[i] = h.AddComponent<WheelHub>();
            }
        }

        GameObject _rainLight;

        CarPart BuildSidepod(Transform c, float side)
        {
            var sp = Shapes.Empty(side < 0 ? "SidepodL" : "SidepodR", c, new Vector3(side * 0.6f, 0.42f, -0.15f));
            var t = sp.transform;
            var secs = new[]
            {
                new MeshKit.Section(-1.10f, -0.06f, 0.08f, 0.10f, -side * 0.18f),
                new MeshKit.Section(-0.30f, -0.01f, 0.18f, 0.16f, -side * 0.04f),
                new MeshKit.Section( 0.40f,  0.01f, 0.21f, 0.18f, side * 0.01f),
                new MeshKit.Section( 0.72f,  0.00f, 0.19f, 0.16f, 0f, 3.5f),
            };
            MeshKit.Obj("Pod", t, MeshKit.Loft(side < 0 ? "podL" : "podR", secs, 28), Paint, Vector3.zero);
            Shapes.Ball("Intake", t, new Vector3(0, 0.0f, 0.73f), 1f, new Color(0.02f, 0.02f, 0.02f), false).transform.localScale = new Vector3(0.32f, 0.24f, 0.03f);
            Shapes.Box("Stripe", t, new Vector3(side * 0.05f, 0.175f, 0.15f), new Vector3(0.05f, 0.01f, 0.7f), Palette.Orange, false, null, 0.8f);
            Shapes.Label("VOLTA", t, new Vector3(side * 0.215f, 0.02f, -0.1f), 0.035f, Color.white, new Vector3(0, side < 0 ? 90 : -90, 0));
            var debris = Shapes.Empty("Debris", t, new Vector3(0, 0.05f, 0.8f));
            debris.SetActive(false); // shown only when the sidepod has a problem
            var rnd = new System.Random(side < 0 ? 3 : 7);
            for (int i = 0; i < 6; i++)
            {
                var col = i % 2 == 0 ? new Color(0.35f, 0.5f, 0.15f) : new Color(0.4f, 0.28f, 0.15f);
                Shapes.Box("Bit", debris.transform,
                    new Vector3((float)rnd.NextDouble() * 0.34f - 0.17f, (float)rnd.NextDouble() * 0.22f - 0.11f, 0.02f),
                    Vector3.one * (0.06f + (float)rnd.NextDouble() * 0.06f), col, false,
                    new Vector3(rnd.Next(0, 90), rnd.Next(0, 90), 0));
            }
            var part = sp.AddComponent<CarPart>();
            part.DisplayName = side < 0 ? "Left Sidepod" : "Right Sidepod";
            part.FixTool = ToolType.AirBlower;
            part.FixSeconds = 1.2f;
            part.FixLabel = "Blow out debris";
            part.TaskText = "Clear debris from " + (side < 0 ? "left" : "right") + " sidepod";
            part.DoneMessage = "Sidepod intake cleared";
            part.WorkSound = Sfx.Blower;
            part.ProblemReport = "Grass and debris blocking the radiator intake! Clear it with the Air Blower.";
            part.OkReport = "Radiator intake clear.";
            part.OnVisual = bad =>
            {
                if (!bad && debris.activeSelf)
                    Fx.Burst(debris.transform.position, new Color(0.4f, 0.4f, 0.2f), 25, 3f, 0.08f, 0.9f, 1f);
                debris.SetActive(bad);
            };
            return part;
        }

        void Configure(Scenario s)
        {
            bool all = s.EverythingInspected;
            for (int i = 0; i < 4; i++)
                Hubs[i].Init(this, i, s.StartCompound, s.ChangeTyre[i], s.TargetCompound, s.TyresKnown || all);

            FrontWing.Setup(s.WingDamaged, s.WingKnown || all, new Vector3(0, 0.45f, 0), new Vector3(2.0f, 0.4f, 0.6f), new Vector3(0, 0.05f, 0));
            FuelPort.Setup(s.NeedsFuel, s.FuelKnown || all, new Vector3(0, 0.45f, 0), new Vector3(0.35f, 0.35f, 0.4f), Vector3.zero);
            SidepodL.Setup(false, all, new Vector3(0, 0.5f, 0.3f), new Vector3(0.55f, 0.5f, 1.6f), Vector3.zero);
            SidepodR.Setup(s.DebrisRight, all, new Vector3(0, 0.5f, 0.3f), new Vector3(0.55f, 0.5f, 1.6f), Vector3.zero);
            RearWing.Setup(false, true, new Vector3(0, 0.45f, 0), new Vector3(1.1f, 0.5f, 0.6f), new Vector3(0, -0.05f, -0.05f));
            SetRaised(false);
            _lift = 0f;
        }

        public void SetRaised(bool raised)
        {
            Raised = raised;
            _jackVisual.SetActive(raised);
        }

        void Update()
        {
            if (_rainLight) _rainLight.SetActive(Mathf.Repeat(Time.time, 1f) < 0.5f || _driving);
            if (_driving) return;
            _lift = Mathf.MoveTowards(_lift, Raised ? 0.16f : 0f, Time.deltaTime * 0.8f);
            Chassis.localPosition = new Vector3(0, _lift, 0);
            Chassis.localRotation = Quaternion.Euler(-_lift * 25f, 0, 0); // nose lifts more than the tail
            if (RearWing.HasProblem)
                _rearFlap.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 25f) * 8f, 0, Mathf.Sin(Time.time * 17f) * 4f);
            else
                _rearFlap.localRotation = Quaternion.identity;
        }

        /// <summary>Lists every unresolved problem (used for release safety and the task list).</summary>
        public List<string> SafetyProblems()
        {
            var list = new List<string>();
            if (Raised) list.Add("the car was still up on the jack");
            foreach (var h in Hubs)
            {
                if (h.State == HubState.Removed) list.Add($"the {Names.Corner[h.Index]} wheel was MISSING");
                else if (h.State == HubState.FittedLoose) list.Add($"the {Names.Corner[h.Index]} wheel nut was loose");
                else if (h.State == HubState.Original && h.NeedsChange) list.Add($"the worn {Names.Corner[h.Index]} tyre was never changed");
                if (h.BrakeHot) list.Add($"the {Names.Corner[h.Index]} brake was overheating");
            }
            foreach (var p in Parts)
                if (p.HasProblem) list.Add($"the {p.DisplayName.ToLower()} problem was not fixed");
            return list;
        }

        /// <summary>Drive-off animation. Safe: accelerate away. Unsafe: lurch, lose a wheel, scrape to a stop.</summary>
        public IEnumerator DriveOff(bool safe, AudioSynth audio, Action done)
        {
            _driving = true;
            _jackVisual.SetActive(false);
            audio.Play(Sfx.Engine, safe ? 0.9f : 0.6f);
            float t = 0f, speed = 0f;
            WheelHub bad = null;
            foreach (var h in Hubs) if (!h.IsSafe) { bad = h; break; }

            float dur = safe ? 3.0f : 1.6f;
            while (t < dur)
            {
                float dt = Time.deltaTime;
                t += dt;
                if (safe) speed = Mathf.Min(speed + 14f * dt, 40f);
                if (safe && t < 0.8f && UnityEngine.Random.value < 0.5f)
                    Fx.Puff(Hubs[2 + UnityEngine.Random.Range(0, 2)].transform.position + Vector3.down * 0.3f, new Color(0.85f, 0.85f, 0.85f, 0.7f));
                else speed = t < 0.7f ? Mathf.Min(speed + 9f * dt, 5f) : Mathf.MoveTowards(speed, 0f, 10f * dt);

                if (Raised) // dropped off the jack while driving: slam down
                    Chassis.localPosition = Vector3.MoveTowards(Chassis.localPosition, Vector3.zero, dt * 2f);
                transform.position += transform.forward * speed * dt;
                foreach (var h in Hubs)
                    if (h.Model) h.Model.Rotate(Vector3.right, speed / 0.36f * Mathf.Rad2Deg * dt, Space.Self);

                if (!safe && t > 0.6f && bad != null && bad.Model != null)
                {
                    var w = bad.Model.gameObject;
                    w.transform.SetParent(null, true);
                    w.transform.position += transform.right * (bad.Index % 2 == 1 ? 0.65f : -0.65f);
                    w.AddComponent<SphereCollider>().radius = 0.36f;
                    var rb = w.AddComponent<Rigidbody>();
                    rb.mass = 10f;
                    rb.AddForce(transform.forward * 6f + transform.right * (bad.Index % 2 == 1 ? 3f : -3f) + Vector3.up * 3f, ForceMode.VelocityChange);
                    Fx.Sparks(bad.transform.position);
                    Destroy(w, 4f);
                    bad = null;
                }
                if (!safe && t > 0.7f && UnityEngine.Random.value < 0.3f)
                    Fx.Sparks(transform.position + transform.forward * 1.5f + Vector3.up * 0.1f);
                if (!safe) Chassis.localRotation = Quaternion.Euler(0, 0, Mathf.Min(t, 0.8f) * 6f);
                yield return null;
            }
            done?.Invoke();
        }
    }
}
