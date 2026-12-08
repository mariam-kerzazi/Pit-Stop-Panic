using System;
using UnityEngine;

namespace PitStopPanic
{
    /// <summary>
    /// A generic car component that may have a problem fixed by one specific tool:
    /// front wing (Wing Kit), rear wing (Wing Kit), fuel port (Fuel Rig), sidepods (Air Blower).
    /// </summary>
    public class CarPart : Interactable
    {
        public ToolType FixTool;
        public float FixSeconds = 1.5f;
        public string FixLabel = "Fix";
        public string ProblemReport = "Problem found.";
        public string OkReport = "No problems found.";
        public string TaskText = "Fix part";
        public string DoneMessage = "Fixed";
        public Sfx WorkSound = Sfx.Wrench;
        public bool HasProblem, HadProblem, Revealed, CanBeInspected = true;
        public Action<bool> OnVisual; // called with "hasProblem"

        public void Setup(bool problem, bool revealed, Vector3 markerOffset, Vector3 colliderSize, Vector3 colliderCenter)
        {
            HasProblem = problem;
            HadProblem = problem;
            Revealed = revealed;
            MarkerOffset = markerOffset;
            var bc = gameObject.AddComponent<BoxCollider>();
            bc.size = colliderSize;
            bc.center = colliderCenter;
            OnVisual?.Invoke(problem);
        }

        /// <summary>Used by mid-stop faults: the problem appears and the radio reveals it.</summary>
        public void Break()
        {
            HasProblem = true;
            HadProblem = true;
            Revealed = true;
            OnVisual?.Invoke(true);
        }

        public bool Known => Revealed || Inspected;
        public override bool Inspectable => CanBeInspected && !Inspected && !Revealed;

        public override MarkerState Marker
        {
            get
            {
                if (!CanBeInspected && !HasProblem) return MarkerState.None;
                if (!Known) return MarkerState.Unknown;
                return HasProblem ? MarkerState.Problem : MarkerState.None;
            }
        }

        public override string InspectReport() => HasProblem ? ProblemReport : OkReport;

        public override string Status
        {
            get
            {
                if (!Known) return "Condition unknown - inspect it";
                if (HasProblem) return "NEEDS WORK: " + TaskText;
                return HadProblem ? "Fixed" : "OK";
            }
        }

        public override PitAction GetAction(PlayerController p)
        {
            if (!Known)
                return PitAction.Hint("Inspect this first (hold F)");
            if (HasProblem)
            {
                if (p.Tool == FixTool)
                    return new PitAction
                    {
                        Label = FixLabel,
                        Duration = FixSeconds,
                        LoopSound = WorkSound,
                        OnComplete = () =>
                        {
                            HasProblem = false;
                            OnVisual?.Invoke(false);
                            Fx.Puff(transform.position, new Color(0.9f, 0.9f, 0.9f, 0.8f));
                            GM.Correct(DoneMessage);
                        }
                    };
                if (p.Tool == ToolType.None)
                    return PitAction.Hint("You need the " + Names.Tool(FixTool).ToUpper());
                return WrongTool(p, $"Wrong tool! {DisplayName} needs the {Names.Tool(FixTool)}.");
            }
            if (p.Tool == ToolType.None) return PitAction.Hint(DisplayName + " is OK");
            return WrongTool(p, DisplayName + " was fine - unnecessary work.");
        }
    }
}
