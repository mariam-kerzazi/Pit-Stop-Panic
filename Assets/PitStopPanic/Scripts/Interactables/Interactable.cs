using System;
using UnityEngine;

namespace PitStopPanic
{
    /// <summary>
    /// What happens if the player presses/holds Interact on something.
    /// Blocked actions only show a hint (no penalty). Others run for Duration seconds while held.
    /// </summary>
    public class PitAction
    {
        public string Label;
        public float Duration;
        public Action OnComplete;
        public Sfx LoopSound = Sfx.None;
        public bool Blocked;

        public static PitAction Hint(string msg) => new PitAction { Label = msg, Blocked = true };
    }

    public enum MarkerState { None, Unknown, Problem }

    /// <summary>Base class for everything the player can look at and use.</summary>
    public abstract class Interactable : MonoBehaviour
    {
        public string DisplayName = "Object";
        public bool Inspected;

        /// <summary>Can this be inspected (hold F) right now?</summary>
        public virtual bool Inspectable => false;
        public virtual string InspectReport() => "";
        public virtual string Status => null;
        public virtual MarkerState Marker => MarkerState.None;
        public abstract PitAction GetAction(PlayerController p);

        public virtual void OnInspected() { Inspected = true; }

        protected GameManager GM => GameManager.I;

        // ---------- status marker (floating sphere above the part) ----------
        protected Vector3 MarkerOffset = new Vector3(0f, 0.6f, 0f);
        GameObject _marker;
        MarkerState _shownMarker = (MarkerState)(-1);

        protected virtual void LateUpdate()
        {
            var want = (GM != null && GM.State == GameState.Playing) ? Marker : MarkerState.None;
            if (want != _shownMarker)
            {
                _shownMarker = want;
                if (want == MarkerState.None)
                {
                    if (_marker) _marker.SetActive(false);
                }
                else
                {
                    if (_marker == null)
                    {
                        _marker = Shapes.Ball("Marker", transform, MarkerOffset, 0.14f, Palette.Yellow, false);
                        _marker.layer = 2; // Ignore Raycast
                    }
                    _marker.SetActive(true);
                    _marker.GetComponent<Renderer>().sharedMaterial =
                        Mat.Get(want == MarkerState.Problem ? Palette.Red : Palette.Yellow, 0.8f);
                }
            }
            if (_marker && _marker.activeSelf)
            {
                _marker.transform.position = transform.TransformPoint(MarkerOffset) +
                                             Vector3.up * (0.06f * Mathf.Sin(Time.time * 4f));
                float s = 0.14f + 0.03f * Mathf.Sin(Time.time * 6f);
                _marker.transform.localScale = Vector3.one * s / Mathf.Max(0.0001f, transform.lossyScale.x);
            }
        }

        // ---------- hover highlight via MaterialPropertyBlock (no material copies) ----------
        MaterialPropertyBlock _mpb;
        bool _highlighted;

        public void SetHighlight(bool on)
        {
            if (on == _highlighted) return;
            _highlighted = on;
            ApplyHighlight(on);
        }

        public void RefreshHighlight()
        {
            if (!_highlighted) return;
            ApplyHighlight(false);
            ApplyHighlight(true);
        }

        void ApplyHighlight(bool on)
        {
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            foreach (var r in GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer) continue;
                _mpb.Clear();
                if (on && r.sharedMaterial != null)
                {
                    var c = Color.Lerp(Mat.GetColor(r.sharedMaterial), new Color(1f, 0.95f, 0.55f), 0.45f);
                    _mpb.SetColor("_BaseColor", c);
                    _mpb.SetColor("_Color", c);
                }
                r.SetPropertyBlock(_mpb);
            }
        }

        // ---------- shared helpers for subclasses ----------
        protected PitAction WrongTool(PlayerController p, string reason)
        {
            return new PitAction
            {
                Label = "Use " + Names.Tool(p.Tool) + " on " + DisplayName,
                Duration = 0.6f,
                LoopSound = Sfx.Wrench,
                OnComplete = () => GM.Mistake(reason, transform.position)
            };
        }
    }
}
