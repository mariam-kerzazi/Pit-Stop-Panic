using UnityEngine;

namespace PitStopPanic
{
    /// <summary>Particle effects created from code: sparks, puffs, smoke and confetti.</summary>
    public static class Fx
    {
        static ParticleSystem NewSystem(string name, Vector3 pos, Transform parent = null)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = Mat.Particle;
            return ps;
        }

        public static void Burst(Vector3 pos, Color color, int count = 20, float speed = 3f, float size = 0.06f,
            float life = 0.6f, float gravity = 1f)
        {
            var ps = NewSystem("FX_Burst", pos);
            var main = ps.main;
            main.loop = false;
            main.duration = 0.5f;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
            main.startColor = color;
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission;
            em.rateOverTime = 0f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.05f;
            ps.Play();
            ps.Emit(count);
            Object.Destroy(ps.gameObject, life + 1f);
        }

        public static void Sparks(Vector3 pos) => Burst(pos, new Color(1f, 0.75f, 0.2f), 30, 5f, 0.05f, 0.5f, 2f);
        public static void Puff(Vector3 pos, Color c) => Burst(pos, c, 25, 1.5f, 0.15f, 0.8f, -0.1f);

        public static void Confetti(Vector3 pos)
        {
            Color[] cols = { Palette.Teal, Palette.Orange, Palette.Yellow, Palette.White, Palette.Green };
            foreach (var c in cols) Burst(pos, c, 40, 7f, 0.1f, 2.0f, 0.6f);
        }

        /// <summary>Looping smoke column (e.g. an overheating brake). Toggle with SetEmitting.</summary>
        public static ParticleSystem Smoke(Transform parent, Vector3 worldPos)
        {
            var ps = NewSystem("FX_Smoke", worldPos, parent);
            var main = ps.main;
            main.loop = true;
            main.duration = 1f;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.0f, 1.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
            main.startColor = new Color(0.55f, 0.55f, 0.55f, 0.6f);
            main.gravityModifier = -0.15f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission;
            em.rateOverTime = 18f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.15f;
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.6f));
            return ps;
        }

        public static void SetEmitting(ParticleSystem ps, bool on)
        {
            if (ps == null) return;
            if (on && !ps.isPlaying) ps.Play();
            if (!on && ps.isPlaying) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }
}
