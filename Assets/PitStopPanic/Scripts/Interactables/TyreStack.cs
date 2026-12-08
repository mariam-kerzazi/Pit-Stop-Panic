using UnityEngine;

namespace PitStopPanic
{
    /// <summary>A stack of new tyres of one compound (unlimited supply).</summary>
    public class TyreStack : Interactable
    {
        public Compound Compound;

        public void Init(Compound c)
        {
            Compound = c;
            DisplayName = Names.Tyre(c) + " tyres";
            for (int i = 0; i < 4; i++)
            {
                var holder = Shapes.Empty("Layer" + i, transform, new Vector3(0, 0.19f + i * 0.385f, 0), new Vector3(0, 0, 90));
                Models.Tyre(holder.transform, c, false);
            }
            // coloured floor mat + sign post
            Shapes.Box("Mat", transform, new Vector3(0, 0.005f, 0), new Vector3(0.95f, 0.01f, 0.95f), Palette.CompoundColor(c), false);
            var bc = gameObject.AddComponent<BoxCollider>();
            bc.size = new Vector3(0.8f, 1.6f, 0.8f);
            bc.center = new Vector3(0, 0.8f, 0);
        }

        public override string Status
        {
            get
            {
                if (Compound == Compound.Soft) return "Fast, wears quickly (red)";
                if (Compound == Compound.Medium) return "Balanced (yellow)";
                return "Durable, slower (white)";
            }
        }

        public override PitAction GetAction(PlayerController p)
        {
            if (p.Tyre == Compound)
                return new PitAction { Label = "Put tyre back", Duration = 0f, OnComplete = p.ClearTyre };
            return new PitAction
            {
                Label = p.Tyre == Compound.None ? $"Take a {Names.Tyre(Compound)} tyre" : $"Swap for a {Names.Tyre(Compound)} tyre",
                Duration = 0f,
                OnComplete = () => p.TakeTyre(Compound)
            };
        }
    }
}
