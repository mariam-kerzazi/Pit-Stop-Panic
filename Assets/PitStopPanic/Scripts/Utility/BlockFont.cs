using System.Collections.Generic;
using UnityEngine;

namespace PitStopPanic
{
    /// <summary>
    /// Solid 3D lettering for signs and livery, built as a mesh from a 5x7 pixel font.
    /// Unlike Unity's TextMesh it is depth-tested and single-sided, so it never shows
    /// through walls or appears mirrored from behind. Text faces -Z (readable from a camera
    /// looking along +Z), the same convention as TextMesh.
    /// </summary>
    public static class BlockFont
    {
        static readonly Dictionary<char, string[]> Glyphs = new Dictionary<char, string[]>
        {
            {'A', new[]{" ### ","#   #","#   #","#####","#   #","#   #","#   #"}},
            {'B', new[]{"#### ","#   #","#   #","#### ","#   #","#   #","#### "}},
            {'C', new[]{" ### ","#   #","#    ","#    ","#    ","#   #"," ### "}},
            {'D', new[]{"#### ","#   #","#   #","#   #","#   #","#   #","#### "}},
            {'E', new[]{"#####","#    ","#    ","#### ","#    ","#    ","#####"}},
            {'F', new[]{"#####","#    ","#    ","#### ","#    ","#    ","#    "}},
            {'G', new[]{" ### ","#   #","#    ","# ###","#   #","#   #"," ####"}},
            {'H', new[]{"#   #","#   #","#   #","#####","#   #","#   #","#   #"}},
            {'I', new[]{" ### ","  #  ","  #  ","  #  ","  #  ","  #  "," ### "}},
            {'J', new[]{"  ###","   # ","   # ","   # ","   # ","#  # "," ##  "}},
            {'K', new[]{"#   #","#  # ","# #  ","##   ","# #  ","#  # ","#   #"}},
            {'L', new[]{"#    ","#    ","#    ","#    ","#    ","#    ","#####"}},
            {'M', new[]{"#   #","## ##","# # #","# # #","#   #","#   #","#   #"}},
            {'N', new[]{"#   #","##  #","# # #","#  ##","#   #","#   #","#   #"}},
            {'O', new[]{" ### ","#   #","#   #","#   #","#   #","#   #"," ### "}},
            {'P', new[]{"#### ","#   #","#   #","#### ","#    ","#    ","#    "}},
            {'Q', new[]{" ### ","#   #","#   #","#   #","# # #","#  # "," ## #"}},
            {'R', new[]{"#### ","#   #","#   #","#### ","# #  ","#  # ","#   #"}},
            {'S', new[]{" ####","#    ","#    "," ### ","    #","    #","#### "}},
            {'T', new[]{"#####","  #  ","  #  ","  #  ","  #  ","  #  ","  #  "}},
            {'U', new[]{"#   #","#   #","#   #","#   #","#   #","#   #"," ### "}},
            {'V', new[]{"#   #","#   #","#   #","#   #","#   #"," # # ","  #  "}},
            {'W', new[]{"#   #","#   #","#   #","# # #","# # #","# # #"," # # "}},
            {'X', new[]{"#   #","#   #"," # # ","  #  "," # # ","#   #","#   #"}},
            {'Y', new[]{"#   #","#   #"," # # ","  #  ","  #  ","  #  ","  #  "}},
            {'Z', new[]{"#####","    #","   # ","  #  "," #   ","#    ","#####"}},
            {'0', new[]{" ### ","#   #","#  ##","# # #","##  #","#   #"," ### "}},
            {'1', new[]{"  #  "," ##  ","  #  ","  #  ","  #  ","  #  "," ### "}},
            {'2', new[]{" ### ","#   #","    #","   # ","  #  "," #   ","#####"}},
            {'3', new[]{"#### ","    #","    #"," ### ","    #","    #","#### "}},
            {'4', new[]{"   # ","  ## "," # # ","#  # ","#####","   # ","   # "}},
            {'5', new[]{"#####","#    ","#### ","    #","    #","#   #"," ### "}},
            {'6', new[]{" ### ","#    ","#    ","#### ","#   #","#   #"," ### "}},
            {'7', new[]{"#####","    #","   # ","  #  "," #   "," #   "," #   "}},
            {'8', new[]{" ### ","#   #","#   #"," ### ","#   #","#   #"," ### "}},
            {'9', new[]{" ### ","#   #","#   #"," ####","    #","    #"," ### "}},
            {'#', new[]{" # # "," # # ","#####"," # # ","#####"," # # "," # # "}},
            {'-', new[]{"     ","     ","     ","#####","     ","     ","     "}},
            {'.', new[]{"     ","     ","     ","     ","     ","     ","  #  "}},
            {'!', new[]{"  #  ","  #  ","  #  ","  #  ","  #  ","     ","  #  "}},
        };

        static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

        /// <summary>Mesh for a line of text, centred on the origin, letters <paramref name="height"/> metres tall.</summary>
        public static Mesh Build(string text, float height)
        {
            text = text.ToUpperInvariant();
            string key = text + "|" + height.ToString("F3");
            if (Cache.TryGetValue(key, out var cached) && cached != null) return cached;

            float px = height / 7f;
            int cols = text.Length * 6 - 1;
            float ox = -cols * px / 2f, oy = -height / 2f;
            var v = new List<Vector3>();
            var t = new List<int>();
            for (int ci = 0; ci < text.Length; ci++)
            {
                if (!Glyphs.TryGetValue(text[ci], out var g)) continue; // spaces and unknown characters
                for (int row = 0; row < 7; row++)
                {
                    string line = g[row];
                    int col = 0;
                    while (col < 5)
                    {
                        if (line[col] != '#') { col++; continue; }
                        int start = col;
                        while (col < 5 && line[col] == '#') col++;
                        // one quad per horizontal run of lit pixels
                        float x0 = ox + (ci * 6 + start) * px, x1 = ox + (ci * 6 + col) * px;
                        float y1 = oy + (7 - row) * px, y0 = y1 - px;
                        int a = v.Count;
                        v.Add(new Vector3(x0, y0, 0)); v.Add(new Vector3(x0, y1, 0));
                        v.Add(new Vector3(x1, y0, 0)); v.Add(new Vector3(x1, y1, 0));
                        t.Add(a); t.Add(a + 1); t.Add(a + 2);
                        t.Add(a + 1); t.Add(a + 3); t.Add(a + 2);
                    }
                }
            }
            var m = new Mesh { name = "Text_" + text };
            m.SetVertices(v);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return Cache[key] = m;
        }
    }
}
