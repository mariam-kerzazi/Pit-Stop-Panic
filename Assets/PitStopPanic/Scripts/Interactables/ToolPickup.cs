using UnityEngine;

namespace PitStopPanic
{
    /// <summary>A tool resting on the workbench. Picking one up returns any tool you were holding.</summary>
    public class ToolPickup : Interactable
    {
        public ToolType Type;
        GameObject _model;

        public void Init(ToolType type)
        {
            Type = type;
            DisplayName = Names.Tool(type);
            _model = Models.Tool(type, transform);
            _model.transform.localRotation = Quaternion.Euler(0, 90, 0);
            if (type == ToolType.CarJack) _model.transform.localScale = Vector3.one * 0.9f;
            var bc = gameObject.AddComponent<BoxCollider>();
            bc.size = new Vector3(0.9f, 0.45f, 0.6f);
            bc.center = new Vector3(0, 0.1f, 0);
        }

        public bool OnRack => _model.activeSelf;

        public void SetOnRack(bool on)
        {
            _model.SetActive(on);
            GetComponent<Collider>().enabled = true; // still clickable to return a tool
        }

        public override string Status => OnRack ? "On the workbench" : "In your hand";

        public override PitAction GetAction(PlayerController p)
        {
            if (p.Tool == Type)
                return new PitAction { Label = "Put back " + DisplayName, Duration = 0f, OnComplete = p.ReturnTool };
            return new PitAction
            {
                Label = p.Tool == ToolType.None ? "Pick up " + DisplayName : $"Swap for {DisplayName}",
                Duration = 0f,
                OnComplete = () => p.EquipTool(Type)
            };
        }
    }
}
