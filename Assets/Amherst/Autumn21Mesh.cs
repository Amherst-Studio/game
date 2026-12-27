using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Procedural mid-October New England props: meshes (LOD0 full + LOD1 simple),
// one shared palette+signs texture atlas, and an emission mask for carved pumpkins at night.
// Every mesh stands on y=0 with front facing +Z, smooth outward normals, and verified winding.
namespace Amherst
{
    internal static class Autumn21Mesh
    {
        // Prop catalog indices.
        public const int PumpkinBase = 0;         // 20 variants: 5 shapes x 4 colors (3 oranges + white)
        public const int PumpkinShapes = 5;
        public const int PumpkinColors = 4;
        public const int PumpkinCount = PumpkinShapes * PumpkinColors; // 20
        public const int CarvedBase = 20;         // 4 jack-o'-lantern faces
        public const int CarvedCount = 4;
        public const int HaySquare = 24;
        public const int HayRound = 25;
        public const int CornBundle = 26;
        public const int ScarecrowBase = 27;      // 3 poses with crooked hat
        public const int ScarecrowCount = 3;
        public const int MumBase = 30;            // 3 colors: yellow, rust, purple
        public const int MumCount = 3;
        public const int LeafPile = 33;
        public const int Wreath = 34;
        public const int FarmStand = 35;
        public const int Wheelbarrow = 36;
        public const int SignBase = 37;           // 14 hand-written yard signs
        public const int SignCount = 14;
        public const int KindCount = SignBase + SignCount; // 51 total prop kinds

        // Debris meshes (not part of the static prop catalog; drawn in dedicated pooled batches).
        public const int ShardCount = 3;

        public static int PumpkinKind(int shape, int color) =>
            PumpkinBase + (Mathf.Clamp(color, 0, PumpkinColors - 1) * PumpkinShapes) + Mathf.Clamp(shape, 0, PumpkinShapes - 1);

        public static bool IsPumpkin(int kind) => kind >= PumpkinBase && kind < CarvedBase + CarvedCount;
        public static bool IsCarved(int kind) => kind >= CarvedBase && kind < CarvedBase + CarvedCount;
        public static bool IsHay(int kind) => kind == HaySquare || kind == HayRound;
        public static bool IsPhysicsProp(int kind) => IsPumpkin(kind) || IsHay(kind) || kind == LeafPile || kind == FarmStand;

        public static readonly string[] SignTexts = {
            "FRESH CIDER",
            "YOU PICK",
            "FREE KITTENS\n(ONE IS A RACCOON)",
            "SLOW DOWN,\nWE HAVE A GOOSE",
            "HONESTY BOX\n$5 CIDER",
            "PUMPKINS $4\nBIG ONES $7",
            "CIDER DONUTS\nAT DAWN",
            "WATCH FOR\nTURKEYS",
            "APPLES &\nSQUASH ->",
            "FRESH EGGS\nLEAVE $5",
            "NO TURNIPS\nTODAY",
            "BEWARE OF\nBARN CAT",
            "SWEET CORN\nALL GONE",
            "LEAF PEEPING\nZONE"
        };

        // Atlas layout: 1024 x 512.
        // Left 512 x 512: 8 x 8 swatches (64 x 64 px each).
        // Right 512 x 512: 4 x 4 sign panels (128 x 128 px each; 14 yard signs + 1 farm stand placard + 1 spare).
        const int AtlasW = 1024, AtlasH = 512;
        const int SwatchCols = 8, SwatchRows = 8, SwatchPx = 64;
        const int SignCols = 4, SignRows = 4, SignPx = 128;

        enum Swatch
        {
            OrangeDeep = 0,
            OrangeBright = 1,
            OrangePale = 2,
            PumpkinWhite = 3,
            Stem = 4,
            PumpkinFlesh = 5,
            CarvedRim = 6,
            CarvedGlow = 7,
            HayGold = 8,
            HayDark = 9,
            Twine = 10,
            CornHusk = 11,
            CornCob = 12,
            WoodWeathered = 13,
            WoodWarm = 14,
            WoodDark = 15,
            Burlap = 16,
            FlannelRed = 17,
            FlannelGold = 18,
            FlannelGreen = 19,
            Denim = 20,
            HatFelt = 21,
            HatBand = 22,
            Terracotta = 23,
            Soil = 24,
            FoliageDark = 25,
            MumYellow = 26,
            MumRust = 27,
            MumPurple = 28,
            LeafRed = 29,
            LeafOrange = 30,
            LeafGold = 31,
            LeafBrown = 32,
            Twig = 33,
            Ribbon = 34,
            Berry = 35,
            AppleRed = 36,
            AppleGreen = 37,
            SquashTan = 38,
            SquashGreen = 39,
            CiderAmber = 40,
            CapRed = 41,
            Iron = 42,
            RoofShingle = 43,
            Count = 44
        }

        static readonly Color32[] SwatchColors = {
            C(198, 78, 16),   // OrangeDeep
            C(226, 114, 22),  // OrangeBright
            C(234, 156, 62),  // OrangePale
            C(226, 222, 206), // PumpkinWhite
            C(76, 86, 44),    // Stem
            C(238, 148, 42),  // PumpkinFlesh
            C(112, 46, 12),   // CarvedRim
            C(86, 36, 8),     // CarvedGlow (dark warm hollow by day; emissive candle orange at night)
            C(196, 166, 90),  // HayGold
            C(166, 134, 68),  // HayDark
            C(94, 68, 42),    // Twine
            C(192, 164, 98),  // CornHusk
            C(176, 98, 36),   // CornCob
            C(126, 102, 78),  // WoodWeathered
            C(156, 112, 68),  // WoodWarm
            C(82, 58, 40),    // WoodDark
            C(186, 158, 118), // Burlap
            C(158, 46, 38),   // FlannelRed
            C(186, 136, 44),  // FlannelGold
            C(54, 92, 58),    // FlannelGreen
            C(58, 82, 118),   // Denim
            C(62, 50, 44),    // HatFelt
            C(148, 62, 34),   // HatBand
            C(178, 92, 58),   // Terracotta
            C(64, 48, 36),    // Soil
            C(58, 94, 42),    // FoliageDark
            C(228, 178, 32),  // MumYellow
            C(168, 62, 28),   // MumRust
            C(128, 52, 122),  // MumPurple
            C(172, 42, 28),   // LeafRed
            C(212, 102, 24),  // LeafOrange
            C(218, 168, 36),  // LeafGold
            C(122, 74, 38),   // LeafBrown
            C(96, 72, 48),    // Twig
            C(142, 32, 38),   // Ribbon
            C(196, 34, 26),   // Berry
            C(176, 32, 28),   // AppleRed
            C(138, 166, 52),  // AppleGreen
            C(208, 164, 104), // SquashTan
            C(48, 84, 44),    // SquashGreen
            C(164, 86, 22),   // CiderAmber
            C(184, 38, 32),   // CapRed
            C(56, 58, 62),    // Iron
            C(88, 76, 68)     // RoofShingle
        };

        static Color32 C(int r, int g, int b) => new Color32((byte)r, (byte)g, (byte)b, 255);

        public static void BuildAtlas(out Texture2D albedo, out Texture2D emissionMask)
        {
            albedo = new Texture2D(AtlasW, AtlasH, TextureFormat.RGBA32, true, false)
            {
                name = "Autumn21Atlas",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4
            };
            var px = new Color32[AtlasW * AtlasH];

            // Fill swatches in left 512 x 512.
            for (int t = 0; t < (int)Swatch.Count; t++)
            {
                int ox = (t % SwatchCols) * SwatchPx;
                int oy = (t / SwatchCols) * SwatchPx;
                var sw = (Swatch)t;
                var baseCol = (Color)SwatchColors[t];
                for (int y = 0; y < SwatchPx; y++)
                {
                    float v = y / (SwatchPx - 1f);
                    for (int x = 0; x < SwatchPx; x++)
                    {
                        float u = x / (SwatchPx - 1f);
                        float shade = Mathf.Lerp(.78f, 1.06f, Mathf.SmoothStep(0f, 1f, v * 1.4f));
                        float grain = (Valley.Hash01(x + t * 83, y) - .5f) * .08f +
                                      (Mathf.PerlinNoise(x * .13f + t * 2.7f, y * .13f) - .5f) * .14f;
                        var col = baseCol;
                        switch (sw)
                        {
                            case Swatch.OrangeDeep:
                            case Swatch.OrangeBright:
                            case Swatch.OrangePale:
                            case Swatch.PumpkinWhite:
                                grain += Mathf.Sin(u * Mathf.PI * 10f) * .06f;
                                break;
                            case Swatch.HayGold:
                            case Swatch.HayDark:
                            case Swatch.CornHusk:
                                grain += (Mathf.PerlinNoise(x * .55f + t, y * .06f) - .5f) * .45f;
                                break;
                            case Swatch.WoodWeathered:
                            case Swatch.WoodWarm:
                            case Swatch.WoodDark:
                            case Swatch.RoofShingle:
                                grain += (Mathf.PerlinNoise(x * .05f + t, y * .45f) - .5f) * .38f;
                                break;
                            case Swatch.FlannelRed:
                            case Swatch.FlannelGold:
                            case Swatch.FlannelGreen:
                                if ((x % 16) < 3 || (y % 16) < 3) col *= .58f;
                                else if ((x % 16) == 8 || (y % 16) == 8) col *= 1.15f;
                                break;
                            case Swatch.Burlap:
                                if (((x + y) & 3) == 0) grain -= .16f;
                                break;
                            case Swatch.MumYellow:
                            case Swatch.MumRust:
                            case Swatch.MumPurple:
                                grain += (Mathf.PerlinNoise(x * .42f + t, y * .42f) - .5f) * .32f;
                                break;
                            case Swatch.CarvedGlow:
                                shade = 1f;
                                grain = (Mathf.PerlinNoise(x * .16f, y * .16f) - .5f) * .12f;
                                break;
                        }
                        float k = Mathf.Clamp(shade * (1f + grain), .2f, 1.35f);
                        px[(oy + y) * AtlasW + (ox + x)] = new Color(
                            Mathf.Clamp01(col.r * k),
                            Mathf.Clamp01(col.g * k),
                            Mathf.Clamp01(col.b * k),
                            1f);
                    }
                }
            }

            // Fill 14 yard signs + 1 farm stand price placard in right 512 x 512.
            for (int s = 0; s < SignCount + 1; s++)
            {
                int ox = 512 + (s % SignCols) * SignPx;
                int oy = (s / SignCols) * SignPx;
                string text = s < SignCount ? SignTexts[s] : "FRESH CIDER\n$5 / JUG";
                PaintSignTile(px, ox, oy, s, text);
            }

            bool keepReadable = Valley.Has("-autumn21Probe");
            albedo.SetPixels32(px);
            albedo.Apply(true, !keepReadable);

            // Emission mask: 256 x 128 (quarter resolution of atlas), pure black everywhere
            // except white inside the CarvedGlow swatch (inset by 2 px to eliminate mip bleed).
            const int ew = 256, eh = 128;
            emissionMask = new Texture2D(ew, eh, TextureFormat.RGBA32, false, true)
            {
                name = "Autumn21Emission",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Point
            };
            var epx = new Color32[ew * eh];
            var black = new Color32(0, 0, 0, 255);
            for (int i = 0; i < epx.Length; i++) epx[i] = black;

            int gx0 = ((int)Swatch.CarvedGlow % SwatchCols) * (SwatchPx / 4);
            int gy0 = ((int)Swatch.CarvedGlow / SwatchCols) * (SwatchPx / 4);
            int cell = SwatchPx / 4; // 16 px
            var glowWhite = new Color32(255, 255, 255, 255);
            for (int y = 2; y < cell - 2; y++)
                for (int x = 2; x < cell - 2; x++)
                    epx[(gy0 + y) * ew + (gx0 + x)] = glowWhite;

            emissionMask.SetPixels32(epx);
            emissionMask.Apply(false, !keepReadable);
        }

        // Paint one 128x128 hand-written wooden yard sign into the atlas.
        static void PaintSignTile(Color32[] px, int ox, int oy, int seed, string text)
        {
            // Rustic board background palette (aged white, warm cream, pale cedar, weathered yellow, faded barn wood).
            Color[] boardColors = {
                new Color(.86f, .82f, .72f),
                new Color(.82f, .72f, .54f),
                new Color(.90f, .86f, .74f),
                new Color(.78f, .64f, .44f),
                new Color(.88f, .80f, .62f)
            };
            Color[] inkColors = {
                new Color(.14f, .11f, .09f),
                new Color(.42f, .10f, .08f),
                new Color(.12f, .24f, .14f),
                new Color(.18f, .12f, .10f),
                new Color(.34f, .14f, .08f)
            };
            var bg = boardColors[seed % boardColors.Length];
            var ink = inkColors[(seed * 3 + 1) % inkColors.Length];

            // Wood planks, grain and slightly weathered border.
            for (int y = 0; y < SignPx; y++)
            {
                for (int x = 0; x < SignPx; x++)
                {
                    float g = (Mathf.PerlinNoise(x * .06f + seed * 4.1f, y * .34f) - .5f) * .16f;
                    float edge = Mathf.Min(Mathf.Min(x, SignPx - 1 - x), Mathf.Min(y, SignPx - 1 - y));
                    float border = edge < 5 ? .72f : edge < 8 ? .86f : 1f;
                    if (y == 63 || y == 64) border *= .84f; // subtle plank seam
                    float k = (1f + g) * border;
                    px[(oy + y) * AtlasW + (ox + x)] = new Color(
                        Mathf.Clamp01(bg.r * k),
                        Mathf.Clamp01(bg.g * k),
                        Mathf.Clamp01(bg.b * k),
                        1f);
                }
            }

            // Two rustic nail heads at top and bottom center.
            DrawDot(px, ox + SignPx / 2, oy + 12, 2, new Color(.22f, .22f, .24f));
            DrawDot(px, ox + SignPx / 2, oy + SignPx - 13, 2, new Color(.22f, .22f, .24f));

            // Split lines and render hand-written 5x7 brush letters centered in the tile.
            string[] lines = text.Split('\n');
            int lineCount = lines.Length;
            int maxLen = 1;
            for (int i = 0; i < lineCount; i++) if (lines[i].Length > maxLen) maxLen = lines[i].Length;

            int charW = CharWidth(maxLen);
            int glyphW = GlyphWidth(maxLen);
            int glyphH = Mathf.Clamp(Mathf.RoundToInt(glyphW * 1.45f), 8, 18);
            int lineStep = glyphH + 8;
            int totalH = lineCount * glyphH + (lineCount - 1) * 8;
            // Texture Y=0 is bottom; draw top line at higher Y.
            int topY = oy + (SignPx + totalH) / 2 - glyphH;

            for (int li = 0; li < lineCount; li++)
            {
                string line = lines[li];
                int lineW = line.Length * charW - 2;
                int startX = ox + (SignPx - lineW) / 2;
                int baseY = topY - li * lineStep;
                for (int ci = 0; ci < line.Length; ci++)
                {
                    char ch = line[ci];
                    if (ch == ' ') continue;
                    int wobbleY = (int)Mathf.Round((Valley.Hash01(seed * 31 + ci, li + 7) - .5f) * 2.2f);
                    DrawGlyph(px, startX + ci * charW, baseY + wobbleY, glyphW, glyphH, ch, ink);
                }
            }
        }

        static int CharWidth(int longestLine) => Mathf.Clamp((SignPx - 20) / Mathf.Max(1, longestLine), 6, 11);
        // Never under the font's 5 columns: a narrower letter loses a stroke.
        internal static int GlyphWidth(int longestLine) => Mathf.Max(5, CharWidth(longestLine) - 2);

        static void DrawDot(Color32[] px, int cx, int cy, int r, Color col)
        {
            var c32 = (Color32)col;
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                {
                    if (dx * dx + dy * dy > r * r + 1) continue;
                    int x = cx + dx, y = cy + dy;
                    if ((uint)x < AtlasW && (uint)y < AtlasH) px[y * AtlasW + x] = c32;
                }
        }

        // Compact 5x7 bitmap font for uppercase letters, digits, and sign punctuation.
        static readonly Dictionary<char, byte[]> Font5x7 = new Dictionary<char, byte[]>
        {
            ['A'] = new byte[] { 0x0E, 0x11, 0x11, 0x1F, 0x11, 0x11, 0x11 },
            ['B'] = new byte[] { 0x1E, 0x11, 0x11, 0x1E, 0x11, 0x11, 0x1E },
            ['C'] = new byte[] { 0x0E, 0x11, 0x10, 0x10, 0x10, 0x11, 0x0E },
            ['D'] = new byte[] { 0x1C, 0x12, 0x11, 0x11, 0x11, 0x12, 0x1C },
            ['E'] = new byte[] { 0x1F, 0x10, 0x10, 0x1E, 0x10, 0x10, 0x1F },
            ['F'] = new byte[] { 0x1F, 0x10, 0x10, 0x1E, 0x10, 0x10, 0x10 },
            ['G'] = new byte[] { 0x0E, 0x11, 0x10, 0x17, 0x11, 0x11, 0x0E },
            ['H'] = new byte[] { 0x11, 0x11, 0x11, 0x1F, 0x11, 0x11, 0x11 },
            ['I'] = new byte[] { 0x0E, 0x04, 0x04, 0x04, 0x04, 0x04, 0x0E },
            ['J'] = new byte[] { 0x07, 0x02, 0x02, 0x02, 0x12, 0x12, 0x0C },
            ['K'] = new byte[] { 0x11, 0x12, 0x14, 0x18, 0x14, 0x12, 0x11 },
            ['L'] = new byte[] { 0x10, 0x10, 0x10, 0x10, 0x10, 0x10, 0x1F },
            ['M'] = new byte[] { 0x11, 0x1B, 0x15, 0x15, 0x11, 0x11, 0x11 },
            ['N'] = new byte[] { 0x11, 0x19, 0x15, 0x13, 0x11, 0x11, 0x11 },
            ['O'] = new byte[] { 0x0E, 0x11, 0x11, 0x11, 0x11, 0x11, 0x0E },
            ['P'] = new byte[] { 0x1E, 0x11, 0x11, 0x1E, 0x10, 0x10, 0x10 },
            ['Q'] = new byte[] { 0x0E, 0x11, 0x11, 0x11, 0x15, 0x12, 0x0D },
            ['R'] = new byte[] { 0x1E, 0x11, 0x11, 0x1E, 0x14, 0x12, 0x11 },
            ['S'] = new byte[] { 0x0F, 0x10, 0x10, 0x0E, 0x01, 0x01, 0x1E },
            ['T'] = new byte[] { 0x1F, 0x04, 0x04, 0x04, 0x04, 0x04, 0x04 },
            ['U'] = new byte[] { 0x11, 0x11, 0x11, 0x11, 0x11, 0x11, 0x0E },
            ['V'] = new byte[] { 0x11, 0x11, 0x11, 0x11, 0x11, 0x0A, 0x04 },
            ['W'] = new byte[] { 0x11, 0x11, 0x11, 0x15, 0x15, 0x1B, 0x11 },
            ['X'] = new byte[] { 0x11, 0x11, 0x0A, 0x04, 0x0A, 0x11, 0x11 },
            ['Y'] = new byte[] { 0x11, 0x11, 0x0A, 0x04, 0x04, 0x04, 0x04 },
            ['Z'] = new byte[] { 0x1F, 0x01, 0x02, 0x04, 0x08, 0x10, 0x1F },
            ['0'] = new byte[] { 0x0E, 0x11, 0x13, 0x15, 0x19, 0x11, 0x0E },
            ['1'] = new byte[] { 0x04, 0x0C, 0x04, 0x04, 0x04, 0x04, 0x0E },
            ['2'] = new byte[] { 0x0E, 0x11, 0x01, 0x06, 0x08, 0x10, 0x1F },
            ['3'] = new byte[] { 0x1E, 0x01, 0x01, 0x0E, 0x01, 0x01, 0x1E },
            ['4'] = new byte[] { 0x02, 0x06, 0x0A, 0x12, 0x1F, 0x02, 0x02 },
            ['5'] = new byte[] { 0x1F, 0x10, 0x1E, 0x01, 0x01, 0x11, 0x0E },
            ['6'] = new byte[] { 0x06, 0x08, 0x10, 0x1E, 0x11, 0x11, 0x0E },
            ['7'] = new byte[] { 0x1F, 0x01, 0x02, 0x04, 0x08, 0x08, 0x08 },
            ['8'] = new byte[] { 0x0E, 0x11, 0x11, 0x0E, 0x11, 0x11, 0x0E },
            ['9'] = new byte[] { 0x0E, 0x11, 0x11, 0x0F, 0x01, 0x02, 0x0C },
            ['$'] = new byte[] { 0x04, 0x0F, 0x14, 0x0E, 0x05, 0x1E, 0x04 },
            ['('] = new byte[] { 0x02, 0x04, 0x08, 0x08, 0x08, 0x04, 0x02 },
            [')'] = new byte[] { 0x08, 0x04, 0x02, 0x02, 0x02, 0x04, 0x08 },
            [','] = new byte[] { 0x00, 0x00, 0x00, 0x00, 0x04, 0x04, 0x08 },
            ['-'] = new byte[] { 0x00, 0x00, 0x00, 0x1F, 0x00, 0x00, 0x00 },
            ['>'] = new byte[] { 0x08, 0x04, 0x02, 0x01, 0x02, 0x04, 0x08 },
            ['/'] = new byte[] { 0x01, 0x01, 0x02, 0x04, 0x08, 0x10, 0x10 },
            ['&'] = new byte[] { 0x0C, 0x12, 0x14, 0x08, 0x15, 0x12, 0x0D },
            ['!'] = new byte[] { 0x04, 0x04, 0x04, 0x04, 0x04, 0x00, 0x04 }
        };

        static void DrawGlyph(Color32[] px, int x0, int y0, int w, int h, char ch, Color ink)
        {
            if (!Font5x7.TryGetValue(char.ToUpperInvariant(ch), out var rows)) return;
            var c32 = (Color32)ink;
            for (int py = 0; py < h; py++)
            {
                int row = Mathf.Clamp(6 - py * 7 / h, 0, 6);
                byte bits = rows[row];
                for (int pxI = 0; pxI < w; pxI++)
                {
                    int col = Mathf.Clamp(pxI * 5 / w, 0, 4);
                    if ((bits & (1 << (4 - col))) == 0) continue;
                    int tx = x0 + pxI, ty = y0 + py;
                    if ((uint)tx < AtlasW && (uint)ty < AtlasH) px[ty * AtlasW + tx] = c32;
                }
            }
        }

        // ---------------------------------------------------------------- mesh builder
        sealed class Builder
        {
            readonly List<Vector3> v = new List<Vector3>(1024);
            readonly List<Vector3> n = new List<Vector3>(1024);
            readonly List<Vector2> uv = new List<Vector2>(1024);
            readonly List<int> tri = new List<int>(2048);
            public bool far;

            public int Sides(int near) => far ? Mathf.Max(4, near / 2) : near;

            static Vector2 SwatchUV(Swatch sw, float u, float h)
            {
                int t = (int)sw;
                u = Mathf.Clamp01(Mathf.PingPong(u, 1f));
                h = Mathf.Clamp01(h);
                float pxX = (t % SwatchCols) * SwatchPx + 5f + u * (SwatchPx - 10f);
                float pxY = (t / SwatchCols) * SwatchPx + 5f + h * (SwatchPx - 10f);
                return new Vector2(pxX / AtlasW, pxY / AtlasH);
            }

            static Vector2 AutoUV(Swatch sw, Vector3 p, Vector3 normal)
            {
                float u, h;
                if (Mathf.Abs(normal.y) > .7f) { u = p.x * .9f + p.z * .43f + .5f; h = normal.y > 0f ? .82f : .14f; }
                else { u = (Mathf.Abs(normal.x) > Mathf.Abs(normal.z) ? p.z : p.x) * 1.4f + .5f; h = Mathf.Clamp01(p.y / 1.2f); }
                return SwatchUV(sw, u, h);
            }

            static Vector2 SignUV(int signSlot, float u, float v)
            {
                int ox = 512 + (signSlot % SignCols) * SignPx;
                int oy = (signSlot / SignCols) * SignPx;
                float pxX = ox + 3f + Mathf.Clamp01(u) * (SignPx - 6f);
                float pxY = oy + 3f + Mathf.Clamp01(v) * (SignPx - 6f);
                return new Vector2(pxX / AtlasW, pxY / AtlasH);
            }

            int Put(Vector3 p, Vector3 normal, Vector2 t)
            {
                int idx = v.Count;
                v.Add(p);
                n.Add(normal.sqrMagnitude > 1e-8f ? normal.normalized : Vector3.up);
                uv.Add(t);
                return idx;
            }

            // Unity left-handed front-face winding: Cross(b - a, c - a) points in the outward normal direction.
            void Wind(int a, int b, int c)
            {
                var face = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
                if (face.sqrMagnitude < 1e-12f) return;
                var avg = n[a] + n[b] + n[c];
                tri.Add(a);
                if (Vector3.Dot(face, avg) >= 0f) { tri.Add(b); tri.Add(c); }
                else { tri.Add(c); tri.Add(b); }
            }

            public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 toward, Swatch sw)
            {
                var normal = Vector3.Cross(b - a, c - a);
                if (normal.sqrMagnitude < 1e-12f) return;
                normal.Normalize();
                if (Vector3.Dot(normal, toward) < 0f) normal = -normal;
                int i0 = Put(a, normal, AutoUV(sw, a, normal));
                int i1 = Put(b, normal, AutoUV(sw, b, normal));
                int i2 = Put(c, normal, AutoUV(sw, c, normal));
                Wind(i0, i1, i2);
            }

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 toward, Swatch sw)
            {
                Tri(a, b, c, toward, sw);
                Tri(a, c, d, toward, sw);
            }

            public void SignPanel(Vector3 bl, Vector3 br, Vector3 tr, Vector3 tl, Vector3 toward, int signSlot)
            {
                var normal = toward.normalized;
                int i0 = Put(bl, normal, SignUV(signSlot, 0f, 0f));
                int i1 = Put(br, normal, SignUV(signSlot, 1f, 0f));
                int i2 = Put(tr, normal, SignUV(signSlot, 1f, 1f));
                int i3 = Put(tl, normal, SignUV(signSlot, 0f, 1f));
                Wind(i0, i1, i2);
                Wind(i0, i2, i3);
            }

            public void Box(Vector3 c, Vector3 size, Swatch sw, Quaternion? turn = null, float topX = 1f, float topZ = 1f, bool bottom = true)
            {
                var q = turn ?? Quaternion.identity;
                var h = size * .5f;
                Vector3 P(int x, int y, int z) => c + q * new Vector3(x * h.x * (y > 0 ? topX : 1f), y * h.y, z * h.z * (y > 0 ? topZ : 1f));
                Quad(P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), q * Vector3.forward, sw);
                Quad(P(-1, -1, -1), P(1, -1, -1), P(1, 1, -1), P(-1, 1, -1), q * Vector3.back, sw);
                Quad(P(1, -1, -1), P(1, -1, 1), P(1, 1, 1), P(1, 1, -1), q * Vector3.right, sw);
                Quad(P(-1, -1, -1), P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), q * Vector3.left, sw);
                Quad(P(-1, 1, -1), P(1, 1, -1), P(1, 1, 1), P(-1, 1, 1), q * Vector3.up, sw);
                if (bottom) Quad(P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), P(-1, -1, 1), q * Vector3.down, sw);
            }

            static void Basis(Vector3 axis, out Vector3 x, out Vector3 y)
            {
                x = Vector3.Cross(axis, Mathf.Abs(axis.y) > .9f ? Vector3.right : Vector3.up).normalized;
                y = Vector3.Cross(axis, x);
            }

            // Smooth tapered cylinder/tube from a to b with optional end caps.
            public void Tube(Vector3 a, Vector3 b, float ra, float rb, Swatch sw, int sides, bool capA = false, bool capB = true)
            {
                var delta = b - a;
                float len = delta.magnitude;
                if (len < 1e-5f) return;
                var axis = delta / len;
                Basis(axis, out var x, out var y);
                float slope = (ra - rb) / len;
                for (int i = 0; i < sides; i++)
                {
                    float s = i * Mathf.PI * 2f / sides, e = (i + 1) * Mathf.PI * 2f / sides;
                    Vector3 r0 = x * Mathf.Cos(s) + y * Mathf.Sin(s);
                    Vector3 r1 = x * Mathf.Cos(e) + y * Mathf.Sin(e);
                    Vector3 n0 = (r0 + axis * slope).normalized;
                    Vector3 n1 = (r1 + axis * slope).normalized;
                    Vector3 p0 = a + r0 * ra, p1 = a + r1 * ra, p2 = b + r1 * rb, p3 = b + r0 * rb;
                    int i0 = Put(p0, n0, SwatchUV(sw, i / (float)sides, .12f));
                    int i1 = Put(p1, n1, SwatchUV(sw, (i + 1) / (float)sides, .12f));
                    int i2 = Put(p2, n1, SwatchUV(sw, (i + 1) / (float)sides, .88f));
                    int i3 = Put(p3, n0, SwatchUV(sw, i / (float)sides, .88f));
                    Wind(i0, i1, i2);
                    Wind(i0, i2, i3);
                    if (capA && ra > .001f) Tri(a, p0, p1, -axis, sw);
                    if (capB && rb > .001f) Tri(b, p3, p2, axis, sw);
                }
            }

            // Smooth ellipsoid / dome with continuous smooth normals.
            public void Ball(Vector3 c, float rx, float ry, float rz, Swatch sw, int sides, int rings, bool upperOnly = false)
            {
                sides = Sides(sides);
                rings = far ? Mathf.Max(2, rings / 2) : rings;
                float from = upperOnly ? 0f : -Mathf.PI * .5f;
                int start = v.Count;
                for (int j = 0; j <= rings; j++)
                {
                    float lat = Mathf.Lerp(from, Mathf.PI * .5f, j / (float)rings);
                    float cl = Mathf.Cos(lat), sl = Mathf.Sin(lat);
                    for (int i = 0; i <= sides; i++)
                    {
                        float lon = i * Mathf.PI * 2f / sides;
                        float cx = cl * Mathf.Cos(lon), cz = cl * Mathf.Sin(lon);
                        var p = c + new Vector3(cx * rx, sl * ry, cz * rz);
                        var norm = new Vector3(cx / Mathf.Max(.01f, rx), sl / Mathf.Max(.01f, ry), cz / Mathf.Max(.01f, rz)).normalized;
                        Put(p, norm, SwatchUV(sw, i / (float)sides, j / (float)rings));
                    }
                }
                int stride = sides + 1;
                for (int j = 0; j < rings; j++)
                {
                    for (int i = 0; i < sides; i++)
                    {
                        int a = start + j * stride + i;
                        int b = a + 1;
                        int d = a + stride;
                        int e = d + 1;
                        if (j > 0 || upperOnly) Wind(a, b, e);
                        if (j < rings - 1) Wind(a, e, d);
                    }
                }
            }

            // Smooth torus ring (for wreaths and spoked wheel rims).
            public void Torus(Vector3 c, Vector3 right, Vector3 up, float majorR, float minorR, Swatch sw, int majorSegs, int minorSegs)
            {
                majorSegs = far ? Mathf.Max(8, majorSegs / 2) : majorSegs;
                minorSegs = far ? Mathf.Max(4, minorSegs / 2) : minorSegs;
                var fwd = Vector3.Cross(right, up).normalized;
                int start = v.Count;
                for (int i = 0; i <= majorSegs; i++)
                {
                    float a = i * Mathf.PI * 2f / majorSegs;
                    Vector3 radial = right * Mathf.Cos(a) + up * Mathf.Sin(a);
                    Vector3 ringCenter = c + radial * majorR;
                    for (int j = 0; j <= minorSegs; j++)
                    {
                        float b = j * Mathf.PI * 2f / minorSegs;
                        Vector3 norm = (radial * Mathf.Cos(b) + fwd * Mathf.Sin(b)).normalized;
                        Vector3 pos = ringCenter + norm * minorR;
                        Put(pos, norm, SwatchUV(sw, i / (float)majorSegs * 2f, j / (float)minorSegs));
                    }
                }
                int stride = minorSegs + 1;
                for (int i = 0; i < majorSegs; i++)
                {
                    for (int j = 0; j < minorSegs; j++)
                    {
                        int a = start + i * stride + j;
                        int b = a + 1;
                        int d = a + stride;
                        int e = d + 1;
                        Wind(a, b, e);
                        Wind(a, e, d);
                    }
                }
            }

            // Ribbed pumpkin body with true smooth normals, pole dimples, and a curved bent stem.
            public void RibbedPumpkin(Vector3 baseCenter, float rx, float ry, int ribs, float ribDepth, Swatch bodySw, float stemLean, bool carved, int faceId)
            {
                int segs = far ? Mathf.Max(10, ribs) : ribs * 3;
                int rings = far ? 4 : 9;

                Vector3 Eval(float u, float lat)
                {
                    float cl = Mathf.Cos(lat), sl = Mathf.Sin(lat);
                    // Rounded outward lobes with indented creases between ribs.
                    float lobe = Mathf.Abs(Mathf.Sin(u * ribs * .5f));
                    float rib = 1f + ribDepth * (Mathf.Pow(lobe, .72f) - .35f) * cl;
                    // Subtle vertical crown & base dimple.
                    float pole = Mathf.Pow(Mathf.Abs(sl), 4f);
                    float y = ry * (.96f + sl * (1f - .16f * pole));
                    // Slightly flatter bottom so pumpkin rests stably on y=0.
                    if (sl < -.65f) y = Mathf.Max(0f, y * .92f);
                    float r = rx * cl * rib;
                    return baseCenter + new Vector3(Mathf.Cos(u) * r, y, Mathf.Sin(u) * r);
                }

                int start = v.Count;
                const float eps = .012f;
                for (int j = 0; j <= rings; j++)
                {
                    float lat = Mathf.Lerp(-Mathf.PI * .495f, Mathf.PI * .495f, j / (float)rings);
                    for (int i = 0; i <= segs; i++)
                    {
                        float u = i * Mathf.PI * 2f / segs;
                        var p = Eval(u, lat);
                        // Smooth analytical-style normal via central finite differences.
                        Vector3 du = Eval(u + eps, lat) - Eval(u - eps, lat);
                        Vector3 dv = Eval(u, Mathf.Min(Mathf.PI * .498f, lat + eps)) - Eval(u, Mathf.Max(-Mathf.PI * .498f, lat - eps));
                        Vector3 norm = Vector3.Cross(dv, du);
                        Vector3 outGuess = p - (baseCenter + Vector3.up * ry);
                        if (norm.sqrMagnitude < 1e-10f) norm = outGuess.sqrMagnitude > 1e-8f ? outGuess : Vector3.up;
                        if (Vector3.Dot(norm, outGuess) < 0f) norm = -norm;
                        norm.Normalize();
                        Put(p, norm, SwatchUV(bodySw, i / (float)segs * 2f, j / (float)rings));
                    }
                }
                int stride = segs + 1;
                for (int j = 0; j < rings; j++)
                {
                    for (int i = 0; i < segs; i++)
                    {
                        int a = start + j * stride + i;
                        int b = a + 1;
                        int d = a + stride;
                        int e = d + 1;
                        Wind(a, b, e);
                        Wind(a, e, d);
                    }
                }

                // Bent woody stem rising from the top crown dimple.
                float topY = baseCenter.y + ry * 1.72f;
                Vector3 s0 = baseCenter + new Vector3(0f, topY - baseCenter.y - .015f, 0f);
                Vector3 s1 = s0 + new Vector3(stemLean * rx * .12f, ry * .22f, .005f);
                Vector3 s2 = s1 + new Vector3(stemLean * rx * .26f, ry * .18f, -.01f);
                Vector3 s3 = s2 + new Vector3(stemLean * rx * .20f, ry * .08f, -.012f);
                int stemSides = far ? 4 : 6;
                float sr = Mathf.Max(.014f, rx * .13f);
                if (far)
                {
                    Tube(s0, s2, sr, sr * .55f, Swatch.Stem, stemSides, false, true);
                }
                else
                {
                    Tube(s0, s1, sr * 1.25f, sr * .82f, Swatch.Stem, stemSides, false, false);
                    Tube(s1, s2, sr * .82f, sr * .62f, Swatch.Stem, stemSides, false, false);
                    Tube(s2, s3, sr * .62f, sr * .48f, Swatch.Stem, stemSides, false, true);
                }

                if (carved) CarveFace(baseCenter, rx, ry, Eval, faceId);
            }

            // Carved jack-o'-lantern cutouts projected onto the +Z front ribs (dark rim + glowing inner face).
            void CarveFace(Vector3 baseCenter, float rx, float ry, Func<float, float, Vector3> eval, int faceId)
            {
                Vector3 OnSurface(float lonOff, float lat, float lift)
                {
                    float u = Mathf.PI * .5f + lonOff; // +Z is lon = pi/2
                    Vector3 p = eval(u, lat);
                    Vector3 outDir = (p - (baseCenter + Vector3.up * ry)).normalized;
                    return p + outDir * lift;
                }

                void CutTri(float u0, float l0, float u1, float l1, float u2, float l2)
                {
                    // Dark carved rind border slightly proud of skin, glowing inner triangle cleanly above it.
                    float cu = (u0 + u1 + u2) / 3f, cl = (l0 + l1 + l2) / 3f;
                    Vector3 outDir = (OnSurface(cu, cl, 0f) - (baseCenter + Vector3.up * ry)).normalized;
                    if (!far)
                    {
                        float s = 1.18f;
                        Tri(OnSurface(cu + (u0 - cu) * s, cl + (l0 - cl) * s, .004f),
                            OnSurface(cu + (u1 - cu) * s, cl + (l1 - cl) * s, .004f),
                            OnSurface(cu + (u2 - cu) * s, cl + (l2 - cl) * s, .004f),
                            outDir, Swatch.CarvedRim);
                    }
                    Tri(OnSurface(u0, l0, .008f), OnSurface(u1, l1, .008f), OnSurface(u2, l2, .008f), outDir, Swatch.CarvedGlow);
                }

                void CutQuad(float u0, float l0, float u1, float l1, float u2, float l2, float u3, float l3)
                {
                    CutTri(u0, l0, u1, l1, u2, l2);
                    CutTri(u0, l0, u2, l2, u3, l3);
                }

                switch (faceId & 3)
                {
                    case 0: // Classic triangle eyes, nose, and wide toothed grin.
                        CutTri(-.40f, .20f, -.16f, .20f, -.28f, .44f);
                        CutTri(.16f, .20f, .40f, .20f, .28f, .44f);
                        CutTri(-.09f, -.04f, .09f, -.04f, 0f, .14f);
                        CutQuad(-.52f, -.22f, -.24f, -.40f, -.20f, -.22f, -.44f, -.12f);
                        CutQuad(-.24f, -.40f, .24f, -.40f, .20f, -.24f, -.20f, -.24f);
                        CutQuad(.24f, -.40f, .52f, -.22f, .44f, -.12f, .20f, -.22f);
                        break;
                    case 1: // Happy arched eyes, round nose, buck-tooth smile.
                        CutQuad(-.42f, .20f, -.16f, .20f, -.20f, .40f, -.38f, .40f);
                        CutQuad(.16f, .20f, .42f, .20f, .38f, .40f, .20f, .40f);
                        CutQuad(-.08f, -.04f, .08f, -.04f, .06f, .10f, -.06f, .10f);
                        CutQuad(-.48f, -.24f, -.08f, -.42f, -.06f, -.22f, -.42f, -.14f);
                        CutQuad(.08f, -.42f, .48f, -.24f, .42f, -.14f, .06f, -.22f);
                        break;
                    case 2: // Spooky slanted angry eyes and jagged sawtooth mouth.
                        CutTri(-.46f, .40f, -.12f, .16f, -.36f, .14f);
                        CutTri(.46f, .40f, .36f, .14f, .12f, .16f);
                        CutTri(-.07f, -.02f, .07f, -.02f, 0f, .12f);
                        CutTri(-.50f, -.18f, -.28f, -.40f, -.16f, -.20f);
                        CutTri(-.28f, -.40f, 0f, -.18f, .28f, -.40f);
                        CutTri(.16f, -.20f, .28f, -.40f, .50f, -.18f);
                        break;
                    default: // Surprised wide oval eyes and big O-mouth.
                        CutQuad(-.38f, .14f, -.18f, .14f, -.18f, .46f, -.38f, .46f);
                        CutQuad(.18f, .14f, .38f, .14f, .38f, .46f, .18f, .46f);
                        CutQuad(-.16f, -.44f, .16f, -.44f, .20f, -.14f, -.20f, -.14f);
                        break;
                }
            }

            public Mesh Finish(string name)
            {
                var mesh = new Mesh
                {
                    vertexBufferTarget = LitMesh.Vertices,
                    indexBufferTarget = LitMesh.Indices,
                    name = name,
                    indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16
                };
                mesh.SetVertices(v);
                mesh.SetNormals(n);
                mesh.SetUVs(0, uv);
                mesh.SetTriangles(tri, 0);
                mesh.RecalculateBounds();
                mesh.RecalculateTangents();
                mesh.UploadMeshData(!Valley.Has("-autumn21Probe"));
                return mesh;
            }
        }

        // ---------------------------------------------------------------- catalog builders
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        // 5 pumpkin shapes: (rx, ry, ribs, ribDepth, stemLean)
        static readonly (float rx, float ry, int ribs, float depth, float lean)[] PumpkinSpecs = {
            (.22f, .185f, 10, .095f,  1.0f), // 0: classic round
            (.17f, .245f,  9, .085f, -0.9f), // 1: tall heirloom
            (.26f, .140f, 12, .115f,  0.7f), // 2: squat Cinderella
            (.14f, .125f,  8, .080f, -1.1f), // 3: small pie
            (.31f, .250f, 12, .105f,  1.2f)  // 4: prize giant
        };

        static readonly Swatch[] PumpkinSwatches = {
            Swatch.OrangeDeep,
            Swatch.OrangeBright,
            Swatch.OrangePale,
            Swatch.PumpkinWhite
        };

        public static Mesh Build(int kind, bool far)
        {
            var b = new Builder { far = far };
            if (kind >= PumpkinBase && kind < PumpkinBase + PumpkinCount)
            {
                int idx = kind - PumpkinBase;
                int shape = idx % PumpkinShapes;
                int col = idx / PumpkinShapes;
                var sp = PumpkinSpecs[shape];
                b.RibbedPumpkin(Vector3.zero, sp.rx, sp.ry, sp.ribs, sp.depth, PumpkinSwatches[col], sp.lean, false, 0);
            }
            else if (kind >= CarvedBase && kind < CarvedBase + CarvedCount)
            {
                int face = kind - CarvedBase;
                var sp = PumpkinSpecs[face == 2 ? 1 : face == 3 ? 0 : 0];
                b.RibbedPumpkin(Vector3.zero, sp.rx * 1.08f, sp.ry * 1.06f, sp.ribs, sp.depth,
                    face == 2 ? Swatch.OrangeDeep : Swatch.OrangeBright, face % 2 == 0 ? 1f : -1f, true, face);
            }
            else if (kind == HaySquare) BuildHaySquare(b);
            else if (kind == HayRound) BuildHayRound(b);
            else if (kind == CornBundle) BuildCornBundle(b);
            else if (kind >= ScarecrowBase && kind < ScarecrowBase + ScarecrowCount) BuildScarecrow(b, kind - ScarecrowBase);
            else if (kind >= MumBase && kind < MumBase + MumCount) BuildMum(b, kind - MumBase);
            else if (kind == LeafPile) BuildLeafPile(b);
            else if (kind == Wreath) BuildWreath(b);
            else if (kind == FarmStand) BuildFarmStand(b);
            else if (kind == Wheelbarrow) BuildWheelbarrow(b);
            else if (kind >= SignBase && kind < SignBase + SignCount) BuildYardSign(b, kind - SignBase);

            return b.Finish("Autumn21_" + kind + (far ? "_far" : "_near"));
        }

        // Height of a pumpkin's body without the stem, as RibbedPumpkin shapes it (1.8 x ry).
        public static float PumpkinBodyHeight(int kind)
        {
            if (IsCarved(kind)) return PumpkinSpecs[kind - CarvedBase == 2 ? 1 : 0].ry * 1.06f * 1.8f;
            return PumpkinSpecs[(kind - PumpkinBase) % PumpkinShapes].ry * 1.8f;
        }

        // Convex collision shape of the round bale: a 12-sided cylinder along X, resting on y = 0.
        public static Mesh BuildBaleHull()
        {
            const int sides = 12;
            var verts = new Vector3[sides * 2];
            var tris = new int[sides * 6 + (sides - 2) * 6];
            int t = 0;
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides;
                float y = .66f + Mathf.Sin(a) * .66f, z = Mathf.Cos(a) * .66f;
                verts[i] = V(-.62f, y, z);
                verts[i + sides] = V(.62f, y, z);
                int j = (i + 1) % sides;
                tris[t++] = i; tris[t++] = j; tris[t++] = j + sides;
                tris[t++] = i; tris[t++] = j + sides; tris[t++] = i + sides;
            }
            for (int i = 1; i < sides - 1; i++)
            {
                tris[t++] = 0; tris[t++] = i + 1; tris[t++] = i;
                tris[t++] = sides; tris[t++] = sides + i; tris[t++] = sides + i + 1;
            }
            return new Mesh { name = "Autumn21_BaleHull", vertices = verts, triangles = tris };
        }

        // Pooled smash debris meshes (orange pumpkin chunks & single autumn leaf).
        public static Mesh BuildPumpkinShard(int variant)
        {
            var b = new Builder { far = false };
            float w = .08f + variant * .018f;
            float h = .07f + (2 - variant) * .015f;
            float d = .035f;
            // Curved rind outside + bright orange pumpkin flesh inside.
            b.Box(V(0f, 0f, d * .3f), V(w, h, d * .5f), Swatch.OrangeBright, Quaternion.Euler(variant * 12f, 0f, variant * 18f), .82f, .9f);
            b.Box(V(0f, 0f, -d * .25f), V(w * .85f, h * .85f, d * .45f), Swatch.PumpkinFlesh, Quaternion.Euler(variant * 12f, 0f, variant * 18f), .75f, .85f);
            return b.Finish("Autumn21_Shard_" + variant);
        }

        public static Mesh BuildLooseLeaf(int variant)
        {
            var b = new Builder { far = false };
            Swatch sw = variant == 0 ? Swatch.LeafRed : variant == 1 ? Swatch.LeafOrange : Swatch.LeafGold;
            // Double-sided maple leaf diamond (two faces back-to-back with opposing outward normals).
            Vector3 p0 = V(0f, 0f, -.06f), p1 = V(-.055f, .01f, 0f), p2 = V(0f, .005f, .065f), p3 = V(.055f, .01f, 0f);
            b.Quad(p0, p1, p2, p3, Vector3.up, sw);
            b.Quad(p0, p3, p2, p1, Vector3.down, sw);
            return b.Finish("Autumn21_Leaf_" + variant);
        }

        static void BuildHaySquare(Builder b)
        {
            // Chamfered straw bale (0.94 x 0.44 x 0.48 m) with two sisal twine ties.
            b.Box(V(0f, .22f, 0f), V(.94f, .44f, .48f), Swatch.HayGold, null, .96f, .96f);
            if (!b.far)
            {
                // Slightly protruding layered straw flakes on the sides.
                b.Box(V(0f, .22f, 0f), V(.96f, .36f, .44f), Swatch.HayDark);
                b.Box(V(0f, .22f, 0f), V(.90f, .455f, .42f), Swatch.HayGold);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .25f;
                b.Box(V(x, .22f, 0f), V(.022f, .465f, .505f), Swatch.Twine);
            }
        }

        static void BuildHayRound(Builder b)
        {
            // Large rolled farm bale resting on its side (radius 0.68 m, length 1.24 m).
            int sides = b.far ? 8 : 16;
            b.Tube(V(-.62f, .66f, 0f), V(.62f, .66f, 0f), .68f, .68f, Swatch.HayGold, sides, true, true);
            if (!b.far)
            {
                // Three twine wraps and recessed end spiral rings.
                for (int i = -1; i <= 1; i++)
                    b.Tube(V(i * .38f - .015f, .66f, 0f), V(i * .38f + .015f, .66f, 0f), .692f, .692f, Swatch.Twine, sides, false, false);
                for (int s = -1; s <= 1; s += 2)
                    b.Tube(V(s * .615f, .66f, 0f), V(s * .632f, .66f, 0f), .44f, .42f, Swatch.HayDark, 10, false, true);
            }
        }

        static void BuildCornBundle(Builder b)
        {
            // Wooden post + tied bundle of corn stalks + drooping dry leaves + cobs.
            b.Box(V(0f, .92f, -.08f), V(.10f, 1.88f, .10f), Swatch.WoodWeathered);
            int stalks = b.far ? 6 : 14;
            for (int i = 0; i < stalks; i++)
            {
                float a = i * 2.39996f;
                float r = .05f + .07f * Valley.Hash01(i, 211);
                float h = 1.55f + .45f * Valley.Hash01(i, 212);
                Vector3 foot = V(Mathf.Cos(a) * r * 2.2f, 0f, .05f + Mathf.Sin(a) * r * 1.8f);
                Vector3 waist = V(Mathf.Cos(a) * r * .7f, .86f, .02f + Mathf.Sin(a) * r * .7f);
                Vector3 tip = V(Mathf.Cos(a) * r * 3.2f, h, .06f + Mathf.Sin(a) * r * 2.6f);
                int seg = b.far ? 3 : 4;
                b.Tube(foot, waist, .020f, .016f, Swatch.CornHusk, seg, false, false);
                b.Tube(waist, tip, .016f, .006f, Swatch.CornHusk, seg, false, true);
                if (!b.far)
                {
                    Vector3 side = V(-Mathf.Sin(a), 0f, Mathf.Cos(a));
                    Vector3 leafBase = Vector3.Lerp(waist, tip, .25f + .45f * Valley.Hash01(i, 213));
                    Vector3 leafMid = leafBase + V(Mathf.Cos(a) * .18f, .12f, Mathf.Sin(a) * .18f);
                    Vector3 leafTip = leafMid + V(Mathf.Cos(a) * .15f, -.18f, Mathf.Sin(a) * .15f);
                    b.Tri(leafBase - side * .016f, leafMid + side * .036f, leafBase + side * .016f, Vector3.up, Swatch.CornHusk);
                    b.Tri(leafMid + side * .036f, leafTip, leafMid - side * .022f, Vector3.up, Swatch.CornHusk);
                }
            }
            // Waist twine binding post + stalks together.
            b.Tube(V(0f, .82f, -.01f), V(0f, .90f, -.01f), .165f, .165f, Swatch.Twine, b.Sides(10), true, true);
            if (!b.far)
            {
                // Three dried Indian corn cobs peeking out near the tie.
                b.Tube(V(-.09f, .92f, .13f), V(-.12f, 1.12f, .18f), .030f, .022f, Swatch.CornCob, 6, true, true);
                b.Tube(V(.09f, .90f, .14f), V(.13f, 1.09f, .17f), .028f, .020f, Swatch.HayGold, 6, true, true);
                b.Tube(V(0f, .94f, .16f), V(.02f, 1.14f, .20f), .028f, .020f, Swatch.CornCob, 6, true, true);
            }
        }

        static void BuildScarecrow(Builder b, int pose)
        {
            // 3 distinct poses with crooked felt hat, flannel shirt, overalls, straw tufts, burlap head.
            float postLean = pose == 2 ? 7f : pose == 1 ? -3.5f : 1.5f;
            float armTilt = pose == 1 ? 14f : pose == 2 ? -10f : 3f;
            float headYaw = pose == 1 ? 16f : pose == 2 ? -12f : 5f;
            float hatRoll = pose == 0 ? 18f : pose == 1 ? -22f : 26f;
            float hatPitch = pose == 2 ? 16f : pose == 1 ? -12f : 8f;
            Swatch shirt = pose == 0 ? Swatch.FlannelRed : pose == 1 ? Swatch.FlannelGold : Swatch.FlannelGreen;

            var leanQ = Quaternion.Euler(pose == 2 ? 5f : 0f, 0f, postLean);
            Vector3 P(float x, float y, float z) => leanQ * V(x, y, z);

            // Wooden post (extended -0.15m below ground so sloped yards never show floating).
            b.Tube(P(0f, -.15f, 0f), P(0f, 1.72f, 0f), .042f, .036f, Swatch.WoodWeathered, b.Sides(6), false, true);

            // Crossbar and stuffed shirt sleeves.
            var armQ = leanQ * Quaternion.Euler(0f, 0f, armTilt);
            Vector3 shoulder = P(0f, 1.38f, 0f);
            Vector3 leftHand = shoulder + armQ * V(-.76f, 0f, pose == 2 ? .12f : 0f);
            Vector3 rightHand = shoulder + armQ * V(.76f, pose == 1 ? .14f : 0f, pose == 2 ? .10f : 0f);
            b.Tube(leftHand, rightHand, .028f, .028f, Swatch.WoodWeathered, b.Sides(6), true, true);

            // Stuffed flannel torso.
            b.Box(P(0f, 1.18f, 0f), V(.44f, .54f, .24f), shirt, leanQ, .92f, .92f);
            // Stuffed sleeves.
            b.Tube(shoulder + armQ * V(-.14f, 0f, 0f), shoulder + armQ * V(-.64f, 0f, pose == 2 ? .10f : 0f), .095f, .072f, shirt, b.Sides(8), true, true);
            b.Tube(shoulder + armQ * V(.14f, 0f, 0f), shoulder + armQ * V(.64f, pose == 1 ? .11f : 0f, pose == 2 ? .08f : 0f), .095f, .072f, shirt, b.Sides(8), true, true);

            // Denim trousers / overalls hanging below the torso.
            b.Box(P(0f, .86f, 0f), V(.42f, .24f, .24f), Swatch.Denim, leanQ);
            b.Tube(P(-.11f, .80f, 0f), P(-.15f, .34f, pose == 2 ? .05f : 0f), .095f, .078f, Swatch.Denim, b.Sides(8), true, true);
            b.Tube(P(.11f, .80f, 0f), P(.15f, .34f, pose == 1 ? -.04f : 0f), .095f, .078f, Swatch.Denim, b.Sides(8), true, true);

            // Straw tufts bursting from cuffs, hem, and collar.
            if (!b.far)
            {
                b.Tube(shoulder + armQ * V(-.62f, 0f, pose == 2 ? .10f : 0f), leftHand + armQ * V(-.12f, -.04f, 0f), .055f, .085f, Swatch.HayGold, 6, false, true);
                b.Tube(shoulder + armQ * V(.62f, pose == 1 ? .11f : 0f, pose == 2 ? .08f : 0f), rightHand + armQ * V(.12f, -.04f, 0f), .055f, .085f, Swatch.HayGold, 6, false, true);
                b.Tube(P(-.15f, .36f, 0f), P(-.17f, .20f, 0f), .06f, .09f, Swatch.HayGold, 6, false, true);
                b.Tube(P(.15f, .36f, 0f), P(.17f, .20f, 0f), .06f, .09f, Swatch.HayGold, 6, false, true);
                // Rope belt.
                b.Box(P(0f, .94f, 0f), V(.46f, .045f, .265f), Swatch.Twine, leanQ);
            }

            // Burlap sack head.
            var headPos = P(0f, 1.62f, 0f);
            b.Ball(headPos, .145f, .165f, .145f, Swatch.Burlap, 10, 5);
            if (!b.far)
            {
                // Two dark button eyes on the +Z face.
                var hq = leanQ * Quaternion.Euler(0f, headYaw, 0f);
                b.Ball(headPos + hq * V(-.048f, .025f, .135f), .018f, .018f, .012f, Swatch.WoodDark, 6, 3);
                b.Ball(headPos + hq * V(.048f, .025f, .135f), .018f, .018f, .012f, Swatch.WoodDark, 6, 3);
                b.Box(headPos + hq * V(0f, -.042f, .136f), V(.08f, .014f, .012f), Swatch.WoodDark, hq);
            }

            // Crooked pointed felt hat (wide brim + band + bent crown).
            var hatQ = leanQ * Quaternion.Euler(hatPitch, headYaw, hatRoll);
            Vector3 hatBase = headPos + hatQ * V(0f, .12f, 0f);
            b.Tube(hatBase - hatQ * V(0f, .015f, 0f), hatBase + hatQ * V(0f, .012f, 0f), .31f, .30f, Swatch.HatFelt, b.Sides(12), true, true);
            b.Tube(hatBase + hatQ * V(0f, .01f, 0f), hatBase + hatQ * V(0f, .07f, 0f), .155f, .145f, Swatch.HatBand, b.Sides(10), false, false);
            Vector3 crownMid = hatBase + hatQ * V(.035f, .22f, -.02f);
            Vector3 crownTip = hatBase + hatQ * V(.14f, .35f, -.06f);
            b.Tube(hatBase + hatQ * V(0f, .065f, 0f), crownMid, .145f, .085f, Swatch.HatFelt, b.Sides(10), false, false);
            b.Tube(crownMid, crownTip, .085f, .018f, Swatch.HatFelt, b.Sides(8), false, true);
        }

        static void BuildMum(Builder b, int colorIndex)
        {
            Swatch bloom = colorIndex == 0 ? Swatch.MumYellow : colorIndex == 1 ? Swatch.MumRust : Swatch.MumPurple;
            // Tapered terracotta pot with rolled lip.
            b.Tube(V(0f, 0f, 0f), V(0f, .21f, 0f), .115f, .155f, Swatch.Terracotta, b.Sides(12), true, false);
            b.Tube(V(0f, .20f, 0f), V(0f, .245f, 0f), .168f, .168f, Swatch.Terracotta, b.Sides(12), true, true);
            b.Tube(V(0f, .22f, 0f), V(0f, .242f, 0f), .145f, .145f, Swatch.Soil, b.Sides(10), false, true);

            // Base foliage cushion.
            b.Ball(V(0f, .28f, 0f), .22f, .10f, .22f, Swatch.FoliageDark, 10, 3);
            if (b.far)
            {
                b.Ball(V(0f, .35f, 0f), .245f, .165f, .245f, bloom, 8, 3);
                return;
            }
            // Lush dome of clustered chrysanthemum blossoms.
            b.Ball(V(0f, .34f, 0f), .21f, .14f, .21f, bloom, 10, 4);
            for (int i = 0; i < 16; i++)
            {
                float a = i * 2.39996f;
                float ring = Mathf.Sqrt((i + .5f) / 16f);
                float r = ring * .21f;
                float y = .47f - ring * ring * .16f;
                float br = .062f + .018f * Valley.Hash01(i, 305 + colorIndex);
                b.Ball(V(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r), br, br * .78f, br, bloom, 6, 3);
            }
        }

        static void BuildLeafPile(Builder b)
        {
            // Organic raked mound with layered crimson, orange, gold, and russet leaf puffs.
            b.Ball(V(0f, -.02f, 0f), .92f, .38f, .86f, Swatch.LeafBrown, b.far ? 8 : 14, b.far ? 2 : 4, true);
            b.Ball(V(-.18f, -.01f, .12f), .66f, .34f, .60f, Swatch.LeafOrange, b.far ? 6 : 10, b.far ? 2 : 3, true);
            b.Ball(V(.22f, -.01f, -.14f), .60f, .31f, .58f, Swatch.LeafGold, b.far ? 6 : 10, b.far ? 2 : 3, true);
            if (b.far) return;

            Swatch[] cols = { Swatch.LeafRed, Swatch.LeafOrange, Swatch.LeafGold, Swatch.LeafBrown };
            for (int i = 0; i < 18; i++)
            {
                float a = i * 2.39996f;
                float ring = Mathf.Sqrt((i + .3f) / 18f);
                float r = ring * .88f;
                float y = Mathf.Max(.02f, .34f * (1f - ring * ring * .85f));
                float lx = Mathf.Cos(a) * r, lz = Mathf.Sin(a) * r;
                var sw = cols[i & 3];
                b.Ball(V(lx, y, lz), .17f, .065f, .15f, sw, 6, 2, true);
            }
        }

        static void BuildWreath(Builder b)
        {
            // Autumn harvest wreath centered at y=0, facing +Z (mounted beside front doors or on posts).
            Vector3 c = V(0f, .30f, 0f);
            b.Torus(c, Vector3.right, Vector3.up, .22f, .055f, Swatch.Twig, 16, 6);
            if (!b.far)
            {
                Swatch[] accents = { Swatch.LeafRed, Swatch.LeafOrange, Swatch.LeafGold, Swatch.FoliageDark };
                for (int i = 0; i < 14; i++)
                {
                    float a = i * Mathf.PI * 2f / 14f;
                    var pos = c + V(Mathf.Cos(a) * .22f, Mathf.Sin(a) * .22f, .035f);
                    b.Ball(pos, .058f, .048f, .035f, accents[i & 3], 6, 2);
                    if (i % 3 == 0)
                        b.Ball(pos + V(0f, 0f, .028f), .018f, .018f, .018f, Swatch.Berry, 5, 2);
                }
            }
            // Burgundy bow and hanging tails at the bottom of the wreath.
            Vector3 bow = c + V(0f, -.21f, .055f);
            b.Box(bow + V(-.055f, .01f, 0f), V(.09f, .06f, .03f), Swatch.Ribbon, Quaternion.Euler(0f, 0f, 22f));
            b.Box(bow + V(.055f, .01f, 0f), V(.09f, .06f, .03f), Swatch.Ribbon, Quaternion.Euler(0f, 0f, -22f));
            b.Box(bow, V(.038f, .038f, .036f), Swatch.Ribbon);
            b.Box(bow + V(-.03f, -.09f, -.005f), V(.035f, .15f, .012f), Swatch.Ribbon, Quaternion.Euler(0f, 0f, -12f));
            b.Box(bow + V(.03f, -.09f, -.005f), V(.035f, .15f, .012f), Swatch.Ribbon, Quaternion.Euler(0f, 0f, 12f));
        }

        static void BuildFarmStand(Builder b)
        {
            // Rustic wooden roadside farm stand (2.5m wide x 1.25m deep x 2.35m tall), front facing +Z.
            // Corner posts extend -0.25m into ground so mild roadside slopes never leave legs hovering.
            float hx = 1.18f, hz = .56f;
            b.Box(V(-hx, .98f, hz), V(.10f, 2.46f, .10f), Swatch.WoodDark);
            b.Box(V(hx, .98f, hz), V(.10f, 2.46f, .10f), Swatch.WoodDark);
            b.Box(V(-hx, .86f, -hz), V(.10f, 2.22f, .10f), Swatch.WoodDark);
            b.Box(V(hx, .86f, -hz), V(.10f, 2.22f, .10f), Swatch.WoodDark);

            // Counter table (y=0.86m), front apron skirt, and lower shelf.
            b.Box(V(0f, .86f, 0f), V(2.46f, .07f, 1.18f), Swatch.WoodWarm);
            b.Box(V(0f, .44f, hz - .03f), V(2.36f, .78f, .05f), Swatch.WoodWeathered);
            b.Box(V(-hx + .03f, .44f, 0f), V(.05f, .78f, 1.10f), Swatch.WoodWeathered);
            b.Box(V(hx - .03f, .44f, 0f), V(.05f, .78f, 1.10f), Swatch.WoodWeathered);
            b.Box(V(0f, .30f, 0f), V(2.32f, .05f, 1.04f), Swatch.WoodWeathered);

            // Slanted wooden roof + front header sign board.
            var roofQ = Quaternion.Euler(-11f, 0f, 0f);
            b.Box(V(0f, 2.12f, .04f), V(2.74f, .09f, 1.62f), Swatch.RoofShingle, roofQ);
            b.Box(V(0f, 2.04f, hz + .04f), V(2.44f, .24f, .05f), Swatch.WoodWarm);
            // Front header sign ("FRESH CIDER $5 / JUG" slot = SignCount). Viewed from +Z, +X is left and -X is right.
            b.SignPanel(V(.62f, 1.94f, hz + .075f), V(-.62f, 1.94f, hz + .075f),
                        V(-.62f, 2.14f, hz + .075f), V(.62f, 2.14f, hz + .075f),
                        Vector3.forward, SignCount);

            // Diagonal top corner braces.
            if (!b.far)
            {
                b.Tube(V(-hx, 1.65f, hz), V(-hx + .38f, 2.05f, hz), .035f, .035f, Swatch.WoodDark, 4);
                b.Tube(V(hx, 1.65f, hz), V(hx - .38f, 2.05f, hz), .035f, .035f, Swatch.WoodDark, 4);
            }

            // Two tilted wooden crates of apples on the left side of the counter.
            void Crate(Vector3 pos, Swatch fruitA, Swatch fruitB)
            {
                var q = Quaternion.Euler(14f, 0f, 0f);
                b.Box(pos, V(.52f, .04f, .38f), Swatch.WoodWarm, q);
                b.Box(pos + q * V(0f, .10f, .18f), V(.52f, .20f, .03f), Swatch.WoodWarm, q);
                b.Box(pos + q * V(0f, .10f, -.18f), V(.52f, .20f, .03f), Swatch.WoodWarm, q);
                b.Box(pos + q * V(-.25f, .10f, 0f), V(.03f, .20f, .38f), Swatch.WoodWarm, q);
                b.Box(pos + q * V(.25f, .10f, 0f), V(.03f, .20f, .38f), Swatch.WoodWarm, q);
                if (b.far)
                {
                    b.Box(pos + q * V(0f, .12f, 0f), V(.44f, .14f, .30f), fruitA, q);
                    return;
                }
                for (int r = 0; r < 2; r++)
                    for (int c = 0; c < 4; c++)
                    {
                        float ax = -.165f + c * .11f, az = -.07f + r * .14f;
                        b.Ball(pos + q * V(ax, .16f, az), .054f, .052f, .054f, ((r + c) & 1) == 0 ? fruitA : fruitB, 6, 3);
                    }
            }

            Crate(V(-.82f, .96f, .12f), Swatch.AppleRed, Swatch.AppleRed);
            Crate(V(-.22f, .96f, .12f), Swatch.AppleGreen, Swatch.AppleRed);

            // Crate of squash (butternut & acorn) in the center-back.
            Crate(V(-.52f, .95f, -.30f), Swatch.SquashTan, Swatch.SquashGreen);

            // Row of 5 amber cider jugs with handles and red caps on the right-center counter.
            int jugs = b.far ? 3 : 5;
            for (int j = 0; j < jugs; j++)
            {
                float jx = .22f + j * .155f;
                float jz = (j & 1) == 0 ? .16f : -.06f;
                b.Tube(V(jx, .90f, jz), V(jx, 1.12f, jz), .062f, .058f, Swatch.CiderAmber, b.Sides(8), true, true);
                b.Tube(V(jx, 1.12f, jz), V(jx, 1.18f, jz), .054f, .022f, Swatch.CiderAmber, b.Sides(8), false, true);
                b.Tube(V(jx, 1.18f, jz), V(jx, 1.215f, jz), .024f, .024f, Swatch.CapRed, b.Sides(6), false, true);
            }

            // Wooden honesty box on the right corner of the counter with coin/bill slot.
            Vector3 hbox = V(.98f, 1.00f, .24f);
            b.Box(hbox, V(.24f, .22f, .20f), Swatch.WoodDark);
            b.Box(hbox + V(0f, .115f, 0f), V(.26f, .025f, .22f), Swatch.WoodWarm);
            b.Box(hbox + V(0f, .132f, 0f), V(.09f, .01f, .02f), Swatch.Iron);
        }

        static void BuildWheelbarrow(Builder b)
        {
            // Wooden garden wheelbarrow (handles along -Z, wheel at +Z, tray filled with small gourds).
            // Front wheel at (0, 0.21, 0.56).
            Vector3 hub = V(0f, .21f, .56f);
            b.Torus(hub, Vector3.forward, Vector3.up, .185f, .026f, Swatch.Iron, 14, 6);
            b.Tube(hub + V(-.055f, 0f, 0f), hub + V(.055f, 0f, 0f), .032f, .032f, Swatch.Iron, b.Sides(8), true, true);
            if (!b.far)
            {
                for (int i = 0; i < 4; i++)
                {
                    float a = i * Mathf.PI * .25f;
                    var d = V(0f, Mathf.Sin(a), Mathf.Cos(a)) * .175f;
                    b.Tube(hub - d, hub + d, .012f, .012f, Swatch.WoodWarm, 4);
                }
            }
            // Two long wooden handles/rails from rear (-0.72) to wheel axle (+0.56).
            for (int s = -1; s <= 1; s += 2)
            {
                b.Tube(V(s * .28f, .44f, -.72f), V(s * .07f, .21f, .56f), .026f, .026f, Swatch.WoodWarm, b.Sides(6), true, true);
                // Rear wooden support legs resting on y=0.
                b.Tube(V(s * .21f, .36f, -.26f), V(s * .24f, 0f, -.28f), .024f, .022f, Swatch.WoodDark, b.Sides(6), true, true);
            }
            // Flared wooden hopper tray.
            var trayQ = Quaternion.Euler(8f, 0f, 0f);
            Vector3 tc = V(0f, .44f, .04f);
            b.Box(tc + trayQ * V(0f, -.11f, 0f), V(.44f, .035f, .64f), Swatch.WoodWeathered, trayQ);
            b.Box(tc + trayQ * V(-.24f, .03f, 0f), V(.035f, .28f, .68f), Swatch.WoodWeathered, trayQ * Quaternion.Euler(0f, 0f, 14f));
            b.Box(tc + trayQ * V(.24f, .03f, 0f), V(.035f, .28f, .68f), Swatch.WoodWeathered, trayQ * Quaternion.Euler(0f, 0f, -14f));
            b.Box(tc + trayQ * V(0f, .04f, .34f), V(.54f, .30f, .035f), Swatch.WoodWeathered, trayQ * Quaternion.Euler(14f, 0f, 0f));
            b.Box(tc + trayQ * V(0f, .02f, -.32f), V(.48f, .26f, .035f), Swatch.WoodWeathered, trayQ * Quaternion.Euler(-10f, 0f, 0f));

            // Small straw bed and two little pumpkins inside the tray.
            b.Box(tc + trayQ * V(0f, -.04f, 0f), V(.42f, .10f, .56f), Swatch.HayGold, trayQ);
            if (!b.far)
            {
                b.Ball(tc + trayQ * V(-.08f, .10f, .08f), .11f, .09f, .11f, Swatch.OrangeBright, 8, 4);
                b.Ball(tc + trayQ * V(.10f, .09f, -.08f), .095f, .08f, .095f, Swatch.PumpkinWhite, 8, 4);
            }
        }

        static void BuildYardSign(Builder b, int signIndex)
        {
            // Slightly rustic tilted wooden yard stake + painted hand-written sign panel (0.68 x 0.44 m).
            float tiltZ = (Valley.Hash01(signIndex, 777) - .5f) * 5.5f;
            var q = Quaternion.Euler(0f, 0f, tiltZ);
            // Wooden stake driven into ground (extended -0.15m below y=0).
            b.Box(q * V(0f, .46f, -.025f), V(.065f, 1.22f, .045f), Swatch.WoodWeathered, q);
            // Wooden backing board.
            Vector3 bc = q * V(0f, .86f, 0f);
            b.Box(bc, V(.68f, .44f, .028f), Swatch.WoodWarm, q);
            // Front hand-written sign face (+Z: viewer left is +X) and back face (-Z: viewer left is -X).
            Vector3 F(float x, float y, float z) => bc + q * V(x, y, z);
            b.SignPanel(F(.33f, -.21f, .016f), F(-.33f, -.21f, .016f), F(-.33f, .21f, .016f), F(.33f, .21f, .016f), q * Vector3.forward, signIndex);
            b.SignPanel(F(-.33f, -.21f, -.016f), F(.33f, -.21f, -.016f), F(.33f, .21f, -.016f), F(-.33f, .21f, -.016f), q * Vector3.back, signIndex);
        }
    }
}
