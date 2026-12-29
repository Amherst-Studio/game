using System.Collections.Generic;
using UnityEngine;

namespace Amherst
{
    // letters.py packs eleven Barlow glyphs per row in the upper right of Circuit.
    internal static class Props32Letters
    {
        const string Glyphs = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789:.-$'";
        static readonly byte[] Widths = {
            65,53,54,54,50,50,54,53,17,53,57,51,62,57,55,54,53,54,54,55,54,59,
            79,60,59,50,50,29,50,49,56,49,49,48,49,49,18,18,37,52,17
        };

        internal static void Append(string text, Vector3 mid, float wide, float tall,
            List<Vector3> vertices, List<Vector2> uv, List<int> indices)
        {
            int pixels = 0;
            foreach (char c in text)
            {
                int glyph = Glyphs.IndexOf(char.ToUpperInvariant(c));
                pixels += glyph < 0 ? 29 : Widths[glyph] + 6;
            }
            float scale = Mathf.Min(tall / 72, wide / Mathf.Max(1, pixels));
            float pen = mid.x - (pixels - 6) * scale * .5f;
            foreach (char c in text)
            {
                int glyph = Glyphs.IndexOf(char.ToUpperInvariant(c));
                if (glyph < 0) { pen += 29 * scale; continue; }
                int width = Widths[glyph];
                float u = (1024 + glyph % 11 * 93 + 3) / 2048f;
                float v = 1 - (glyph / 11 * 124 + 99) / 2048f;
                float right = u + (width + 4) / 2048f, top = v + 94 / 2048f;
                int i = vertices.Count;
                float x0 = pen - 2 * scale, x1 = pen + (width + 2) * scale;
                float y0 = mid.y - 49 * scale, y1 = mid.y + 45 * scale;
                vertices.Add(new Vector3(x0, y0, mid.z));
                vertices.Add(new Vector3(x0, y1, mid.z));
                vertices.Add(new Vector3(x1, y1, mid.z));
                vertices.Add(new Vector3(x1, y0, mid.z));
                uv.Add(new Vector2(u,v)); uv.Add(new Vector2(u,top));
                uv.Add(new Vector2(right,top)); uv.Add(new Vector2(right,v));
                indices.Add(i); indices.Add(i+1); indices.Add(i+2);
                indices.Add(i); indices.Add(i+2); indices.Add(i+3);
                pen += (width + 6) * scale;
            }
        }
    }
}
