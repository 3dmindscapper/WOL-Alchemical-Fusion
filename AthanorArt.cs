using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.81: the Athanor's tileset (the alchemy stage, EXPANSION_PLAN.md section 3), drawn in code on the Ossuary's
    // method: every tile cell of the host stage's atlas painted over by its class, keeping the original's alpha:
    //   floors       polished checkered marble (ivory and black, bevelled and veined) on a brass grid; now and then a
    //                brass transmutation circle inlaid; shadow where they meet a wall
    //   wall caps    dark marble coping with a riveted brass front edge
    //   wall tops    dark brick carrying two flanged brass pipes, verdigris on some, a valve wheel now and then
    //   wall faces   dark marble panels with brass pipes; some hold an alembic porthole glowing amber
    //   wall bases   a riveted brass kick plate under a marble moulding, with vents and pressure gauges
    //   cliffs, pits brick foundations with copper pipes and a marble-and-brass lip, fading into the dark
    //   platforms    checkered marble with a brass rim
    internal static class AthanorArt
    {
        #region pure (no Unity objects: tools/ossuary_preview.ps1 -Art AthanorArt.cs renders these to PNG)
        internal enum Role { None, Floor, FloorVar, FloorTop, FloorLeft, FloorRight, FloorCorner, Cap, CapSide, WallTop, WallMid, WallLow, PlatTop, PlatTopWall, PlatMidWall, Pit }

        internal static readonly int[] MarbleW = { 0x58524C, 0x77716A, 0x979187, 0xB7B1A4, 0xD3CDBE, 0xE8E3D4, 0xF8F5EA };
        internal static readonly int[] MarbleB = { 0x0C0C10, 0x15161C, 0x1F2129, 0x2A2D37, 0x373B47, 0x464B59, 0x575D6C };
        internal static readonly int[] Brass = { 0x261608, 0x452C10, 0x6A451A, 0x946626, 0xBE8C36, 0xE2B455, 0xF8DE98 };
        internal static readonly int[] Verd = { 0x1C3A34, 0x2C5A4E, 0x46866F, 0x72B296 };
        internal static readonly int[] Glass = { 0x1E2C32, 0x36525A, 0x5E8A92, 0x9CC6CA, 0xE2F4F4 };
        internal static readonly int[] Amber = { 0x6A3006, 0xB05E0E, 0xE8962A, 0xFFC864, 0xFFEEB4 };
        internal static readonly int[] Brick = { 0x0E0A08, 0x19130F, 0x261D17, 0x34281F, 0x443529, 0x564334 };

        const int N = 16;
        static uint Hash(int x, int y, int s) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + s * 1442695041); h = (h ^ (h >> 13)) * 1274126177u; return h ^ (h >> 16); } }
        static readonly int[] Bayer4 = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
        static int Bayer(int x, int y) { return Bayer4[(y & 3) * 4 + (x & 3)]; }
        static int Clamp(int v, int lo, int hi) { return v < lo ? lo : v > hi ? hi : v; }

        sealed class Tile
        {
            internal readonly int[] C = new int[N * N];
            internal Tile() { for (int i = 0; i < C.Length; i++) C[i] = -1; }
            internal void Set(int x, int y, int c) { if (x >= 0 && y >= 0 && x < N && y < N) C[y * N + x] = c; }
            internal int Get(int x, int y) { return x >= 0 && y >= 0 && x < N && y < N ? C[y * N + x] : -1; }
        }

        // ---------- the pieces ----------
        // polished checkered marble: two 8px squares across each cell, so the checker runs on through every neighbour;
        // a brass seam on the cell's top and left edges (a brass grid every two squares), bevelled squares, veins
        static void Checker(Tile t, int id, int dim)
        {
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                if (x == 0 || y == 0) { t.Set(x, y, (x + y) % 8 == 0 ? Brass[4] : Brass[2]); continue; } // the brass grid
                bool white = ((x / 8) + (y / 8)) % 2 == 0;
                int lx = x % 8, ly = y % 8;
                if ((lx == 0 || ly == 0)) { t.Set(x, y, white ? MarbleW[1] : MarbleB[2]); continue; } // the grout between squares
                int tone = white ? 3 : 4;
                if (lx == 1 || ly == 1) tone++;            // the bevel: lit top / left
                if (lx == 7 || ly == 7) tone--;            // shadowed bottom / right
                // veins: a wandering line per square, fainter in the dark stone
                int sq = (x / 8) + (y / 8) * 2;
                uint vh = Hash(id, sq, 41);
                int vx = (int)(vh % 6) + 1, slope = (int)((vh >> 4) % 3) - 1;
                int along = vx + (ly * slope) / 2 + (int)(Hash(id * 3 + sq, ly / 2, 43) % 2);
                if (vh % 3 != 0 && lx == along) tone += white ? -2 : 1;
                if (vh % 3 != 0 && lx == along + 1 && Bayer(x, y) < 5) tone += white ? -1 : 0;
                // a polished sheen across the light squares
                if (white && lx + ly == 5 && Hash(id, sq, 45) % 2 == 0) tone++;
                tone -= dim;
                t.Set(x, y, white ? MarbleW[Clamp(tone, 0, 6)] : MarbleB[Clamp(tone, 0, 6)]);
            }
        }

        // an inlaid transmutation circle in brass over the marble: a ring, a triangle or a square within, the centre point
        static void Circle(Tile t, int id)
        {
            bool tri = Hash(id, 2, 51) % 2 == 0;
            for (int y = 1; y < N; y++) for (int x = 1; x < N; x++)
            {
                float dx = x + 0.5f - 8.5f, dy = y + 0.5f - 8.5f, r = (float)Math.Sqrt(dx * dx + dy * dy);
                bool ring = r > 5.6f && r < 6.7f;
                bool inner;
                if (tri)
                {
                    // an upward triangle inscribed in the ring
                    float ay = 8.5f - 5.6f, by = 8.5f + 2.8f, half = 4.8f;
                    float yy = y + 0.5f; float w = (yy - ay) / (by - ay) * half;
                    inner = (yy >= ay && yy <= by + 0.6f && Math.Abs(Math.Abs(x + 0.5f - 8.5f) - w) < 0.6f) || (Math.Abs(yy - by) < 0.6f && Math.Abs(x + 0.5f - 8.5f) <= half);
                }
                else inner = (Math.Abs(dx) < 4.1f && Math.Abs(dy) < 4.1f) && (Math.Abs(Math.Abs(dx) - 3.6f) < 0.55f || Math.Abs(Math.Abs(dy) - 3.6f) < 0.55f);
                bool dot = r < 1.1f;
                if (ring || inner || dot) t.Set(x, y, (dy < 0 && dx < 1f) ? Brass[5] : Brass[4]);
                else if (r >= 6.7f && r < 7.5f && t.Get(x, y) >= 0) { int c = t.Get(x, y); int i = Array.IndexOf(MarbleW, c); if (i > 0) t.Set(x, y, MarbleW[i - 1]); } // a dark cut round the inlay
            }
            // four marks round the ring: the elements
            int[] mx = { 8, 8, 2, 14 }, my = { 2, 14, 8, 8 };
            for (int k = 0; k < 4; k++) t.Set(mx[k], my[k], Brass[6]);
        }

        static void Shadow(Tile t, int side, int depth)
        {
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                int d = side == 0 ? y : side == 1 ? x : N - 1 - x;
                if (d >= depth) continue;
                int c = t.Get(x, y); int steps = depth - d > 2 ? 2 : 1;
                int i = Array.IndexOf(MarbleW, c);
                if (i >= 0) { t.Set(x, y, MarbleW[Math.Max(0, i - steps - 1)]); continue; }
                i = Array.IndexOf(MarbleB, c); if (i >= 0) { t.Set(x, y, MarbleB[Math.Max(0, i - steps)]); continue; }
                i = Array.IndexOf(Brass, c); if (i >= 0) t.Set(x, y, Brass[Math.Max(0, i - steps)]);
            }
        }

        // coping: a slab of dark marble with a brass-capped front edge and rivets
        static void Cap(Tile t, int id, bool side)
        {
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                int u = side ? y : x, v = side ? x : y; // along / across
                int c;
                if (u == 0) c = MarbleB[0];
                else if (v >= 12) c = v == 12 ? Brass[6] : v == 13 ? Brass[4] : v == 14 ? Brass[3] : Brass[1];        // the brass edge
                else
                {
                    int tone = 4; if (v <= 1) tone = 6; else if (v <= 3) tone = 5; else if (v >= 10) tone = 2;
                    if (u == 1) tone++; if (u == N - 1) tone--;
                    if (Hash(x, y, id * 7 + 1) % 29 == 0) tone++;
                    c = MarbleB[Clamp(tone, 1, 6)];
                }
                t.Set(x, y, c);
            }
            for (int u = 3; u < N; u += 6) { int x = side ? 13 : u, y = side ? u : 13; t.Set(x, y, Brass[6]); t.Set(side ? x + 1 : x + 1, side ? y + 1 : y + 1, Brass[2]); }
        }

        // a horizontal brass pipe across the cell, flanged, at row y0 (4 rows tall)
        static void Pipe(Tile t, int id, int y0, bool verd)
        {
            int[] shade = { 6, 5, 4, 2 };
            for (int x = 0; x < N; x++) for (int k = 0; k < 4; k++)
            {
                int c = Brass[shade[k]];
                if (verd && Hash(x, y0 + k, id) % 9 == 0 && k > 0) c = Verd[1 + (int)(Hash(x, k, id) % 2)];
                t.Set(x, y0 + k, c);
            }
            int fx = (int)(Hash(id, y0, 61) % 10) + 3;
            for (int k = -1; k <= 4; k++) { t.Set(fx, y0 + k, k == -1 ? Brass[5] : k == 4 ? Brass[1] : Brass[6]); t.Set(fx + 1, y0 + k, Brass[2]); }
        }

        // the top of the wall face: dark brick with two brass pipes, a valve wheel on some
        static void Pipes(Tile t, int id)
        {
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                bool mortar = y % 4 == 3 || (x + (y / 4 % 2) * 4) % 8 == 0;
                t.Set(x, y, mortar ? Brick[0] : Brick[2 + (int)(Hash(x / 8, y / 4, id) % 2) + (y % 4 == 0 ? 1 : 0)]);
            }
            Pipe(t, id, 2, Hash(id, 1, 62) % 3 == 0);
            Pipe(t, id + 7, 9, Hash(id, 2, 62) % 3 == 0);
            if (Hash(id, 3, 63) % 3 == 0)
            {
                // a valve wheel on the upper pipe
                int cx = 4 + (int)(Hash(id, 4, 63) % 8);
                for (int y = -3; y <= 3; y++) for (int x = -3; x <= 3; x++)
                {
                    int r2 = x * x + y * y;
                    if ((r2 >= 6 && r2 <= 10) || x == 0 || y == 0) t.Set(cx + x, 3 + y + 1, r2 <= 1 ? Brass[6] : y < 0 ? Brass[5] : Brass[3]);
                }
            }
        }

        // the wall face: dark green-black marble panels, a vertical brass pipe; some carry an alembic porthole of amber
        static void Panel(Tile t, int id)
        {
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                int tone = 3;
                if (x == 0 || y == 0) { t.Set(x, y, MarbleB[0]); continue; }
                if (x == 1 || y == 1) tone = 4; if (x == N - 1 || y == N - 1) tone = 2;
                uint h = Hash(x, y, id * 5 + 3);
                if ((x + y * 2 + (int)(Hash(id, 0, 71) % 7)) % 11 == 0 && h % 3 != 0) tone++; // a pale vein
                int c = MarbleB[Clamp(tone, 1, 6)];
                t.Set(x, y, c);
            }
            uint k = Hash(id, 1, 72) % 4;
            if (k == 0)
            {
                // an alembic porthole: brass rim, glass, amber liquid with bubbles, a highlight
                for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                {
                    float dx = x + 0.5f - 8f, dy = y + 0.5f - 8f, r = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (r < 5.2f)
                    {
                        int c;
                        if (r >= 4.2f) c = dy < 0 ? Brass[5] : Brass[3];
                        else if (dy > -0.5f) c = Amber[Clamp(3 - (int)(dy / 1.6f) + (Hash(x, y, id) % 6 == 0 ? 1 : 0), 0, 4)]; // the liquid, brighter at its surface
                        else c = Glass[dx < -1f && dy < -2f ? 3 : 1];
                        t.Set(x, y, c);
                    }
                }
                t.Set(6, 5, Glass[4]); t.Set(7, 10, Amber[4]); t.Set(9, 11, Amber[4]); t.Set(8, 8, Amber[4]);
            }
            else
            {
                int px = k == 1 ? 3 : k == 2 ? 11 : 7;
                for (int y = 0; y < N; y++) { t.Set(px, y, Brass[5]); t.Set(px + 1, y, Brass[4]); t.Set(px + 2, y, Brass[2]); }
                int cy = (int)(Hash(id, 2, 73) % 10) + 3;
                for (int x = px - 1; x <= px + 3; x++) { t.Set(x, cy, Brass[6]); t.Set(x, cy + 1, Brass[1]); } // a collar
            }
        }

        // the wall's foot: a brass kick plate with a row of rivets; some with a steam vent or a pressure gauge
        static void Wainscot(Tile t, int id)
        {
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                int c;
                if (y < 3) c = y == 0 ? MarbleB[5] : MarbleB[3];                          // a marble moulding
                else if (y == 3) c = MarbleB[0];
                else
                {
                    int tone = y == 4 ? 6 : y == 5 ? 5 : y >= 14 ? 1 : y >= 12 ? 2 : 4;
                    if (x == 0) tone = 1;
                    if (Hash(x, y, id) % 17 == 0) tone--;
                    c = Brass[Clamp(tone, 0, 6)];
                    if (Hash(x, y, id * 3) % 23 == 0 && y > 6) c = Verd[1];
                }
                t.Set(x, y, c);
            }
            for (int x = 3; x < N; x += 6) { t.Set(x, 6, Brass[6]); t.Set(x + 1, 7, Brass[1]); }
            uint k = Hash(id, 1, 81) % 3;
            if (k == 0)
            {
                for (int s = 0; s < 3; s++) for (int x = 4; x < 12; x++) { t.Set(x, 9 + s * 2, Brick[0]); t.Set(x, 10 + s * 2, Brass[2]); } // a vent grille
            }
            else if (k == 1)
            {
                // a pressure gauge: a white dial in a brass bezel, its needle
                for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                {
                    float dx = x + 0.5f - 8f, dy = y + 0.5f - 10f, r = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (r < 3.2f) t.Set(x, y, r >= 2.3f ? Brass[dy < 0 ? 6 : 2] : MarbleW[3]);
                }
                t.Set(8, 10, Brass[0]); t.Set(9, 9, Amber[1]); t.Set(7, 9, MarbleW[1]); t.Set(9, 11, MarbleW[1]);
            }
        }

        // foundations under the floor (cliffs, pit walls): dark brick, a copper pipe, rivet bands; the fade from the original
        static void Footing(Tile t, int id, bool course)
        {
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                int c;
                if (course && y < 5) c = y == 0 ? MarbleW[2] : y == 1 ? MarbleW[5] : y == 2 ? MarbleW[3] : y == 3 ? Brass[4] : Brass[1]; // a marble lip, brass trim
                else
                {
                    bool mortar = y % 5 == 4 || (x + (y / 5 % 2) * 5) % 10 == 0;
                    int tone = mortar ? 0 : 2 + (int)(Hash(x / 10, y / 5, id) % 2) + (y % 5 == 0 ? 1 : 0);
                    if (!mortar && Bayer(x, y) < 2) tone--;
                    c = Brick[Clamp(tone, 0, 5)];
                }
                t.Set(x, y, c);
            }
            if (Hash(id, 0, 91) % 2 == 0)
            {
                int py = course ? 9 : 4 + (int)(Hash(id, 1, 91) % 6);
                int[] cu = { Brass[4], Brass[3], Verd[2], Brass[1] };
                for (int x = 0; x < N; x++) for (int k = 0; k < 3; k++) t.Set(x, py + k, k == 1 && Hash(x, py, id) % 5 == 0 ? Verd[2] : cu[k == 0 ? 0 : k == 1 ? 1 : 3]);
            }
        }

        // ---------- a whole tile ----------
        internal static uint[] Paint(Role role, int id, uint[] orig)
        {
            Tile t = new Tile();
            switch (role)
            {
                case Role.Floor: Checker(t, id, 0); break;
                case Role.FloorVar: Checker(t, id, 0); Circle(t, id); break;
                case Role.FloorTop: Checker(t, id, 0); Shadow(t, 0, 5); break;
                case Role.FloorLeft: Checker(t, id, 0); Shadow(t, 1, 4); break;
                case Role.FloorRight: Checker(t, id, 0); Shadow(t, 2, 4); break;
                case Role.FloorCorner: Checker(t, id, 1); Shadow(t, 0, 4); break;
                case Role.Cap: Cap(t, id, false); break;
                case Role.CapSide: Cap(t, id, true); break;
                case Role.WallTop: Pipes(t, id); break;
                case Role.WallMid: Panel(t, id); break;
                case Role.WallLow: Wainscot(t, id); break;
                case Role.PlatTop: Checker(t, id, 0); break;
                case Role.PlatTopWall: Footing(t, id, true); break;
                case Role.PlatMidWall: case Role.Pit: Footing(t, id, false); break;
                default: return orig;
            }
            bool fade = role == Role.PlatTopWall || role == Role.PlatMidWall || role == Role.Pit;
            float maxL = 0.01f;
            if (fade) foreach (uint o in orig) { if ((o >> 24) == 0) continue; float l = Lum(o); if (l > maxL) maxL = l; }
            uint[] r = new uint[N * N];
            for (int i = 0; i < r.Length; i++)
            {
                uint a = orig[i] >> 24;
                if (a == 0) { r[i] = 0; continue; }
                int c = t.C[i];
                if (c < 0) { r[i] = orig[i]; continue; }
                if (fade)
                {
                    float k = Math.Min(1f, Lum(orig[i]) / maxL * 1.15f);
                    int rr = (int)(((c >> 16) & 255) * k), gg = (int)(((c >> 8) & 255) * k), bb = (int)((c & 255) * k);
                    c = (rr << 16) | (gg << 8) | bb;
                }
                else if (role == Role.PlatTop)
                {
                    int x = i % N, y = i / N;
                    bool rim = false;
                    for (int dy = -1; dy <= 1 && !rim; dy++) for (int dx = -1; dx <= 1 && !rim; dx++) { int xx = x + dx, yy = y + dy; if (xx >= 0 && yy >= 0 && xx < N && yy < N && (orig[yy * N + xx] >> 24) == 0) rim = true; }
                    if (rim) c = (x + y) % 3 == 0 ? Brass[6] : Brass[4]; // a brass rim where the island meets the drop
                }
                r[i] = (a << 24) | (uint)(c & 0xFFFFFF);
            }
            return r;
        }

        static float Lum(uint c) { return (0.3f * ((c >> 16) & 255) + 0.59f * ((c >> 8) & 255) + 0.11f * (c & 255)) / 255f; }

        // Which role each class of the tileset's cells takes (the first that names a cell wins).
        internal static readonly string[][] Classes =
        {
            new[] { "Skip", "blackTile", "transparentTile", "overlayTiles" },
            new[] { "Pit", "pitTiles", "platformLowerWallTiles", "pitOverrideTiles" },
            new[] { "PlatTopWall", "platformTopWallTiles" },
            new[] { "PlatMidWall", "platformMidWallTiles", "platformWallTransitionTiles" },
            new[] { "CapSide", "leftWallTiles", "rightWallTiles" },
            new[] { "Cap", "topWallOverlayTiles", "topLeftCornerTile", "topRightCornerTile", "bottomLeftCornerTile", "bottomRightCornerTile", "botWallTiles", "topLeftWallTile", "topRightWallTile", "bottomLeftWallTile", "bottomRightWallTile" },
            new[] { "WallTop", "topWallTiles" },
            new[] { "WallMid", "wallTiles", "midWallTiles" },
            new[] { "WallLow", "lowerWallTiles" },
            new[] { "Floor", "floorTiles", "botFloorTiles", "floorVarTiles" },
            new[] { "FloorTop", "topFloorTiles" },
            new[] { "FloorLeft", "leftFloorTiles" },
            new[] { "FloorRight", "rightFloorTiles" },
            new[] { "FloorCorner", "topLeftFloorTile", "topRightFloorTile", "botLeftFloorTile", "botRightFloorTile", "topLeftCornerFloorTile", "topRightCornerFloorTile", "botLeftCornerFloorTile", "botRightCornerFloorTile" },
            new[] { "PlatTop", "platformTopTiles", "platformBotTiles", "platformRightTiles", "platformLeftTiles", "platformTopLeftTile", "platformTopRightTile", "platformBotLeftTile", "platformBotRightTile", "topLeftPlatformFloorTile", "topRightPlatformFloorTile", "botLeftPlatformFloorTile", "botRightPlatformFloorTile" },
        };

        internal static Role RoleOf(string name, int id)
        {
            switch (name)
            {
                case "Floor": return Hash(id, 0, 77) % 6 == 0 ? Role.FloorVar : Role.Floor; // a transmutation circle now and then
                case "Skip": return Role.None;
                default: return (Role)Enum.Parse(typeof(Role), name);
            }
        }
        #endregion

        // ---------- the game side ----------
        // The roles of a tileset atlas's cells: (top-left cell x, y in pixels) -> role, found from the TileSet whose material
        // uses this texture.
        internal sealed class Cell { internal int X, Y, Id; internal Role Role; }

        internal static List<Cell> CellsFor(Texture atlas, int w, int h)
        {
            IDictionary sets = Traverse.Create(typeof(TileSet)).Field("tileSets").GetValue() as IDictionary;
            if (sets == null || atlas == null) return null;
            foreach (DictionaryEntry kv in sets)
            {
                TileSet ts = kv.Value as TileSet;
                if (ts == null || ts.material == null || ts.material.mainTexture != atlas) continue;
                int cols = Traverse.Create(ts).Field("width").GetValue<int>();
                if (cols <= 0) return null;
                Dictionary<int, Cell> byId = new Dictionary<int, Cell>();
                foreach (string[] cls in Classes)
                    for (int k = 1; k < cls.Length; k++)
                    {
                        FieldInfo f = AccessTools.Field(typeof(TileSet), cls[k]);
                        if (f == null) continue;
                        List<int> ids = new List<int>();
                        if (f.FieldType == typeof(int[])) { int[] a = f.GetValue(ts) as int[]; if (a != null) ids.AddRange(a); }
                        else if (f.FieldType == typeof(int)) ids.Add((int)f.GetValue(ts));
                        foreach (int id in ids)
                        {
                            if (id < 0 || byId.ContainsKey(id)) continue;
                            int x = (id % cols) * ts.tileWidth, y = (id / cols) * ts.tileHeight;
                            if (x + 16 > w || y + 16 > h) continue;
                            byId[id] = new Cell { X = x, Y = y, Id = id, Role = RoleOf(cls[0], id) };
                        }
                    }
                return new List<Cell>(byId.Values);
            }
            return null;
        }

        // Paints the Athanor's tiles over an atlas's tile cells (px: Unity's bottom-up rows). Returns how many cells.
        internal static int Repaint(Color32[] px, int w, int h, List<Cell> cells)
        {
            if (cells == null) return 0;
            int n = 0;
            uint[] orig = new uint[256];
            foreach (Cell c in cells)
            {
                if (c.Role == Role.None) continue;
                for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++)
                {
                    Color32 o = px[(h - 1 - (c.Y + y)) * w + c.X + x];
                    orig[y * 16 + x] = ((uint)o.a << 24) | ((uint)o.r << 16) | ((uint)o.g << 8) | o.b;
                }
                uint[] r = Paint(c.Role, c.Id, orig);
                for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++)
                {
                    uint v = r[y * 16 + x];
                    px[(h - 1 - (c.Y + y)) * w + c.X + x] = new Color32((byte)(v >> 16), (byte)(v >> 8), (byte)v, (byte)(v >> 24));
                }
                n++;
            }
            return n;
        }
    }
}
