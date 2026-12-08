using System.Collections.Generic;

namespace PitStopPanic
{
    public enum ToolType { None, WheelGun, CarJack, FuelRig, WingKit, AirBlower, CoolantSpray }
    public enum Compound { None, Soft, Medium, Hard }
    public enum FaultType { DebrisLeft, DebrisRight, BrakeOverheat, RearWingLoose }

    public static class Names
    {
        public static readonly string[] Corner = { "Front-Left", "Front-Right", "Rear-Left", "Rear-Right" };
        public static readonly string[] CornerShort = { "FL", "FR", "RL", "RR" };

        public static string Tool(ToolType t)
        {
            switch (t)
            {
                case ToolType.WheelGun: return "Wheel Gun";
                case ToolType.CarJack: return "Car Jack";
                case ToolType.FuelRig: return "Fuel Rig";
                case ToolType.WingKit: return "Wing Kit";
                case ToolType.AirBlower: return "Air Blower";
                case ToolType.CoolantSpray: return "Coolant Spray";
                default: return "Bare hands";
            }
        }

        public static string Tyre(Compound c) => c == Compound.None ? "-" : c.ToString().ToUpper();
    }

    /// <summary>An unexpected problem that appears mid-stop and is announced on team radio.</summary>
    public class TimedFault
    {
        public float AtSeconds;
        public FaultType Type;
        public int Wheel; // for BrakeOverheat
        public string Radio;
    }

    /// <summary>Data for one pit-stop scenario (level).</summary>
    public class Scenario
    {
        public string Title, Tagline;
        public string[] Briefing;
        public float TimeLimit;
        public Compound StartCompound, TargetCompound;
        public bool[] ChangeTyre = new bool[4];
        public bool TyresKnown;          // briefing already tells which tyres to change
        public bool WingDamaged, WingKnown;
        public bool NeedsFuel, FuelKnown;
        public bool DebrisRight;         // hidden from the start (found by inspection)
        public bool EverythingInspected; // tutorial level: no diagnosis needed
        public bool Tutorial;
        public List<TimedFault> Faults = new List<TimedFault>();
    }

    public static class Levels
    {
        public const int MaxMistakes = 5;
        public const float MistakePenaltySeconds = 3f;

        public static readonly Scenario[] All = { Level1(), Level2(), Level3() };

        static Scenario Level1() => new Scenario
        {
            Title = "Stop 1 - Routine Stop",
            Tagline = "Learn the pit-stop sequence",
            TimeLimit = 220f,
            StartCompound = Compound.Soft,
            TargetCompound = Compound.Medium,
            ChangeTyre = new[] { true, true, true, true },
            TyresKnown = true,
            WingKnown = true,
            FuelKnown = true,
            EverythingInspected = true,
            Tutorial = true,
            Briefing = new[]
            {
                "Car #27 is pitting for a routine tyre change.",
                "Strategy call: fit MEDIUM (yellow) tyres on all four corners.",
                "The front wing and fuel load are fine - no other work needed.",
                "Sequence: raise the car with the CAR JACK, change each tyre with the WHEEL GUN,",
                "lower the car, then pull the RELEASE lever on the pit wall.",
                "Follow the NEXT STEP hints at the top of the screen."
            }
        };

        static Scenario Level2()
        {
            var s = new Scenario
            {
                Title = "Stop 2 - Contact!",
                Tagline = "Diagnose before you act",
                TimeLimit = 160f,
                StartCompound = Compound.Medium,
                TargetCompound = Compound.Soft,
                ChangeTyre = new[] { false, false, true, true },
                TyresKnown = false,
                WingDamaged = true,
                NeedsFuel = true,
                Briefing = new[]
                {
                    "Driver radio: \"I clipped the kerb at Turn 4 and the rear feels like ice!\"",
                    "Strategy call: SOFT (red) tyres - but ONLY on corners that need them.",
                    "Fuel level is unknown. Nothing is confirmed until you check it.",
                    "Hold F (or right mouse) on a component to INSPECT it. Yellow markers = not yet inspected.",
                    "Changing a healthy part or using the wrong tool costs 3 seconds.",
                    "Listen for the team radio - problems can appear during the stop."
                }
            };
            s.Faults.Add(new TimedFault
            {
                AtSeconds = 22f, Type = FaultType.DebrisLeft,
                Radio = "Debris spotted in the LEFT sidepod intake! Clear it with the AIR BLOWER."
            });
            return s;
        }

        static Scenario Level3()
        {
            var s = new Scenario
            {
                Title = "Stop 3 - Chaos in the Pit Lane",
                Tagline = "Everything at once",
                TimeLimit = 200f,
                StartCompound = Compound.Soft,
                TargetCompound = Compound.Hard,
                ChangeTyre = new[] { true, true, true, true },
                TyresKnown = true,
                WingDamaged = true,
                NeedsFuel = true,
                DebrisRight = true,
                Briefing = new[]
                {
                    "Final stint - 30 laps to go. Fit HARD (white) tyres on ALL FOUR corners.",
                    "Driver: \"Something hit the nose, and I smell burning on the right side.\"",
                    "Fuel level unknown - check it.",
                    "Inspect anything suspicious. An unsafe release means instant failure.",
                    "Expect the unexpected. This is the big one."
                }
            };
            s.Faults.Add(new TimedFault
            {
                AtSeconds = 20f, Type = FaultType.BrakeOverheat, Wheel = 3,
                Radio = "REAR-RIGHT brake is overheating! Cool it with the COOLANT SPRAY before release."
            });
            s.Faults.Add(new TimedFault
            {
                AtSeconds = 45f, Type = FaultType.RearWingLoose,
                Radio = "Rear wing flap is LOOSE - secure it with the WING KIT!"
            });
            return s;
        }
    }
}
