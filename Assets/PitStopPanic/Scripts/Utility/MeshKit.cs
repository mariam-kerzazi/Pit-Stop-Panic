using System.Collections.Generic;
using UnityEngine;

namespace PitStopPanic
{
    /// <summary>
    /// Procedural mesh generation: lofts (car body, sidepods), lathes (tyres, wheel covers),
    /// airfoil extrusions (wings) and swept tubes (halo, suspension, hoses).
    /// Triangles are wound so cross(b-a, c-a) points outward (Unity front faces).
    /// </summary>
    public static class MeshKit
    {
        static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

        public struct Section
        {
            public float Z, X, Y, HalfW, HalfH, Power;
            public Section(float z, float y, float hw, float hh, float x = 0f, float power = 3f)
            { Z = z; X = x; Y = y; HalfW = hw; HalfH = hh; Power = power; }
        }

        static Mesh Finish(string name, List<Vector3> v, List<int> t)
        {
            var m = new Mesh { name = name };
            m.SetVertices(v);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Rounded-rectangle (superellipse) point. power 2 = ellipse, higher = boxier.</summary>
        static Vector2 Super(float a, float b, float phi, float power)
        {
            float c = Mathf.Cos(phi), s = Mathf.Sin(phi);
            float e = 2f / power;
            return new Vector2(a * Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), e), b * Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), e));
        }

        /// <summary>Loft rounded sections along +Z (sections ordered by increasing Z), with end caps.</summary>
        public static Mesh Loft(string key, Section[] secs, int ring = 28)
        {
            if (Cache.TryGetValue(key, out var cached) && cached != null) return cached;
            var v = new List<Vector3>();
            var t = new List<int>();
            for (int j = 0; j < secs.Length; j++)
                for (int i = 0; i < ring; i++)
                {
                    var s = secs[j];
                    var p = Super(s.HalfW, s.HalfH, i * Mathf.PI * 2f / ring, s.Power);
                    v.Add(new Vector3(s.X + p.x, s.Y + p.y, s.Z));
                }
            for (int j = 0; j < secs.Length - 1; j++)
                for (int i = 0; i < ring; i++)
                {
                    int i1 = (i + 1) % ring;
                    int a = j * ring + i, b = j * ring + i1, c = (j + 1) * ring + i, d = (j + 1) * ring + i1;
                    t.Add(a); t.Add(b); t.Add(c);
                    t.Add(b); t.Add(d); t.Add(c);
                }
            Cap(v, t, secs[secs.Length - 1], ring, true);
            Cap(v, t, secs[0], ring, false);
            return Cache[key] = Finish(key, v, t);
        }

        static void Cap(List<Vector3> v, List<int> t, Section s, int ring, bool front)
        {
            int c = v.Count;
            v.Add(new Vector3(s.X, s.Y, s.Z));
            for (int i = 0; i < ring; i++)
            {
                var p = Super(s.HalfW, s.HalfH, i * Mathf.PI * 2f / ring, s.Power);
                v.Add(new Vector3(s.X + p.x, s.Y + p.y, s.Z));
            }
            for (int i = 0; i < ring; i++)
            {
                int a = c + 1 + i, b = c + 1 + (i + 1) % ring;
                if (front) { t.Add(c); t.Add(a); t.Add(b); }
                else { t.Add(c); t.Add(b); t.Add(a); }
            }
        }

        /// <summary>
        /// Revolve a profile around the local X axis. Profile points are (radius, x).
        /// Order the profile so its outward side is on the left when walking along it
        /// (e.g. a tread from -x to +x faces outward).
        /// </summary>
        public static Mesh Lathe(string key, Vector2[] profile, int segments = 40)
        {
            if (Cache.TryGetValue(key, out var cached) && cached != null) return cached;
            var v = new List<Vector3>();
            var t = new List<int>();
            for (int j = 0; j < profile.Length; j++)
                for (int i = 0; i < segments; i++)
                {
                    float th = i * Mathf.PI * 2f / segments;
                    v.Add(new Vector3(profile[j].y, profile[j].x * Mathf.Cos(th), profile[j].x * Mathf.Sin(th)));
                }
            for (int j = 0; j < profile.Length - 1; j++)
                for (int i = 0; i < segments; i++)
                {
                    int i1 = (i + 1) % segments;
                    int a = j * segments + i, b = j * segments + i1, c = (j + 1) * segments + i, d = (j + 1) * segments + i1;
                    t.Add(a); t.Add(b); t.Add(c);
                    t.Add(b); t.Add(d); t.Add(c);
                }
            return Cache[key] = Finish(key, v, t);
        }

        /// <summary>Cambered airfoil extruded along X (span), leading edge towards +Z, with end caps.</summary>
        public static Mesh Airfoil(string key, float span, float chord, float thickness, float camber = 0.04f, int n = 14)
        {
            if (Cache.TryGetValue(key, out var cached) && cached != null) return cached;
            // loop in (z, y): trailing edge -> top -> leading edge -> bottom -> back to trailing edge
            var loop = new List<Vector2>();
            for (int k = n; k >= 0; k--) loop.Add(FoilPoint(k / (float)n, chord, thickness, camber, true));
            for (int k = 1; k < n; k++) loop.Add(FoilPoint(k / (float)n, chord, thickness, camber, false));
            int m = loop.Count;
            var v = new List<Vector3>();
            var t = new List<int>();
            float x0 = -span / 2f, x1 = span / 2f;
            foreach (var p in loop) v.Add(new Vector3(x0, p.y, p.x));
            foreach (var p in loop) v.Add(new Vector3(x1, p.y, p.x));
            for (int i = 0; i < m; i++)
            {
                int i1 = (i + 1) % m;
                int a = i, b = i1, c = m + i, d = m + i1;
                t.Add(a); t.Add(b); t.Add(c);
                t.Add(b); t.Add(d); t.Add(c);
            }
            // caps (separate vertices for crisp edges)
            for (int side = 0; side < 2; side++)
            {
                float x = side == 0 ? x0 : x1;
                int c0 = v.Count;
                v.Add(new Vector3(x, 0f, 0f));
                foreach (var p in loop) v.Add(new Vector3(x, p.y, p.x));
                for (int i = 0; i < m; i++)
                {
                    int a = c0 + 1 + i, b = c0 + 1 + (i + 1) % m;
                    if (side == 1) { t.Add(c0); t.Add(a); t.Add(b); }
                    else { t.Add(c0); t.Add(b); t.Add(a); }
                }
            }
            return Cache[key] = Finish(key, v, t);
        }

        static Vector2 FoilPoint(float s, float chord, float th, float camber, bool top)
        {
            float yt = 5f * th * (0.2969f * Mathf.Sqrt(s) - 0.126f * s - 0.3516f * s * s + 0.2843f * s * s * s - 0.1015f * s * s * s * s);
            float yc = -camber * chord * 4f * s * (1f - s); // inverted camber = downforce wing
            float z = chord * (0.5f - s);
            return new Vector2(z, yc + (top ? yt : -yt) * chord);
        }

        /// <summary>Tube swept along a path (local space of the object it is put on).</summary>
        public static Mesh Tube(string key, Vector3[] path, float radius, int ring = 10)
        {
            if (Cache.TryGetValue(key, out var cached) && cached != null) return cached;
            var v = new List<Vector3>();
            var t = new List<int>();
            int n = path.Length;
            for (int j = 0; j < n; j++)
            {
                Vector3 tan = j == 0 ? path[1] - path[0] : j == n - 1 ? path[n - 1] - path[n - 2] : path[j + 1] - path[j - 1];
                tan.Normalize();
                Vector3 nrm = Vector3.Cross(tan, Vector3.up);
                if (nrm.sqrMagnitude < 0.001f) nrm = Vector3.Cross(tan, Vector3.right);
                nrm.Normalize();
                Vector3 bin = Vector3.Cross(tan, nrm);
                for (int i = 0; i < ring; i++)
                {
                    float ph = i * Mathf.PI * 2f / ring;
                    v.Add(path[j] + radius * (Mathf.Cos(ph) * nrm + Mathf.Sin(ph) * bin));
                }
            }
            for (int j = 0; j < n - 1; j++)
                for (int i = 0; i < ring; i++)
                {
                    int i1 = (i + 1) % ring;
                    int a = j * ring + i, b = j * ring + i1, c = (j + 1) * ring + i, d = (j + 1) * ring + i1;
                    t.Add(a); t.Add(b); t.Add(c);
                    t.Add(b); t.Add(d); t.Add(c);
                }
            return Cache[key] = Finish(key, v, t);
        }

        /// <summary>Smooth curve through control points (Catmull-Rom), for hoses and cables.</summary>
        public static Vector3[] Smooth(Vector3[] pts, int perSegment = 6)
        {
            var o = new List<Vector3>();
            for (int i = 0; i < pts.Length - 1; i++)
            {
                Vector3 p0 = pts[Mathf.Max(0, i - 1)], p1 = pts[i], p2 = pts[i + 1], p3 = pts[Mathf.Min(pts.Length - 1, i + 2)];
                for (int k = 0; k < perSegment; k++)
                {
                    float u = k / (float)perSegment, u2 = u * u, u3 = u2 * u;
                    o.Add(0.5f * (2f * p1 + (-p0 + p2) * u + (2f * p0 - 5f * p1 + 4f * p2 - p3) * u2 + (-p0 + 3f * p1 - 3f * p2 + p3) * u3));
                }
            }
            o.Add(pts[pts.Length - 1]);
            return o.ToArray();
        }

        /// <summary>Creates a visual-only GameObject showing a generated mesh.</summary>
        public static GameObject Obj(string name, Transform parent, Mesh mesh, Material mat, Vector3 pos, Vector3? euler = null, Vector3? scale = null)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localRotation = Quaternion.Euler(euler ?? Vector3.zero);
            g.transform.localScale = scale ?? Vector3.one;
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            g.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return g;
        }
    }
}
