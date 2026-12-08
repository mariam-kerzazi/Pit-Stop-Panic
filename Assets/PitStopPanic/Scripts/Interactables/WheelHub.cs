using UnityEngine;

namespace PitStopPanic
{
    public enum HubState { Original, Removed, FittedLoose, Secured }

    /// <summary>
    /// One corner of the car. Tyre change sequence:
    /// Original --(Wheel Gun, car raised)--> Removed --(carry correct tyre)--> FittedLoose --(Wheel Gun)--> Secured.
    /// Also hosts the brake, which can overheat as a mid-stop fault.
    /// </summary>
    public class WheelHub : Interactable
    {
        public int Index;
        public RaceCar Car;
        public bool NeedsChange, Revealed, BrakeHot, BrakeHadFault;
        public Compound Target, Current;
        public HubState State;
        public int LifePercent;

        GameObject _model;
        Renderer _brake;
        ParticleSystem _smoke;
        float _side; // +1 = car's right side, -1 = left

        public Transform Model => _model ? _model.transform : null;

        public void Init(RaceCar car, int index, Compound start, bool needsChange, Compound target, bool revealed)
        {
            Car = car;
            Index = index;
            DisplayName = Names.Corner[index] + " Wheel";
            _side = (index % 2 == 1) ? 1f : -1f;
            NeedsChange = needsChange;
            Target = target;
            Current = start;
            Revealed = revealed;
            State = HubState.Original;
            LifePercent = needsChange ? Random.Range(6, 22) : Random.Range(62, 86);
            MarkerOffset = new Vector3(0f, 0.75f, 0f);

            var bc = gameObject.AddComponent<BoxCollider>();
            bc.size = new Vector3(0.5f, 0.8f, 0.8f);

            var disc = Shapes.Cyl("BrakeDisc", transform, new Vector3(-_side * 0.24f, 0, 0),
                new Vector3(0.42f, 0.015f, 0.42f), new Color(0.35f, 0.3f, 0.3f), false, new Vector3(0, 0, 90), 0.6f, 0.7f);
            _brake = disc.GetComponent<Renderer>();
            _smoke = Fx.Smoke(transform, transform.TransformPoint(new Vector3(-_side * 0.2f, 0.25f, 0f)));
            SetModel(start, needsChange);
        }

        void SetModel(Compound c, bool worn)
        {
            if (_model) Destroy(_model);
            _model = c == Compound.None ? null : Models.Tyre(transform, c, worn);
        }

        public bool IsSafe => State == HubState.Secured || (State == HubState.Original && !NeedsChange);
        public bool KnownToNeedWork => (Revealed || Inspected) && NeedsChange;

        public void SetBrakeHot(bool hot)
        {
            BrakeHot = hot;
            if (hot) BrakeHadFault = true;
            _brake.sharedMaterial = hot ? Mat.Glow(new Color(1f, 0.35f, 0.05f), 2.6f) : Mat.Get(new Color(0.35f, 0.3f, 0.3f), 0.6f, 0.7f);
            Fx.SetEmitting(_smoke, hot);
        }

        public override bool Inspectable => !Inspected && !Revealed;

        public override MarkerState Marker
        {
            get
            {
                if (BrakeHot) return MarkerState.Problem;
                if (!Inspected && !Revealed) return MarkerState.Unknown;
                if (NeedsChange && State != HubState.Secured) return MarkerState.Problem;
                return MarkerState.None;
            }
        }

        public override string InspectReport()
        {
            string s = NeedsChange
                ? $"Tyre worn out - {LifePercent}% life left. CHANGE to {Names.Tyre(Target)}."
                : $"Tyre in good shape - {LifePercent}% life left. Leave it on.";
            if (BrakeHot) s += " Brake temperature CRITICAL!";
            return s;
        }

        public override string Status
        {
            get
            {
                string brake = BrakeHot ? "  |  BRAKE OVERHEATING" : "";
                if (!Inspected && !Revealed) return "Condition unknown - inspect it" + brake;
                switch (State)
                {
                    case HubState.Original:
                        return (NeedsChange ? $"Worn {Names.Tyre(Current)} - fit {Names.Tyre(Target)}" : $"{Names.Tyre(Current)} tyre OK") + brake;
                    case HubState.Removed: return $"Hub empty - fit a {Names.Tyre(Target)} tyre" + brake;
                    case HubState.FittedLoose: return "New tyre fitted - nut NOT tightened" + brake;
                    default: return $"New {Names.Tyre(Current)} tyre secured" + brake;
                }
            }
        }

        public override PitAction GetAction(PlayerController p)
        {
            // Brake cooling is allowed as soon as the radio announced it.
            if (p.Tool == ToolType.CoolantSpray)
            {
                if (BrakeHot)
                    return new PitAction
                    {
                        Label = "Cool the brake",
                        Duration = 1.5f,
                        LoopSound = Sfx.Spray,
                        OnComplete = () =>
                        {
                            SetBrakeHot(false);
                            Fx.Puff(transform.position, Color.white);
                            GM.Correct(Names.Corner[Index] + " brake cooled");
                        }
                    };
                return WrongTool(p, "That brake was not overheating - wasted coolant.");
            }

            if (!Inspected && !Revealed)
                return PitAction.Hint("Inspect this wheel first (hold F)");

            switch (State)
            {
                case HubState.Original:
                    if (p.Tool == ToolType.WheelGun)
                    {
                        if (!NeedsChange)
                            return new PitAction
                            {
                                Label = "Remove wheel", Duration = 0.5f, LoopSound = Sfx.WheelGun,
                                OnComplete = () => GM.Mistake("That tyre was healthy - unnecessary change!", transform.position)
                            };
                        if (!Car.Raised)
                            return new PitAction
                            {
                                Label = "Remove wheel", Duration = 0.5f, LoopSound = Sfx.WheelGun,
                                OnComplete = () =>
                                {
                                    Fx.Sparks(transform.position);
                                    GM.Mistake("Car is on the ground! Raise it with the jack first.", transform.position);
                                }
                            };
                        return new PitAction
                        {
                            Label = "Loosen nut & remove wheel", Duration = 0.6f, LoopSound = Sfx.WheelGun,
                            OnComplete = RemoveWheel
                        };
                    }
                    if (p.Tool == ToolType.None)
                        return PitAction.Hint(NeedsChange ? "You need the WHEEL GUN to remove this wheel" : "This tyre is fine - no work needed");
                    return WrongTool(p, Names.Tool(p.Tool) + " is the wrong tool for a wheel.");

                case HubState.Removed:
                    if (p.Tyre != Compound.None)
                    {
                        if (p.Tyre == Target)
                            return new PitAction
                            {
                                Label = $"Fit {Names.Tyre(p.Tyre)} tyre", Duration = 0.5f, LoopSound = Sfx.None,
                                OnComplete = () => FitTyre(p)
                            };
                        return new PitAction
                        {
                            Label = $"Fit {Names.Tyre(p.Tyre)} tyre", Duration = 0.5f,
                            OnComplete = () => GM.Mistake($"Wrong compound! Strategy called for {Names.Tyre(Target)}.", transform.position)
                        };
                    }
                    if (p.Tool == ToolType.WheelGun) return PitAction.Hint($"Fit a new {Names.Tyre(Target)} tyre first");
                    return PitAction.Hint($"Bring a {Names.Tyre(Target)} tyre from the tyre stacks");

                case HubState.FittedLoose:
                    if (p.Tool == ToolType.WheelGun)
                        return new PitAction
                        {
                            Label = "Tighten wheel nut", Duration = 0.5f, LoopSound = Sfx.WheelGun,
                            OnComplete = () =>
                            {
                                State = HubState.Secured;
                                GM.Audio.Play(Sfx.Fit);
                                GM.Correct(Names.Corner[Index] + " tyre secured");
                            }
                        };
                    if (p.Tool == ToolType.None) return PitAction.Hint("Tighten the nut with the WHEEL GUN");
                    return WrongTool(p, Names.Tool(p.Tool) + " can't tighten a wheel nut.");

                default: // Secured
                    if (p.Tool == ToolType.WheelGun || p.Tool == ToolType.None) return PitAction.Hint("Wheel already secured");
                    return WrongTool(p, Names.Tool(p.Tool) + " is the wrong tool for a wheel.");
            }
        }

        void RemoveWheel()
        {
            State = HubState.Removed;
            if (_model)
            {
                // the old wheel falls off and rolls away
                var old = _model;
                _model = null;
                old.transform.SetParent(null, true);
                old.transform.position += transform.right * (_side * 0.65f); // clear of the hub collider
                old.layer = 2;
                foreach (Transform t in old.transform) t.gameObject.layer = 2;
                var sc = old.AddComponent<SphereCollider>();
                sc.radius = 0.36f;
                var rb = old.AddComponent<Rigidbody>();
                rb.mass = 10f;
                rb.AddForce(transform.right * (_side * 2.5f) + Vector3.up * 1.5f, ForceMode.VelocityChange);
                rb.AddTorque(Random.onUnitSphere * 3f, ForceMode.VelocityChange);
                Destroy(old, 3.5f);
            }
            Fx.Sparks(transform.position + transform.right * (_side * 0.2f));
            GM.Correct(Names.Corner[Index] + " wheel removed");
        }

        void FitTyre(PlayerController p)
        {
            Current = p.Tyre;
            p.ConsumeTyre();
            SetModel(Current, false);
            State = HubState.FittedLoose;
            GM.Audio.Play(Sfx.Fit);
            GM.Correct($"{Names.Tyre(Current)} tyre fitted - now tighten it");
        }
    }
}
