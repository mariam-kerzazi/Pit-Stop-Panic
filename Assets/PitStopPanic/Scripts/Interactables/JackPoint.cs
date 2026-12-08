using UnityEngine;

namespace PitStopPanic
{
    /// <summary>Jack point at the nose of the car. Use the Car Jack here to raise / lower the car.</summary>
    public class JackPoint : Interactable
    {
        public RaceCar Car;

        public void Init(RaceCar car)
        {
            Car = car;
            DisplayName = "Jack Point";
            var bc = gameObject.AddComponent<BoxCollider>();
            bc.size = new Vector3(0.9f, 0.6f, 0.6f);
        }

        public override string Status => Car.Raised ? "Car is RAISED" : "Car is on the ground";

        public override PitAction GetAction(PlayerController p)
        {
            if (p.Tool != ToolType.CarJack)
            {
                if (p.Tool == ToolType.None) return PitAction.Hint("You need the CAR JACK");
                return WrongTool(p, Names.Tool(p.Tool) + " can't lift a car.");
            }
            if (!Car.Raised)
                return new PitAction
                {
                    Label = "Raise the car", Duration = 0.9f, LoopSound = Sfx.Wrench,
                    OnComplete = () =>
                    {
                        Car.SetRaised(true);
                        GM.Audio.Play(Sfx.Jack);
                        GM.Player.Shake(0.25f);
                        GM.Correct("Car raised");
                    }
                };
            return new PitAction
            {
                Label = "Lower the car", Duration = 0.7f, LoopSound = Sfx.Wrench,
                OnComplete = TryLower
            };
        }

        void TryLower()
        {
            foreach (var h in Car.Hubs)
            {
                if (h.State == HubState.Removed)
                {
                    Fx.Sparks(h.transform.position);
                    GM.Mistake($"Tried to drop the car onto an EMPTY hub ({Names.CornerShort[h.Index]})! Equipment damaged.", h.transform.position);
                    return;
                }
                if (h.State == HubState.FittedLoose)
                {
                    GM.Mistake($"{Names.Corner[h.Index]} nut is not tightened! Secure it before lowering.", h.transform.position);
                    return;
                }
            }
            Car.SetRaised(false);
            GM.Audio.Play(Sfx.Jack);
            GM.Player.Shake(0.35f);
            GM.Correct("Car lowered");
        }
    }
}
