using UnityEngine;

namespace PitStopPanic
{
    /// <summary>Pit-wall release lever ("lollipop"). Pulling it sends the car back on track.</summary>
    public class ReleaseLever : Interactable
    {
        Renderer _red, _green;
        Transform _handle;

        public void Build()
        {
            DisplayName = "Release Lever";
            MarkerOffset = new Vector3(0, 1.9f, 0);
            Shapes.Box("Post", transform, new Vector3(0, 0.6f, 0), new Vector3(0.15f, 1.2f, 0.15f), Palette.Carbon);
            Shapes.Box("Panel", transform, new Vector3(0, 1.25f, 0), new Vector3(0.55f, 0.35f, 0.18f), Palette.Teal);
            _handle = Shapes.Empty("HandlePivot", transform, new Vector3(0, 1.3f, -0.1f)).transform;
            Shapes.Box("Handle", _handle, new Vector3(0, 0.18f, 0), new Vector3(0.06f, 0.36f, 0.06f), Palette.Steel, false, null, 0.8f, 0.8f);
            Shapes.Ball("Knob", _handle, new Vector3(0, 0.38f, 0), 0.12f, Palette.Red, false);
            // Lights on top: red = hold, green = go
            _red = Shapes.Ball("Red", transform, new Vector3(-0.12f, 1.55f, -0.05f), 0.13f, Palette.Red, false).GetComponent<Renderer>();
            _green = Shapes.Ball("Green", transform, new Vector3(0.12f, 1.55f, -0.05f), 0.13f, Palette.Green, false).GetComponent<Renderer>();
            Shapes.Label("RELEASE", transform, new Vector3(0, 1.2f, -0.1f), 0.024f, Color.white, Vector3.zero);
            var bc = gameObject.AddComponent<BoxCollider>();
            bc.size = new Vector3(0.8f, 1.9f, 0.6f);
            bc.center = new Vector3(0, 0.95f, 0);
            SetGo(false);
        }

        public void SetGo(bool go)
        {
            _red.sharedMaterial = Mat.Get(go ? new Color(0.25f, 0.05f, 0.05f) : Palette.Red, 0.8f);
            _green.sharedMaterial = Mat.Get(go ? Palette.Green : new Color(0.05f, 0.2f, 0.08f), 0.8f);
            _handle.localRotation = Quaternion.Euler(go ? -55f : 0f, 0, 0);
        }

        public override string Status => "Release only when EVERYTHING is done and the car is on the ground";

        public override PitAction GetAction(PlayerController p)
        {
            return new PitAction
            {
                Label = "RELEASE THE CAR",
                Duration = 0.4f,
                OnComplete = () => GM.ReleaseCar()
            };
        }
    }
}
