using System;
using System.Collections.Generic;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.42: the expansion arcana's card icons, hand-placed pixel art in the game's own format: 16x16 at 16 pixels per
    // unit (read from the game's Skills sheet), transparent, no outline (Chaos ones black with a purple rim, as the game
    // draws Chaos), each element in the game's own ramp lit from the top-left.
    // Each icon is 16 rows of 16 characters:
    //   '.' clear      '0'..'4' the icon's main ramp, darkest to brightest
    //   'A'..'E' a second ramp (A brightest .. E darkest)      'a'..'e' a third ramp (a brightest .. e darkest)
    //   'w' white  'k' black  'g' 'G' 'h' greys light to dark (the game's grey wizard silhouettes)
    // A few geometric ones are painted by code instead (Paint). A PNG in icons/ still wins over all of these.
    internal static class AlchemyIconArt
    {
        #region pure (no Unity objects: tools/icon_preview.ps1 renders these to PNG)
        internal sealed class IconDef
        {
            internal string Id, R1, R2, R3;
            internal string[] Rows;
            internal Action<IconCanvas> Paint;
        }

        internal sealed class IconCanvas
        {
            internal readonly char[] Px = new char[256];
            internal IconCanvas() { for (int i = 0; i < 256; i++) Px[i] = '.'; }
            internal void Set(int x, int y, char c) { if (x >= 0 && y >= 0 && x < 16 && y < 16) Px[y * 16 + x] = c; }
            internal void Line(int x0, int y0, int x1, int y1, char c)
            {
                int dx = Math.Abs(x1 - x0), dy = -Math.Abs(y1 - y0), sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1, err = dx + dy;
                while (true)
                {
                    Set(x0, y0, c);
                    if (x0 == x1 && y0 == y1) break;
                    int e2 = 2 * err;
                    if (e2 >= dy) { err += dy; x0 += sx; }
                    if (e2 <= dx) { err += dx; y0 += sy; }
                }
            }
            // A pixel circle; the upper-left half lit, the rest in shade (y grows downward).
            internal void Circle(int cx, int cy, int r, char lit, char shade)
            {
                int x = r, y = 0, d = 1 - r;
                while (y <= x)
                {
                    int[] p = { x, y, y, x, -y, x, -x, y, -x, -y, -y, -x, y, -x, x, -y };
                    for (int i = 0; i < 16; i += 2) Set(cx + p[i], cy + p[i + 1], p[i] + p[i + 1] < 0 ? lit : shade);
                    y++;
                    if (d < 0) d += 2 * y + 1; else { x--; d += 2 * (y - x) + 1; }
                }
            }
        }

        static IconDef A(string id, string r1, string r2, string r3, params string[] rows) { return new IconDef { Id = id, R1 = r1, R2 = r2, R3 = r3, Rows = rows }; }
        static IconDef P(string id, string r1, string r2, string r3, Action<IconCanvas> paint) { return new IconDef { Id = id, R1 = r1, R2 = r2, R3 = r3, Paint = paint }; }

        // v2.4.56: fill a shape with an outline and a light from the upper left; t = edge, shade, mid, lit.
        static void Shade(IconCanvas c, Func<float, float, bool> inside, string t)
        {
            bool[] m = new bool[256];
            for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++) m[y * 16 + x] = inside(x + 0.5f, y + 0.5f);
            Func<int, int, bool> on = (x, y) => x >= 0 && y >= 0 && x < 16 && y < 16 && m[y * 16 + x];
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                {
                    if (!m[y * 16 + x]) continue;
                    bool edge = !on(x - 1, y) || !on(x + 1, y) || !on(x, y - 1) || !on(x, y + 1);
                    c.Set(x, y, edge ? t[0] : !on(x - 2, y - 2) || !on(x - 1, y - 2) ? t[3] : !on(x + 2, y + 2) ? t[1] : t[2]);
                }
        }
        static bool Seg(float px, float py, float ax, float ay, float bx, float by, float r)
        {
            float vx = bx - ax, vy = by - ay, l = vx * vx + vy * vy;
            float u = l > 0f ? Math.Max(0f, Math.Min(1f, ((px - ax) * vx + (py - ay) * vy) / l)) : 0f;
            float dx = px - ax - u * vx, dy = py - ay - u * vy;
            return dx * dx + dy * dy <= r * r;
        }
        static bool Disc(float px, float py, float cx, float cy, float r) { return (px - cx) * (px - cx) + (py - cy) * (py - cy) <= r * r; }

        // The ramps, darkest to brightest (Fire, Water, Air, Lightning, Earth and Chaos sampled from the game's icons).
        internal static readonly Dictionary<string, int[]> Ramps = new Dictionary<string, int[]>
        {
            { "Fire", new[] { 0x753434, 0xDC6007, 0xFA9F00, 0xFADA00, 0xFDF584 } },
            { "Water", new[] { 0x2E5A70, 0x4B839C, 0x7DB4CB, 0xACD9EA, 0xE2F1F8 } },
            { "Air", new[] { 0x736D6D, 0x999191, 0xB2AFAF, 0xDEDEDE, 0xFFFFFF } },
            { "Lightning", new[] { 0x916E16, 0xD8A825, 0xFFE44E, 0xFFF8B3, 0xFFFFFF } },
            { "Earth", new[] { 0x4F392E, 0x7C4E37, 0x96644A, 0xB4844F, 0xD3A56A } },
            { "Stone", new[] { 0x3E3A34, 0x625C52, 0x8C8476, 0xB8B0A0, 0xE0DCD0 } },
            { "Leaf", new[] { 0x343424, 0x55533E, 0x7F8548, 0xA29E5D, 0xC8C890 } },
            { "Poison", new[] { 0x22441A, 0x3F7A2C, 0x70B040, 0xA8D860, 0xD8F0A0 } },
            { "Chaos", new[] { 0x46214F, 0x6B3179, 0x9243A5, 0xB566C7, 0xCB8BD7 } },
            { "Gold", new[] { 0x6A4410, 0xB07818, 0xF0B830, 0xFFE070, 0xFFF6C0 } },
            { "Silver", new[] { 0x4A4E5C, 0x7A8090, 0xAEB4C4, 0xD8DCE8, 0xF8FAFF } }, // v2.4.56: quicksilver
            { "Bone", new[] { 0x54464A, 0x80726E, 0xAEA296, 0xD8CEBE, 0xFFFFF6 } },   // v2.4.59: necromancy
            { "Violet", new[] { 0x2E1640, 0x52286E, 0x7C44A0, 0xA874C8, 0xE0C4F4 } },
            { "Ecto", new[] { 0x0E4A36, 0x1E7E58, 0x3CB47C, 0x7AE0A6, 0xD0FCE0 } },
            { "Bronze", new[] { 0x3E2818, 0x664226, 0x8E6034, 0xB68848, 0xE8C080 } },
            { "Rubedo", new[] { 0x7A1626, 0xD0303C, 0xFF8C7A, 0xFFE4DA, 0xFFFFFF } },
            { "Heart", new[] { 0x5A1018, 0xA8202C, 0xD83A3A, 0xF07070, 0xFFB0A8 } },
            { "Goo", new[] { 0x010101, 0x141414, 0x28272D, 0x67636F, 0xC4C0CC } }, // the slimes' goo (BlobColorIndex); a lighter rim and gloss so it reads on a dark card
        };

        internal static readonly IconDef[] Defs =
        {
            // ---------------- Fire ----------------
            A("AlchemicalXFireCyclone", "Fire", null, null,
                "..2..1233443....",
                "...123444444332.",
                "....1112222211..",
                "...234444333....",
                ".....11122221...",
                ".....2344432....",
                "......111221....",
                ".....234432.....",
                ".......1121.....",
                "......23432..3..",
                "........121.....",
                ".......2342.....",
                "..2.....11......",
                "......2332......",
                "....12233221....",
                "................"),
            A("AlchemicalXKindlingSeal", "Fire", null, null,
                "................",
                ".....333322.....",
                "...33......21...",
                "..3.....3....1..",
                "..3....343...1..",
                ".3....3443....1.",
                ".3...344443...1.",
                ".3...344443...1.",
                ".2...234432...1.",
                ".2....2332....1.",
                "..2....22....1..",
                "..2..........1..",
                "...22......11...",
                ".....221111.....",
                "................",
                "................"),
            A("AlchemicalXVacuumBurst", "Fire", null, null,
                "3......3......3.",
                ".2.....2.....2..",
                "..1....1....1...",
                "................",
                ".....12321......",
                "....1344431.....",
                "....2444442.....",
                "321.344w443.123.",
                "....2444442.....",
                "....1344431.....",
                ".....12321......",
                "................",
                "..1....1....1...",
                ".2.....2.....2..",
                "3......3......3.",
                "................"),
            A("AlchemicalXCalcination", "Fire", null, null,
                ".......3........",
                "......343.......",
                ".....3443..2....",
                ".2..34443.......",
                "....344443......",
                "...34444443.....",
                "...24444432..3..",
                "..2344w44432....",
                "..23444444321...",
                "...233443321....",
                ".hgggggggggggh..",
                ".hGgggggggggGh..",
                "..hGGGGGGGGGh...",
                "...hhGGGGGhh....",
                ".....hhhhh......",
                "................"),
            A("AlchemicalXHeelDrop", "Fire", null, null,
                "1......gg.......",
                ".2.....GG..1....",
                "..3...gGGg..2...",
                "..34...GG....3..",
                "..43..G..G...34.",
                "......G..G...43.",
                "................",
                "....3...4...3...",
                ".2...3..4..3..2.",
                "..3...3444.3.3..",
                ".....3444443....",
                "..2.344w4w443.2.",
                ".1233444444433..",
                "1223344444433221",
                ".11222222222211.",
                "................"),
            A("AlchemicalXEmberWings", "Fire", null, null,
                "................",
                "2..............2",
                "32............23",
                "432..........234",
                "4432........2344",
                "34432......23443",
                ".34443....34443.",
                "..3444343344443.",
                "...3443w4.3443..",
                "..34432433234432",
                ".3432..32..2343.",
                "342...........24",
                "32.............2",
                "2...............",
                "................",
                "................"),

            // ---------------- Water ----------------
            A("AlchemicalXUndertow", "Water", null, null,
                "................",
                ".......23344....",
                ".....234444431..",
                "....2341...2443.",
                "...234......143.",
                "...241..3....2..",
                "..2341.343......",
                "..2343344432....",
                "..123444443321..",
                "...12233332221..",
                "................",
                "...3............",
                "..34............",
                ".344444444443...",
                "..23............",
                "...2............"),
            A("AlchemicalXCongelation", "Water", null, null,
                ".......4........",
                "......343.......",
                "..4....3....4...",
                "...4...3...4....",
                "....3..3..3.....",
                ".....3.3.3......",
                "......343.......",
                "4334333w3334334.",
                "......232.......",
                ".....2.2.2......",
                "....2..2..2.....",
                "...1...2...1....",
                "..1....2....1...",
                "......121.......",
                ".......1........",
                "................"),
            A("AlchemicalXGlacierDash", "Water", null, null,
                "................",
                "...........gg...",
                "..........gGGg..",
                "...4433...gGG...",
                ".......44GGGGg..",
                "..344332..GG.G..",
                "........4G..G...",
                ".2334433.G...G..",
                "................",
                "................",
                "....4....4....4.",
                "...343..343..343",
                "..23432234322343",
                ".11221112211122.",
                "................",
                "................"),
            A("AlchemicalXFrostFamiliars", "Water", null, null,
                "................",
                "...4............",
                "..434......4....",
                "...4......343...",
                "..........303...",
                "....4....23432..",
                "...343....222...",
                "..34433..21212..",
                "..30303...1.1...",
                "..34443.........",
                ".2344432....4...",
                "..23332....434..",
                "..22222.....4...",
                ".2122212........",
                "..1...1.........",
                "................"),
            A("AlchemicalXWaterBarrage", "Water", null, null,
                "1.....1.........",
                ".2.....2........",
                "..2.....2.......",
                "....43...2......",
                "...4432....43...",
                "...3321...4432..",
                "..2.21....3321..",
                "...2.......21...",
                "....2...........",
                ".....2......3...",
                ".......43.......",
                "......4432......",
                "......3321......",
                ".......21.......",
                "....1.2..2.1....",
                "................"),
            A("AlchemicalXIceBulwark", "Water", null, null,
                "................",
                "................",
                ".2344444332..gw.",
                ".3444444321..Gg.",
                ".3444w44321.G...",
                ".3444444321G....",
                ".3444444321.4...",
                ".2344443221...3.",
                ".2344443221.....",
                "..23443221......",
                "..23443221......",
                "...234321.......",
                "....2321........",
                ".....21.........",
                "................",
                "................"),

            // ---------------- Earth ----------------
            A("AlchemicalXGolemSlam", "Stone", "Earth", null,
                ".2...23332...2..",
                ".1...23332...1..",
                "..23333333332...",
                ".2344344344332..",
                ".3443443443432..",
                ".2332332332321..",
                ".3444444433321..",
                ".2344433332221..",
                "..12222221111...",
                "................",
                ".C.D........D.C.",
                "C..D.D....D.D..C",
                "BBCCBCCBBCCBCCBB",
                "CDDEDCDDEDDCDEDD",
                ".E...E....E...E.",
                "................"),
            A("AlchemicalXCoagulation", "Stone", null, null,
                "................",
                ".....233332.....",
                "....23444332....",
                "...2344443332...",
                "...3400340032...",
                "...3400340032...",
                "...3444333322...",
                "...2340333221...",
                "...2330023221...",
                "....22102221....",
                "....12221211....",
                ".....111111.....",
                "..2...1...3..2..",
                ".21..........12.",
                "................",
                "................"),
            A("AlchemicalXAtlasLeap", "Earth", null, null,
                "........gg......",
                ".......gGGg.....",
                ".....2.gGG.2....",
                "...2...G..G..2..",
                "..2..........2..",
                ".2............2.",
                "................",
                ".......34.......",
                "...34..21..34...",
                "...21......21...",
                ".34....33....34.",
                ".21...3443...21.",
                "......2332......",
                "...34..22..34...",
                "...21......21...",
                ".......34......."),
            A("AlchemicalXWallWave", "Stone", "Earth", null,
                "................",
                "................",
                "............343.",
                ".........343431.",
                ".....3443431431.",
                ".34434321431431.",
                ".43214321431431.",
                ".43214321431431.",
                ".43214321431431.",
                ".43214321431D.D.",
                ".43214321431....",
                ".43214321DCD....",
                ".43214321.......",
                ".4321DCCD.......",
                ".4321...........",
                ".DCCD..........."),
           A("AlchemicalXHiveBrood", "Goo", null, null, // v2.4.50: black goo with white eyes, like the game's slimes (was green)
                "................",
                "............343.",
                "...........3w2w3",
                ".343.......32221",
                "3w2w3......31111",
                "32221...........",
                "31111...........",
                "................",
                "......3333......",
                ".....342222.....",
                "....34222221....",
                "....32w22w21....",
                "....32222221....",
                "....21111111....",
                "...1........1...",
                "................"),

            // ---------------- Air ----------------
            A("AlchemicalXPressureWave", "Air", null, null,
                "................",
                "................",
                ".....3....4.....",
                "......3....4....",
                ".......3...43...",
                "...2...3....4...",
                "....2...3...43..",
                "w3..2...3...43..",
                "ww3.2...3...43..",
                "w3..2...3...43..",
                "....2...3...43..",
                "...2...3....4...",
                ".......3...43...",
                "......3....4....",
                ".....3....4.....",
                "................"),
            A("AlchemicalXSlipstream", "Air", null, null,
                "................",
                "..1223334444....",
                "................",
                "....12233344....",
                "..........gg....",
                ".1223344.gGGg...",
                "........GGGG.g..",
                "..122334.GG.....",
                "........G..G....",
                ".122333444..G...",
                "................",
                "...1223334444...",
                "................",
                "..12233344......",
                "................",
                "................"),
            A("AlchemicalXWanderingSpirits", "Air", null, null,
                "..........343...",
                ".........34443..",
                "..343....40403..",
                ".34443...34443..",
                ".40403....3433..",
                ".34443.....33...",
                "..3433......3...",
                "...33...........",
                "....3...343.....",
                ".......34443....",
                ".......40403....",
                ".......34443....",
                "........3433....",
                ".........33.....",
                "..........3.....",
                "................"),
            A("AlchemicalXAirRail", "Air", null, null,
                "............4w..",
                "..........44....",
                "........33......",
                "......33........",
                "....22........4w",
                "..22........44..",
                "11........33....",
                "........33......",
                "......22........",
                "....22........4w",
                "..11........44..",
                ".1........33....",
                "........22......",
                "......22........",
                "....11..........",
                "................"),
            A("AlchemicalXTwisterSlide", "Air", null, null,
                "................",
                "....1344444331..",
                ".....233333321..",
                "......34443321..",
                "......1233221...",
                ".......34431....",
                ".......gg321....",
                "......gGGg2.....",
                "......GGG21.....",
                "......G.G2......",
                ".1223.G..G......",
                ".........121....",
                "..12233..1221...",
                "........12221...",
                "................",
                "................"),
            A("AlchemicalXPickpocket", "Air", "Gold", "Heart",
                "................",
                "....23333.......",
                "...3.....3.ABB..",
                "..3...2...ABBCD.",
                ".3..2..2..BBCCD.",
                ".3.2..1...BCCDD.",
                ".3.2.w.....CDD..",
                ".3..2ww.........",
                "..3..2.w........",
                "...3..22...3....",
                "....33....ab.bc.",
                "......333.bbbcd.",
                "...........bcd..",
                "............d...",
                "................",
                "................"),

            // ---------------- Lightning ----------------
            A("AlchemicalXOvercharge", "Lightning", null, null,
                "................",
                "........4442....",
                ".......4432.....",
                "......4432......",
                ".....44432......",
                "....444444442...",
                "......24442.....",
                ".....2442.......",
                "....2442....3...",
                "...242.....343..",
                "..21........3...",
                "..........3.....",
                ".........343.3..",
                "..........3.343.",
                ".............3..",
                "................"),
            A("AlchemicalXTeleStrike", "Lightning", null, null,
                "................",
                "..3.............",
                ".3w3............",
                "..33............",
                "...232..........",
                ".....22.........",
                "......3.........",
                ".....3w3........",
                "......332.......",
                "........22......",
                ".........232....",
                "...........22gg.",
                "............gGGg",
                "...........3wGG.",
                "............GG.G",
                "...........G...G"),
            A("AlchemicalXSkyJavelin", "Lightning", null, null,
                "..............43",
                ".............32.",
                "............32..",
                "...........32...",
                "..........32....",
                ".........32.....",
                "........32......",
                ".......32.......",
                "......w3........",
                ".....ww.........",
                "....www.........",
                "..3.ww..3.......",
                ".3.4..4..3......",
                "...3.2.3........",
                "..2..3..2.......",
                "................"),
            A("AlchemicalXCyclopsBeam", "Lightning", null, null,
                "................",
                "................",
                "................",
                "......2...3...2.",
                ".hhhh...........",
                "hgwwgh3333344444",
                "gw2kwg4444444www",
                "gw2kwg4444444www",
                "hgwwgh3333344444",
                ".hhhh...........",
                "........3...2...",
                "................",
                "................",
                "................",
                "................",
                "................"),

            // ---------------- Chaos ----------------
            A("AlchemicalXSurasAegis", "Chaos", null, null,
                "................",
                "..133333333331..",
                ".13kkkkkkkkkk31.",
                ".3kkkkkkkkkkkk3.",
                ".3kk44kkkk44kk3.",
                ".3kk34kkkk43kk3.",
                ".3kkkkkkkkkkkk3.",
                ".23kkkkkkkkkk32.",
                "..3kkkkkkkkkk3..",
                "..23kkkkkkkk32..",
                "...3kkkkkkkk3...",
                "...23kkkkkk32...",
                "....23kkkk32....",
                ".....23kk32.....",
                "......2332......",
                "................"),
            A("AlchemicalXShadesPools", "Chaos", null, null,
                "................",
                "......3.........",
                ".....343....3...",
                "......3....343..",
                "............3...",
                "...3............",
                "..343.....3.....",
                "...3.....2......",
                "......2.........",
                "..1333331.......",
                ".13kkkkk31.1331.",
                ".3kkkkkkk313kk31",
                ".13kkkkk3113kk31",
                "..1333331..1331.",
                "................",
                "................"),
            A("AlchemicalXCitrine", "Gold", null, null,
                ".3...........3..",
                "343....4....343.",
                ".3....443....3..",
                "......4432......",
                ".....443322.....",
                "....44433221....",
                "..g.43332211.g..",
                ".g...332211...g.",
                "......3221......",
                ".......21.......",
                ".g.....1......g.",
                "..g..........g..",
                ".3...........3..",
                "343.........343.",
                ".3...........3..",
                "................"),
            A("AlchemicalXProjection", "Gold", null, null, // v2.4.51: the Alchemist rival's Projection: the Stone's dust, becoming gold
                "................",
                "..........333...",
                ".........34443..",
                "........3442441.",
                "..w.....3424231.",
                "........3444321.",
                ".........23321..",
                "......w...111...",
                ".....1.3........",
                "....2.4.........",
                "...2.3.w........",
                "..1.4.2.........",
                "...3.1..........",
                "..2.3...........",
                ".1.2............",
                "................"),
            // v2.4.52: the transmutation wave
            P("AlchemicalXChrysopoeia", "Gold", null, null, c => // a coin, lead on one side of a bright seam, gold on the other
            {
                for (int y = 0; y < 16; y++)
                    for (int x = 0; x < 16; x++)
                    {
                        float dx = x - 7.5f, dy = y - 7.5f, d = (float)Math.Sqrt(dx * dx + dy * dy);
                        if (d > 6.3f) continue;
                        bool edge = d > 5.4f;
                        int s = x + y;
                        char ch;
                        if (s == 15 && !edge) ch = 'w';
                        else if (s < 15) ch = edge ? 'h' : dx + dy < -4f ? 'g' : 'G';
                        else ch = edge ? '1' : dx + dy > 5f ? '2' : '3';
                        c.Set(x, y, ch);
                    }
                c.Set(10, 9, '4'); c.Set(11, 10, '4'); c.Set(9, 11, '4');
                c.Set(13, 0, 'w'); c.Set(12, 1, 'w'); c.Set(13, 1, 'w'); c.Set(14, 1, 'w'); c.Set(13, 2, 'w');
            }),
            P("AlchemicalXAurumFist", "Gold", "Rubedo", null, c => // v2.4.53: the golden fist, the philosopher's stone set in it
            {
                Func<float, float, bool> inside = (fx, fy) =>
                {
                    if (fy >= 9.5f && fx >= 5f && fx <= 11f) return true;
                    float qx = Math.Abs(fx - 8f) - 4.2f, qy = Math.Abs(fy - 6.8f) - 2.4f, ox = Math.Max(qx, 0f), oy = Math.Max(qy, 0f);
                    if (Math.Sqrt(ox * ox + oy * oy) + Math.Min(Math.Max(qx, qy), 0f) <= 1.6f) return true;
                    float[][] k = { new[] { 3.7f, 3.3f }, new[] { 6.5f, 2.7f }, new[] { 9.4f, 2.7f }, new[] { 12.2f, 3.3f } };
                    foreach (float[] kk in k) if ((fx - kk[0]) * (fx - kk[0]) + (fy - kk[1]) * (fy - kk[1]) <= 2.1f) return true;
                    return (fx - 2.3f) * (fx - 2.3f) + (fy - 7.5f) * (fy - 7.5f) <= 3.2f;
                };
                bool[] m = new bool[256];
                for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++) m[y * 16 + x] = inside(x + 0.5f, y + 0.5f);
                Func<int, int, bool> on = (x, y) => x >= 0 && y >= 0 && x < 16 && y < 16 && m[y * 16 + x];
                for (int y = 0; y < 16; y++)
                    for (int x = 0; x < 16; x++)
                    {
                        if (!m[y * 16 + x]) continue;
                        bool edge = !on(x - 1, y) || !on(x + 1, y) || !on(x, y - 1) || !on(x, y + 1);
                        c.Set(x, y, edge ? '0' : !on(x - 2, y - 2) ? '3' : !on(x + 2, y + 2) ? '1' : '2');
                    }
                for (int y = 3; y <= 5; y++) { c.Set(5, y, '1'); c.Set(8, y, '1'); c.Set(11, y, '1'); }
                c.Set(8, 6, 'C'); c.Set(7, 7, 'C'); c.Set(9, 7, 'C'); c.Set(8, 8, 'C'); c.Set(8, 7, 'A'); // the ruby
                for (int y = 10; y <= 14; y++) c.Set(6, y, 'w'); c.Set(3, 2, 'w'); c.Set(6, 1, 'w'); // shine
            }),
            P("AlchemicalXTriaPrima", "Lightning", "Air", "Water", c => // salt, sulphur and mercury in a triangle
            {
                float[][] orbs = { new[] { 8f, 3.6f }, new[] { 3.6f, 11.6f }, new[] { 12.4f, 11.6f } };
                c.Line(8, 4, 4, 11, 'h'); c.Line(4, 11, 12, 11, 'h'); c.Line(12, 11, 8, 4, 'h');
                string[] tones = { "01234", "EDCBA", "edcba" }; // darkest to brightest: sulphur, salt, mercury
                for (int i = 0; i < 3; i++)
                    for (int y = 0; y < 16; y++)
                        for (int x = 0; x < 16; x++)
                        {
                            float dx = x + 0.5f - orbs[i][0], dy = y + 0.5f - orbs[i][1], d = (float)Math.Sqrt(dx * dx + dy * dy);
                            if (d > 2.7f) continue;
                            int t = d > 2.05f ? 0 : dx + dy < -1.4f ? 4 : dx + dy > 1.2f ? 1 : 2;
                            c.Set(x, y, tones[i][t]);
                        }
                c.Set(7, 3, 'w'); c.Set(3, 11, 'w'); c.Set(11, 11, 'w');
            }),
            P("AlchemicalXConjunction", "Fire", "Water", null, c => // two elements braided into one beam
            {
                for (int pass = 0; pass < 2; pass++)
                    for (int i = 0; i <= 64; i++)
                    {
                        float t = i / 64f, bx = 1.5f + 13f * t, by = 14.5f - 13f * t;
                        for (int s = 0; s < 2; s++)
                        {
                            double a = t * Math.PI * 2 * 1.6 + s * Math.PI;
                            bool front = Math.Cos(a) > 0;
                            if (front != (pass == 1)) continue;
                            float off = 2.6f * (float)Math.Sin(a);
                            int x = (int)Math.Round(bx + off * 0.707f), y = (int)Math.Round(by + off * 0.707f);
                            c.Set(x, y, s == 0 ? (front ? '4' : '1') : (front ? 'A' : 'D'));
                            if (front) c.Set(x + 1, y, s == 0 ? '2' : 'C');
                        }
                    }
                for (int i = 2; i < 14; i += 3) c.Set(i, 15 - i, 'w');
            }),
            P("AlchemicalXTwoDragons", "Air", "Gold", null, c => // v2.4.53: the white dragon and the red (gold since 2.4.57), coiled round each other
            {
                for (int pass = 0; pass < 2; pass++)
                    for (int i = 0; i <= 80; i++)
                    {
                        float t = i / 80f, by = 14f - 11f * t, bx = 8f;
                        for (int s = 0; s < 2; s++)
                        {
                            double a = t * Math.PI * 2 * 1.25 + s * Math.PI;
                            bool front = Math.Cos(a) > 0;
                            if (front != (pass == 1)) continue;
                            float r = 4.6f - 1.6f * t;
                            int x = (int)Math.Round(bx + r * (float)Math.Sin(a)), y = (int)Math.Round(by);
                            c.Set(x, y, s == 0 ? (front ? '4' : '2') : (front ? 'B' : 'D'));
                            if (front) c.Set(x, y + 1, s == 0 ? '3' : 'C');
                        }
                    }
                // the heads at the top, facing each other
                c.Set(4, 2, '4'); c.Set(5, 2, '4'); c.Set(5, 1, '3'); c.Set(6, 2, '3'); c.Set(4, 3, '2'); c.Set(5, 2, 'k');
                c.Set(11, 2, 'B'); c.Set(10, 2, 'B'); c.Set(10, 1, 'C'); c.Set(9, 2, 'C'); c.Set(11, 3, 'D'); c.Set(10, 2, 'k');
                c.Set(7, 3, 'w'); c.Set(8, 3, 'w');
            }),
            P("AlchemicalXHomunculi", "Chaos", "Fire", "Water", c => // v2.4.53: a homunculus in its flask, elements sparking round it
            {
                for (int y = 0; y < 16; y++)
                    for (int x = 0; x < 16; x++)
                    {
                        float dx = x + 0.5f - 8f, dy = y + 0.5f - 10f, d = (float)Math.Sqrt(dx * dx + dy * dy);
                        bool neck = x >= 6 && x <= 9 && y >= 2 && y <= 5;
                        if (d <= 5f || neck) c.Set(x, y, d > 4.2f || (neck && (x == 6 || x == 9)) ? 'G' : (dx + dy < -3f ? 'g' : '.'));
                    }
                for (int x = 6; x <= 9; x++) c.Set(x, 1, 'h');
                // the little figure inside
                c.Set(7, 8, '4'); c.Set(8, 8, '4'); c.Set(7, 9, '3'); c.Set(8, 9, '3');
                for (int y = 10; y <= 12; y++) { c.Set(7, y, '2'); c.Set(8, y, '2'); }
                c.Set(6, 11, '2'); c.Set(9, 11, '2'); c.Set(7, 13, '1'); c.Set(8, 13, '1');
                c.Set(7, 8, 'w');
                // elements sparking round it
                c.Set(2, 5, 'B'); c.Set(1, 6, 'A'); c.Set(13, 4, 'b'); c.Set(14, 5, 'a'); c.Set(2, 13, 'C'); c.Set(13, 13, 'c');
            }),
            P("AlchemicalXGemini", "Gold", "Silver", null, c => // v2.4.58: Castor and Pollux, two hooded twins, a sun and a moon in their hoods
            {
                Shade(c, (x, y) => Disc(x, y, 4.6f, 5.6f, 3.4f) || (y > 1.2f && y < 3.5f && Math.Abs(x - 4.6f) <= (3.5f - y) * 0.9f) || (y >= 7f && y <= 15f && Math.Abs(x - 4.6f) <= 3f + (y - 7f) * 0.25f), "0123");
                Shade(c, (x, y) => Disc(x, y, 11.4f, 5.6f, 3.4f) || (y > 1.2f && y < 3.5f && Math.Abs(x - 11.4f) <= (3.5f - y) * 0.9f) || (y >= 7f && y <= 15f && Math.Abs(x - 11.4f) <= 3f + (y - 7f) * 0.25f), "EDCB");
                for (int y = 4; y <= 7; y++) for (int x = 3; x <= 6; x++) c.Set(x, y, 'k');
                for (int y = 4; y <= 7; y++) for (int x = 10; x <= 13; x++) c.Set(x, y, 'k');
                c.Set(4, 5, '4'); c.Set(5, 5, '4'); c.Set(4, 6, '4'); c.Set(5, 6, '3'); // the sun
                c.Set(11, 5, 'A'); c.Set(11, 6, 'A'); c.Set(12, 4, 'B'); c.Set(12, 7, 'B'); // the moon
                c.Set(8, 1, 'w'); c.Set(8, 9, 'w'); c.Set(7, 10, '3'); c.Set(9, 10, 'B');
            }),

            // ---------------- v2.4.59: necromancy ----------------
            P("AlchemicalXReaperScythe", "Air", "Earth", "Violet", c => // a reaper's scythe, its blade gleaming, violet smoke
            {
                c.Line(4, 15, 12, 4, 'B'); c.Line(5, 15, 13, 4, 'C'); // the haft
                Shade(c, (x, y) => Disc(x, y, 7.6f, 7.4f, 7f) && !Disc(x, y, 9.4f, 9.4f, 6.1f) && y < 6.6f && x < 13.5f, "0124");
                c.Set(12, 3, '4'); c.Set(13, 3, 'C'); c.Set(11, 4, 'D');
                c.Set(2, 2, 'w'); c.Set(3, 1, '4'); c.Set(1, 4, '3');
                c.Set(10, 12, 'c'); c.Set(12, 11, 'b'); c.Set(13, 13, 'c'); c.Set(9, 14, 'b'); // smoke
            }),
            P("AlchemicalXBoneDarts", "Bone", "Ecto", null, c => // three bone darts fanned, green-tipped
            {
                int[][] d = { new[] { 2, 12, 12, 2 }, new[] { 1, 8, 14, 4 }, new[] { 5, 15, 13, 6 } };
                foreach (int[] k in d) { c.Line(k[0], k[1], k[2], k[3], '3'); c.Line(k[0] + 1, k[1], k[2] + 1, k[3], '2'); c.Set(k[0], k[1], '4'); c.Set(k[2], k[3], 'A'); }
                c.Set(2, 12, 'w'); c.Set(1, 8, 'w');
            }),
            P("AlchemicalXWraithStep", "Violet", "Air", null, c => // a hooded wraith streaking forward, its trail fading
            {
                Shade(c, (x, y) => Disc(x, y, 10.5f, 5.5f, 3.2f) || (y >= 6f && y <= 14f && Math.Abs(x - 10.5f + (y - 6f) * 0.35f) <= 2.6f + (y - 6f) * 0.2f), "0123");
                for (int y = 4; y <= 6; y++) for (int x = 9; x <= 11; x++) c.Set(x, y, 'k');
                c.Set(9, 5, 'B'); c.Set(11, 5, 'B');
                c.Line(0, 7, 5, 7, 'D'); c.Line(1, 10, 6, 10, 'C'); c.Line(0, 13, 4, 13, 'D'); // the trail
            }),
            P("AlchemicalXGraveLeap", "Bone", "Earth", null, c => // a bone hand bursting from a grave mound
            {
                Shade(c, (x, y) => (y >= 12.5f && Math.Abs(x - 8f) <= 7.5f - (15.5f - y) * 0.6f) , "EDCB");
                c.Line(6, 12, 6, 6, '3'); c.Line(8, 12, 8, 4, '3'); c.Line(10, 12, 10, 5, '3'); c.Line(12, 12, 12, 7, '2'); c.Line(4, 11, 3, 8, '3'); // fingers
                c.Set(6, 9, '4'); c.Set(8, 8, '4'); c.Set(10, 8, '4'); c.Set(12, 9, '4'); c.Set(3, 9, '4');
                c.Line(5, 11, 12, 11, '2');
                c.Set(2, 12, 'C'); c.Set(13, 11, 'C'); c.Set(1, 10, 'D'); c.Set(14, 9, 'D'); // flung dirt
            }),
            P("AlchemicalXRaiseDead", "Air", "Ecto", "Violet", c => // a gravestone, a green spirit rising from it
            {
                Shade(c, (x, y) => (y >= 7f && y <= 15f && x >= 3f && x <= 10f) || Disc(x, y, 6.5f, 7f, 3.5f), "0123");
                c.Line(5, 10, 8, 10, '0'); c.Line(6, 9, 6, 12, '0');           // a cross carved in it
                Shade(c, (x, y) => Disc(x, y, 11.5f, 4.5f, 2.6f) || (y > 6f && y < 10f && Math.Abs(x - 11.5f + (y - 6f) * 0.3f) <= 2f - (y - 6f) * 0.4f), "DCBA");
                c.Set(11, 4, 'k'); c.Set(12, 4, 'k'); c.Set(11, 6, 'e');
                c.Set(14, 2, 'A'); c.Set(13, 9, 'B'); c.Set(15, 6, 'C');
            }),
            P("AlchemicalXCorpseBloom", "Bone", "Violet", "Ecto", c => // a skull bursting in a violet bloom
            {
                for (int i = 0; i < 8; i++) { double a = i * Math.PI / 4; c.Line(8, 8, (int)Math.Round(8 + 7 * Math.Cos(a)), (int)Math.Round(8 + 7 * Math.Sin(a)), i % 2 == 0 ? 'B' : 'D'); }
                Shade(c, (x, y) => Disc(x, y, 8f, 7f, 4f) || (y >= 9.5f && y <= 12f && Math.Abs(x - 8f) <= 2.6f), "1234");
                c.Set(6, 7, 'k'); c.Set(7, 7, 'k'); c.Set(9, 7, 'k'); c.Set(10, 7, 'k'); c.Set(6, 6, 'k'); c.Set(10, 6, 'k');
                c.Set(6, 7, 'b'); c.Set(10, 7, 'b'); c.Set(8, 9, '0'); c.Set(7, 11, '1'); c.Set(9, 11, '1');
            }),
            P("AlchemicalXGraveHands", "Bone", "Violet", null, c => // two bone hands clawing up out of a dark circle
            {
                Shade(c, (x, y) => (x - 8f) * (x - 8f) / 56f + (y - 13.5f) * (y - 13.5f) / 5f <= 1f, "EEDD");
                foreach (int ox in new[] { 1, 9 }) { c.Line(ox + 1, 13, ox + 1, 7, '3'); c.Line(ox + 3, 13, ox + 3, 5, '3'); c.Line(ox + 5, 13, ox + 5, 6, '2'); c.Line(ox, 12, ox - 1 + (ox == 1 ? 0 : 0), 9, '3'); c.Set(ox + 1, 9, '4'); c.Set(ox + 3, 8, '4'); c.Set(ox + 5, 9, '4'); c.Line(ox, 12, ox + 5, 12, '2'); }
                c.Set(2, 7, 'w'); c.Set(12, 5, 'w');
            }),
            P("AlchemicalXSkeletonLegion", "Bone", "Air", null, c => // a skull before two crossed swords
            {
                c.Line(2, 2, 13, 13, 'B'); c.Line(13, 2, 2, 13, 'B'); c.Line(3, 2, 14, 13, 'C'); c.Line(14, 2, 3, 13, 'C');
                c.Set(1, 1, 'A'); c.Set(14, 1, 'A');
                Shade(c, (x, y) => Disc(x, y, 8f, 7.5f, 4.2f) || (y >= 10f && y <= 13f && Math.Abs(x - 8f) <= 2.8f), "1234");
                c.Set(6, 7, 'k'); c.Set(7, 7, 'k'); c.Set(9, 7, 'k'); c.Set(10, 7, 'k'); c.Set(6, 8, 'k'); c.Set(10, 8, 'k'); c.Set(8, 10, '0');
                for (int x = 6; x <= 10; x += 2) c.Set(x, 12, '1');
            }),
            P("AlchemicalXDeathsToll", "Bronze", "Violet", null, c => // a great bell, a skull on it, rings of sound
            {
                Shade(c, (x, y) => (y >= 3f && y <= 12f && Math.Abs(x - 8f) <= 2.6f + (float)Math.Pow((y - 3f) / 9f, 2) * 4f) || (y > 12f && y <= 13.5f && Math.Abs(x - 8f) <= 7f) || (Disc(x, y, 8f, 2.2f, 1.6f) && !Disc(x, y, 8f, 2.2f, 0.7f)), "0123");
                c.Set(7, 8, '0'); c.Set(9, 8, '0'); c.Set(8, 9, '0'); c.Set(7, 10, '1'); c.Set(9, 10, '1');
                c.Set(8, 15, 'C'); c.Set(7, 14, '1'); c.Set(6, 5, '4'); c.Set(6, 6, '4');
                c.Set(0, 6, 'B'); c.Set(0, 8, 'B'); c.Set(15, 6, 'B'); c.Set(15, 8, 'B'); c.Set(1, 4, 'C'); c.Set(14, 4, 'C');
            }),
            P("AlchemicalXNigredo", "Violet", "Gold", null, c => // the black sun: a dark disc, a violet corona, a last gold rim rotting away
            {
                for (int i = 0; i < 12; i++) { double a = i * Math.PI / 6; c.Line((int)Math.Round(8 + 5.5 * Math.Cos(a)), (int)Math.Round(8 + 5.5 * Math.Sin(a)), (int)Math.Round(8 + 7.5 * Math.Cos(a)), (int)Math.Round(8 + 7.5 * Math.Sin(a)), i % 2 == 0 ? '2' : '1'); }
                Shade(c, (x, y) => Disc(x, y, 8f, 8f, 5f), "0001");
                c.Circle(8, 8, 5, 'B', 'D');
                for (int y = 6; y <= 10; y++) for (int x = 6; x <= 10; x++) if ((x - 8) * (x - 8) + (y - 8) * (y - 8) <= 4) c.Set(x, y, 'k');
                c.Set(5, 5, 'A'); c.Set(4, 7, 'C');
            }),
            // ---------------- v2.4.56: the gilded wave ----------------
            P("AlchemicalXMidasTouch", "Gold", null, null, c => // a gold-gloved open hand, everything it touches shining
            {
                Shade(c, (x, y) => (x >= 4.2f && x <= 11.6f && y >= 7.5f && y <= 13.6f) || Seg(x, y, 5f, 3.2f, 5f, 8f, 0.95f) || Seg(x, y, 7f, 2.2f, 7f, 8f, 0.95f) || Seg(x, y, 9f, 2.6f, 9f, 8f, 0.95f) || Seg(x, y, 11f, 4f, 11f, 8.5f, 0.9f) || Seg(x, y, 11.5f, 11f, 14f, 8.2f, 0.95f) || (x >= 5f && x <= 10.8f && y >= 13.6f && y <= 15.5f), "0123");
                for (int y = 4; y <= 7; y++) { c.Set(5, y, '4'); c.Set(7, y - 1, '4'); }
                c.Set(6, 12, '1'); c.Set(8, 12, '1'); c.Set(10, 12, '1');
                c.Line(5, 14, 10, 14, '1');
                c.Set(1, 2, 'w'); c.Set(2, 1, '4'); c.Set(0, 2, '4'); c.Set(13, 3, 'w'); c.Set(14, 4, '4'); c.Set(1, 10, '4');
            }),
            P("AlchemicalXAuricCleaver", "Gold", null, null, c => // a gold crescent blade, spinning
            {
                Shade(c, (x, y) => Disc(x, y, 8f, 8.5f, 6.6f) && !Disc(x, y, 10.6f, 6.4f, 5.6f), "0124");
                c.Set(3, 6, 'w'); c.Set(4, 4, 'w');
                c.Set(13, 13, '2'); c.Set(14, 11, '1'); c.Set(12, 15, '1'); // the spin
                c.Set(1, 1, '3'); c.Set(2, 2, '2');
            }),
            P("AlchemicalXQuicksilver", "Silver", "Gold", null, c => // a lance of quicksilver, drops flying off it
            {
                Shade(c, (x, y) => Seg(x, y, 2.5f, 13.5f, 10.5f, 5.5f, 1.25f) || Seg(x, y, 9.5f, 6.5f, 14.6f, 1.4f, 2.1f - 1.7f * Math.Max(0f, Math.Min(1f, ((x - 9.5f) + (6.5f - y)) / 7.2f))), "0124");
                c.Line(3, 12, 10, 5, '3');
                c.Set(1, 10, '3'); c.Set(4, 15, '3'); c.Set(0, 12, '2'); c.Set(6, 15, '2'); c.Set(2, 8, '2');
                c.Set(13, 2, 'w'); c.Set(9, 7, 'A'); c.Set(10, 6, 'B');
            }),
            P("AlchemicalXMintStep", "Gold", "Air", null, c => // a freshly stamped coin, a step's dust behind it
            {
                Shade(c, (x, y) => Disc(x, y, 9.5f, 8.5f, 5.8f), "0123");
                c.Circle(9, 8, 4, '1', '1');
                c.Set(9, 8, '4'); c.Set(9, 6, '4'); c.Set(9, 10, '4'); c.Set(7, 8, '4'); c.Set(11, 8, '4'); c.Set(8, 7, 'w');
                c.Line(0, 6, 2, 6, 'C'); c.Line(0, 9, 3, 9, 'B'); c.Line(1, 12, 3, 12, 'D'); // the dash
                c.Set(6, 4, 'w');
            }),
            P("AlchemicalXGoldLeafStorm", "Gold", "Air", null, c => // gold leaves whirling round a wind
            {
                for (int i = 0; i <= 40; i++) { double a = i / 40.0 * Math.PI * 3.2; float r = 1f + 5.5f * i / 40f; c.Set((int)Math.Round(8 + r * Math.Cos(a)), (int)Math.Round(8 + r * Math.Sin(a) * 0.8), i % 3 == 0 ? 'D' : 'C'); }
                float[][] lv = { new[] { 3.5f, 3.5f, 1f }, new[] { 12.5f, 4.5f, -1f }, new[] { 12f, 12.5f, 1f }, new[] { 3.5f, 11.5f, -1f }, new[] { 8f, 8f, 1f } };
                foreach (float[] l in lv) { float lx = l[0], ly = l[1], sx = l[2]; Shade(c, (x, y) => { float u = (x - lx) * 0.8f + (y - ly) * 0.6f * sx, v = -(x - lx) * 0.6f * sx + (y - ly) * 0.8f; return u * u / 6.2f + v * v / 1.4f <= 1f; }, "1234"); }
                c.Set(3, 3, 'w'); c.Set(8, 8, 'w');
            }),
            P("AlchemicalXCrucible", "Gold", "Stone", null, c => // a stone crucible brimming with molten gold
            {
                Shade(c, (x, y) => y >= 7f && y <= 14.5f && Math.Abs(x - 8f) <= 6.2f - Math.Max(0f, y - 11f) * 0.9f, "EDCB");
                Shade(c, (x, y) => y >= 5.6f && y <= 8.4f && Math.Abs(x - 8f) <= 6.4f - Math.Abs(y - 7f) * 1.4f, "1234");
                c.Set(5, 4, '3'); c.Set(9, 3, '4'); c.Set(11, 4, '2'); c.Set(7, 2, '3'); c.Set(10, 1, '2'); // bubbles and steam
                c.Set(6, 6, 'w'); c.Set(4, 10, 'A'); c.Set(4, 11, 'A');
                c.Line(5, 9, 5, 11, '2'); c.Set(5, 12, '1'); // the drip
            }),
            P("AlchemicalXGoldenCage", "Gold", "Rubedo", null, c => // gold bars round a caged red spark
            {
                Shade(c, (x, y) => Disc(x, y, 8f, 9f, 2.2f), "BAAw");
                for (int bx = 2; bx <= 14; bx += 3) for (int y = 3; y <= 14; y++) c.Set(bx, y, bx < 8 ? '3' : '2');
                for (int bx = 2; bx <= 14; bx += 3) { c.Set(bx, 3, '4'); c.Set(bx, 14, '1'); }
                c.Line(2, 2, 14, 2, '1'); c.Line(3, 1, 13, 1, '3'); c.Line(2, 15, 14, 15, '0');
                c.Set(8, 0, '4');
            }),
            P("AlchemicalXHoard", "Gold", null, null, c => // a hoard of gold coins, heaped
            {
                float[][] coins = { new[] { 4f, 13f }, new[] { 8f, 13.4f }, new[] { 12f, 13f }, new[] { 6f, 10f }, new[] { 10f, 10f }, new[] { 8f, 7f } };
                foreach (float[] k in coins) { float kx = k[0], ky = k[1]; Shade(c, (x, y) => (x - kx) * (x - kx) / 7.3f + (y - ky) * (y - ky) / 2.6f <= 1f, "0234"); c.Set((int)kx, (int)ky, '1'); }
                c.Set(8, 3, 'w'); c.Set(7, 3, '4'); c.Set(9, 3, '4'); c.Set(8, 2, '4'); c.Set(8, 4, '3'); // the shine over it
                c.Set(2, 6, '3'); c.Set(13, 6, '3');
            }),
            P("AlchemicalXElectrum", "Gold", "Silver", null, c => // lightning of electrum, gold and silver alloyed
            {
                int[][] zz = { new[] { 10, 0 }, new[] { 5, 7 }, new[] { 9, 7 }, new[] { 4, 15 } };
                for (int i = 0; i < 3; i++) { c.Line(zz[i][0], zz[i][1], zz[i + 1][0], zz[i + 1][1], '3'); c.Line(zz[i][0] + 1, zz[i][1], zz[i + 1][0] + 1, zz[i + 1][1], i % 2 == 0 ? 'B' : '2'); }
                c.Line(6, 7, 8, 7, 'w'); c.Set(10, 0, 'w');
                c.Set(2, 3, 'A'); c.Set(13, 5, '4'); c.Set(12, 12, 'B'); c.Set(1, 11, '3'); c.Set(14, 9, 'C');
            }),
            P("AlchemicalXGoldenRain", "Gold", null, null, c => // gold ingots raining down
            {
                int[][] ing = { new[] { 2, 3 }, new[] { 9, 6 }, new[] { 4, 11 } };
                foreach (int[] g in ing) { int gx = g[0], gy = g[1]; Shade(c, (x, y) => y >= gy && y <= gy + 3.8f && x >= gx + (gy + 3.8f - y) * 0.4f - 0.2f && x <= gx + 5.2f - (gy + 3.8f - y) * 0.4f, "0124"); c.Line(gx + 1, gy - 2, gx + 1, gy - 1, '1'); c.Line(gx + 4, gy - 3, gx + 4, gy - 1, '1'); }
                c.Line(12, 12, 12, 13, '2'); c.Set(14, 14, '3'); c.Set(13, 15, '1'); // the splash
                c.Set(4, 3, 'w'); c.Set(11, 6, 'w');
            }),
            A("AlchemicalXSublimation", "Air", null, null, // a hooded figure turning to vapour
                "................",
                "....122.........",
                "...12332........",
                "...13443.....2..",
                "...13443...2.33.",
                "..123332..23.3..",
                "..1233332.3.....",
                ".12333332..2.3..",
                ".123333332.32...",
                ".1233332.2..3...",
                "..12332..3.2....",
                "..1232.2..2.....",
                "...12..3.2......",
                "....1.2..2......",
                "........2.......",
                "................"),
            P("AlchemicalXRedLion", "Fire", null, null, c => // the Red Lion's face in a mane of flame
            {
                for (int y = 0; y < 16; y++)
                    for (int x = 0; x < 16; x++)
                    {
                        float dx = x + 0.5f - 8f, dy = y + 0.5f - 8.2f, d = (float)Math.Sqrt(dx * dx + dy * dy);
                        double a = Math.Atan2(dy, dx);
                        int b = (int)Math.Floor((a + Math.PI) / (Math.PI / 7));
                        float rim = b % 2 == 0 ? 7.4f : 6.2f;
                        float face = (float)Math.Sqrt(dx * dx / (3.4f * 3.4f) + (dy - 0.6f) * (dy - 0.6f) / (3.6f * 3.6f));
                        if (face <= 1f) { c.Set(x, y, face > 0.82f ? '1' : dx + dy < -1.5f ? '4' : '3'); continue; }
                        if (d <= rim) c.Set(x, y, d > rim - 0.9f ? '0' : d > rim - 2.2f ? '1' : '2');
                    }
                c.Set(6, 8, 'k'); c.Set(9, 8, 'k');
                c.Set(7, 10, 'k'); c.Set(8, 10, 'k');
                c.Set(6, 11, '4'); c.Set(9, 11, '4');
                c.Set(7, 12, '0'); c.Set(8, 12, '0');
            }),
            A("AlchemicalXRebisTether", "Rubedo", "Fire", "Water",
                "C.B.C...........",
                ".AAB............",
                "BAABC...........",
                ".BCD............",
                "C.D.C...........",
                ".....3..........",
                "......1.........",
                ".......3........",
                "........1.......",
                ".........3......",
                "..........1.....",
                "............ab..",
                "...........ab...",
                "..........ab....",
                "..........bc....",
                "...........cd..."),
            A("AlchemicalXChaosGrab", "Chaos", null, null,
                "..........1331..",
                ".........13kk31.",
                ".........3kkkk3.",
                "..........3kk3..",
                ".....1331..33...",
                "....13kk31.2....",
                "....3kkkk32.....",
                ".....3kk3.......",
                "......33........",
                "..1331.2........",
                ".13kk312........",
                ".3kkkk3.........",
                "..3kk3..........",
                "...33...........",
                "................",
                "................"),
            A("AlchemicalXOuroborosCoil", "Chaos", null, null,
                "................",
                ".....233332.....",
                "...23kkkkk43....",
                "..23kk2332k4w3..",
                "..3kk2....3kkk3.",
                ".23k2......3kk3.",
                ".3k2........2k3.",
                ".3k3........2k3.",
                ".3k3........2k1.",
                ".23k3......2k31.",
                "..3kk3....2kk1..",
                "..13kk2222kk31..",
                "...13kkkkkk31...",
                ".....133331.....",
                "................",
                "................"),
            A("AlchemicalXEchoLastRun", "Rubedo", null, null, // v2.4.49: alchemy (was Chaos)
                "................",
                "....2333332.....",
                "..23...4...32...",
                ".2....434....3..",
                ".3...34443...3..",
                "2....30403....2.",
                "3....34443....3.",
                "3...2344432...3.",
                "3....23332....2.",
                ".2...22222...2..",
                "..1.2122212.2...",
                "322..1...1.1....",
                ".32.............",
                "..2.............",
                "................",
                "................"),

            // ---------------- Alchemy (white and crimson) ----------------
            P("AlchemicalXTransmutation", "Rubedo", null, null, c =>
            {
                c.Circle(7, 7, 7, '2', '1');
                c.Line(7, 1, 2, 10, '4'); c.Line(2, 10, 12, 10, '3'); c.Line(12, 10, 7, 1, '3');
                c.Line(7, 13, 2, 4, '3'); c.Line(2, 4, 12, 4, '4'); c.Line(12, 4, 7, 13, '2');
                c.Set(7, 7, '1'); c.Set(6, 7, '0'); c.Set(8, 7, '0'); c.Set(7, 6, '0'); c.Set(7, 8, '0');
            }),
            A("AlchemicalXElementTheft", "Rubedo", "Fire", "Water",
                "..........BBab..",
                ".........ABBbbc.",
                "........ABCBbcd.",
                "........BBCbccd.",
                "........BCDccdd.",
                ".........CDdde..",
                ".........D.c....",
                "........B...b...",
                ".......A.a......",
                "......B.b.......",
                "..2222..........",
                ".2....1.........",
                "2.4444.1........",
                "2..44..1........",
                ".2....1.........",
                "..1111.........."),
            P("AlchemicalXGreatWork", "Rubedo", null, null, c =>
            {
                c.Circle(7, 7, 7, '2', '1');
                c.Line(3, 3, 11, 3, '4'); c.Line(11, 3, 11, 11, '2'); c.Line(11, 11, 3, 11, '2'); c.Line(3, 11, 3, 3, '3');
                c.Line(7, 4, 4, 10, '4'); c.Line(4, 10, 10, 10, '3'); c.Line(10, 10, 7, 4, '3');
                c.Set(7, 8, '0'); c.Set(6, 8, '1'); c.Set(8, 8, '1'); c.Set(7, 7, '1');
            }),
            A("AlchemicalXDistillation", "Rubedo", null, null,
                "......1001......",
                "......2112......",
                ".......43.......",
                ".......43.......",
                ".......43.......",
                "......4..3......",
                ".....4....3.....",
                "....4......3....",
                "...4.w......3...",
                "...4w.......3...",
                "..41111111112...",
                "..41101113012...",
                "..41113110112...",
                "...410111112....",
                "....2111112.....",
                ".....22222......"),
            A("AlchemicalXHomunculus", "Rubedo", null, null,
                "................",
                ".....3.3.3......",
                ".....4.4.4.3....",
                ".....4.4.4.4....",
                ".....4.4.4.4....",
                ".....4444444..3.",
                "....34444444.43.",
                "....3441144443..",
                "....3410014443..",
                "....3441144432..",
                ".....34444432...",
                "......233322....",
                "................",
                ".....1....1.....",
                "...1....1....1..",
                "................"),

            // ---------------- new in 2.4.42 ----------------
            A("AlchemicalXGroundTransmute", "Earth", "Rubedo", null,
                "................",
                ".............4..",
                ".............42.",
                ".............42.",
                "............442.",
                "........4...4321",
                "........42..4321",
                ".......442.44321",
                "...4...442144321",
                "...42.4432143321",
                "..432.4432143221",
                "..432.4332133221",
                ".0111111111111..",
                ".CBBC...A...A...",
                "B.A..B.A.A.A.A..",
                ".CBBC..........."),
            A("AlchemicalXSparkLine", "Fire", "Rubedo", null,
                "................",
                "................",
                "..........3.....",
                ".........343..3.",
                ".....3...3443...",
                "........344443..",
                "........34444432",
                ".......2344w443.",
                "...A...23444432.",
                "..A.A.A.2344332.",
                ".A...A.A.12221..",
                "A.......A.......",
                "................",
                "................",
                "................",
                "................"),
            A("AlchemicalXDecomposition", "Rubedo", null, null,
                "................",
                ".....ggg........",
                "....gGGG..3.....",
                "....GGG.2...2...",
                "...gGGG3..1.....",
                "...GGG.2.....2..",
                "...GGGG..1......",
                "...GGG.3...2....",
                "..gGG.G..1......",
                "..GG...2.....1..",
                "..G....G........",
                "...12222221.....",
                ".12........21...",
                ".21........12...",
                "...12222221.....",
                "................"),
        };

        static readonly Dictionary<string, IconDef> byId = new Dictionary<string, IconDef>();
        internal static IconDef Find(string id)
        {
            if (byId.Count == 0) foreach (IconDef d in Defs) byId[d.Id] = d;
            IconDef r;
            return byId.TryGetValue(id, out r) ? r : null;
        }

        // The 16x16 pixels, bottom row first (as a texture wants them). Problems (wrong sizes, unknown characters) go in err.
        internal static int[] Pixels(IconDef d, out string err)
        {
            err = null;
            char[] px;
            if (d.Paint != null) { IconCanvas c = new IconCanvas(); d.Paint(c); px = c.Px; }
            else
            {
                px = new char[256];
                for (int i = 0; i < 256; i++) px[i] = '.';
                if (d.Rows == null || d.Rows.Length != 16) err = d.Id + ": " + (d.Rows == null ? 0 : d.Rows.Length) + " rows";
                if (d.Rows != null)
                    for (int y = 0; y < Math.Min(16, d.Rows.Length); y++)
                    {
                        string row = d.Rows[y] ?? "";
                        if (row.Length != 16) err = (err == null ? "" : err + "; ") + d.Id + " row " + y + " has " + row.Length;
                        for (int x = 0; x < Math.Min(16, row.Length); x++) px[y * 16 + x] = row[x];
                    }
            }
            int[] outPx = new int[256]; // 0xAARRGGBB
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                {
                    char ch = px[y * 16 + x];
                    int rgb = RgbOf(ch, d);
                    if (rgb == -2) { err = (err == null ? "" : err + "; ") + d.Id + " unknown '" + ch + "'"; rgb = -1; }
                    outPx[(15 - y) * 16 + x] = rgb < 0 ? 0 : (int)(0xFF000000u | (uint)rgb);
                }
            return outPx;
        }

        // -1 clear, -2 unknown, else 0xRRGGBB.
        static int RgbOf(char ch, IconDef d)
        {
            if (ch == '.' || ch == ' ') return -1;
            if (ch >= '0' && ch <= '4') return Tone(d.R1, ch - '0');
            if (ch >= 'A' && ch <= 'E') return Tone(d.R2, 4 - (ch - 'A'));
            if (ch >= 'a' && ch <= 'e') return Tone(d.R3, 4 - (ch - 'a'));
            switch (ch)
            {
                case 'w': return 0xFFFFFF;
                case 'k': return 0x050308;
                case 'g': return 0xACACAC;
                case 'G': return 0x929292;
                case 'h': return 0x6E6A6A;
            }
            return -2;
        }

        static int Tone(string ramp, int i)
        {
            int[] r;
            if (ramp == null || !Ramps.TryGetValue(ramp, out r)) return -2;
            return r[Math.Max(0, Math.Min(4, i))];
        }
        #endregion

        // ---------- the game side ----------
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        static bool reported;

        internal static Sprite Get(string id)
        {
            Sprite s;
            if (cache.TryGetValue(id, out s)) return s;
            s = null;
            IconDef d = Find(id);
            if (d != null)
            {
                try
                {
                    string err;
                    int[] px = Pixels(d, out err);
                    if (err != null && !reported) { reported = true; Plugin.Log.LogWarning("ICON art: " + err); }
                    Color32[] c = new Color32[256];
                    for (int i = 0; i < 256; i++) { uint v = (uint)px[i]; c[i] = new Color32((byte)(v >> 16), (byte)(v >> 8), (byte)v, (byte)(v >> 24)); }
                    Texture2D t = new Texture2D(16, 16, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "HB_IconArt_" + id };
                    t.SetPixels32(c);
                    t.Apply(false, true);
                    s = Sprite.Create(t, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f, 0, SpriteMeshType.FullRect);
                    s.name = "HB_IconArt_" + id;
                }
                catch (Exception ex) { Plugin.Log.LogWarning("ICON art " + id + ": " + ex.Message); s = null; }
            }
            cache[id] = s;
            return s;
        }
    }
}
