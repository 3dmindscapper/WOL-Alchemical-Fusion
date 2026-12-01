using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.71: the Ossuary's crypt tileset, drawn in code (EXPANSION_PLAN.md section 4). Every stage tileset is a 32x32
    // grid of 16px cells, and the game says which cells are floors, wall caps, wall faces, pit edges... (TileSet's id
    // arrays). Each of those cells is painted over with our own crypt tile of its kind, keeping the original's alpha so it
    // still fits its neighbours and the collision:
    //   floors       cracked flagstones (seams on the cell's top and left edges, so any neighbours tile), bone-mosaic
    //                inlays, grave dirt; shadow where they meet a wall
    //   wall caps    carved coping stones, some with a small skull relief
    //   wall tops    arched niches, a skull in each, some with green fire in its eyes
    //   wall faces   an ossuary stack: rows of femurs and skulls
    //   wall bases   ashlar with a moulding, wax drips, candle stubs burning green
    //   cliffs, pits earth and bone strata, fading into the dark the way the game's own cliffs do
    //   platforms    flagstones with crumbled rims
    // The cells that aren't tiles (props, decorations) keep the ramp recolour until our props replace them.
    internal static class OssuaryArt
    {
        #region pure (no Unity objects: tools/ossuary_preview.ps1 renders these to PNG)
        internal enum Role { None, Floor, FloorVar, FloorTop, FloorLeft, FloorRight, FloorCorner, Cap, CapSide, WallTop, WallMid, WallLow, PlatTop, PlatTopWall, PlatMidWall, Pit }

        internal static readonly int[] Stone = { 0x0E0C12, 0x1A1720, 0x272330, 0x353040, 0x454052, 0x575166, 0x6C667A, 0x857F92 };
        internal static readonly int[] BoneT = { 0x2A2026, 0x54464A, 0x80726E, 0xAEA296, 0xD2C8B8, 0xEEE8DA, 0xFFFFF6 };
        internal static readonly int[] Flag = { 0x0E0C0E, 0x1A171A, 0x262224, 0x332E31, 0x403A3E, 0x4F484C, 0x60585C, 0x746B6E }; // the floor: greyer and warmer than the walls
        internal static readonly int[] Dirt = { 0x0C090C, 0x171116, 0x231A1E, 0x302428, 0x3E3032, 0x4E3E3E };
        internal static readonly int[] Violet = { 0x0A0610, 0x160C20, 0x241436, 0x36204C };
        internal static readonly int[] Ecto = { 0x0E4A36, 0x1E7E58, 0x3CB47C, 0x7AE0A6, 0xC0FAD4, 0xF4FFF8 };
        internal const int Wax = 0xDCD4C2, WaxShade = 0xA89C88;

        const int N = 16;
        static uint Hash(int x, int y, int s) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + s * 1442695041); h = (h ^ (h >> 13)) * 1274126177u; return h ^ (h >> 16); } }
        static readonly int[] Bayer4 = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
        static int Bayer(int x, int y) { return Bayer4[(y & 3) * 4 + (x & 3)]; }
        static int Clamp(int v, int lo, int hi) { return v < lo ? lo : v > hi ? hi : v; }

        // A tile is painted in "paper" coordinates: x right, y DOWN from the top left; colours 0xRRGGBB, -1 = keep clear.
        sealed class Tile
        {
            internal readonly int[] C = new int[N * N];
            internal Tile() { for (int i = 0; i < C.Length; i++) C[i] = -1; }
            internal void Set(int x, int y, int c) { if (x >= 0 && y >= 0 && x < N && y < N) C[y * N + x] = c; }
            internal int Get(int x, int y) { return x >= 0 && y >= 0 && x < N && y < N ? C[y * N + x] : -1; }
        }

        // ---------- the pieces ----------
        // a flagstone field: slabs split by the variant, mortar on the top / left edges and the splits, bevelled, pitted
        static void Flags(Tile t, int id, int baseTone)
        {
            uint kh = Hash(id, 1, 7) % 8;
            int k = kh < 4 ? 0 : kh < 6 ? 1 : kh < 7 ? 2 : 3; // mostly one big slab
            int sx = k == 1 || k == 3 ? 8 : 99, sy = k == 2 || k == 3 ? 8 : 99;
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                bool mortar = x == 0 || y == 0 || x == sx || y == sy;
                if (mortar) { t.Set(x, y, Flag[1]); continue; }
                int slab = (x > sx ? 1 : 0) + (y > sy ? 2 : 0);
                int tone = baseTone + (int)(Hash(id, slab, 3) % 3) - 1;
                bool top = y == 1 || y == sy + 1, left = x == 1 || x == sx + 1, bottom = y == N - 1 || y == sy - 1, right = x == N - 1 || x == sx - 1;
                if (top || left) tone++;
                if (bottom || right) tone--;
                uint h = Hash(x, y, id * 13 + 5);
                if (h % 31 == 0) tone--; else if (h % 53 == 0) tone++;
                t.Set(x, y, Flag[Clamp(tone, 1, 7)]);
            }
            // a crack: a straight run with a kink and a short branch
            if (Hash(id, 9, 1) % 4 == 0)
            {
                int cx = 3 + (int)(Hash(id, 2, 2) % 9), cy = 2 + (int)(Hash(id, 3, 2) % 5);
                int dx = Hash(id, 4, 2) % 2 == 0 ? 1 : -1;
                for (int i = 0; i < 9; i++)
                {
                    if (t.Get(cx, cy) != Flag[1]) { t.Set(cx, cy, Flag[1]); if (t.Get(cx + 1, cy) != Flag[1] && t.Get(cx + 1, cy) >= 0) t.Set(cx + 1, cy, Flag[Clamp(baseTone + 1, 1, 7)]); }
                    cy++; if (i % 3 == 2) cx += dx;
                    if (i == 4) { int bx = cx - dx, by = cy; for (int j = 0; j < 3; j++) { bx -= dx; if (t.Get(bx, by) >= 0) t.Set(bx, by, Flag[1]); } }
                    if (cx < 1 || cy < 1 || cx > 14 || cy > 14) break;
                }
            }
            // grave dirt in a corner of some
            if (Hash(id, 4, 4) % 5 == 0)
            {
                int ox = Hash(id, 5, 5) % 2 == 0 ? 1 : 10, oy = Hash(id, 6, 5) % 2 == 0 ? 1 : 10;
                for (int y = 0; y < 5; y++) for (int x = 0; x < 5; x++)
                    if ((x - 2) * (x - 2) + (y - 2) * (y - 2) <= 5 && Hash(ox + x, oy + y, id) % 3 != 0) t.Set(ox + x, oy + y, Dirt[2 + (int)(Hash(x, y, id) % 2)]);
            }
        }

        // a small bone inlaid in the floor (or a tiny skull), outlined dark
        static void Inlay(Tile t, int id)
        {
            bool skull = Hash(id, 8, 8) % 2 == 0;
            int cx = 5 + (int)(Hash(id, 7, 3) % 6), cy = 5 + (int)(Hash(id, 7, 4) % 6);
            if (skull)
            {
                string[] s = { ".###.", "#####", "#o#o#", ".###.", ".#.#." };
                for (int y = 0; y < 5; y++) for (int x = 0; x < 5; x++)
                {
                    char ch = s[y][x]; if (ch == '.') continue;
                    t.Set(cx - 2 + x, cy - 2 + y, ch == 'o' ? Violet[0] : y == 0 || x == 0 ? BoneT[4] : BoneT[3]);
                }
                for (int y = -3; y <= 3; y++) for (int x = -3; x <= 3; x++) { int c = t.Get(cx + x, cy + y); if (c >= 0 && Array.IndexOf(Flag, c) >= 0 && (Math.Abs(x) == 3 || Math.Abs(y) == 3)) t.Set(cx + x, cy + y, Flag[2]); }
            }
            else
            {
                bool vert = Hash(id, 6, 6) % 2 == 0;
                for (int i = -3; i <= 3; i++)
                {
                    int x = vert ? cx : cx + i, y = vert ? cy + i : cy;
                    t.Set(x, y, BoneT[i < 0 ? 4 : 3]);
                    if (Math.Abs(i) == 3) { t.Set(vert ? x - 1 : x, vert ? y : y - 1, BoneT[4]); t.Set(vert ? x + 1 : x, vert ? y : y + 1, BoneT[2]); }
                }
            }
        }

        static void Shadow(Tile t, int side, int depth)
        {
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                int d = side == 0 ? y : side == 1 ? x : N - 1 - x;
                if (d >= depth) continue;
                int c = t.Get(x, y); int i = Array.IndexOf(Flag, c);
                int steps = depth - d > 2 ? 2 : 1;
                if (i > 0) t.Set(x, y, Flag[Math.Max(1, i - steps)]);
                else { int j = Array.IndexOf(Dirt, c); if (j > 0) t.Set(x, y, Dirt[Math.Max(0, j - steps)]); }
            }
        }

        // coping: one rounded block per cell, bright top, dark underside; some carry a small skull relief
        static void Cap(Tile t, int id, bool side)
        {
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                int u = side ? y : x, v = side ? x : y; // along / across the wall
                if (u == 0) { t.Set(x, y, Stone[1]); continue; }
                int tone = 5;
                if (v <= 1) tone = 7; else if (v <= 3) tone = 6; else if (v >= 13) tone = 2; else if (v >= 11) tone = 3;
                if (u == 1) tone++;
                if (u == N - 1) tone--;
                uint h = Hash(x, y, id * 7 + 1);
                if (h % 23 == 0) tone--;
                if (Bayer(x, y) < 2 && h % 4 == 0) tone--;
                t.Set(x, y, Stone[Clamp(tone, 1, 7)]);
            }
            if (!side && Hash(id, 1, 9) % 3 == 0)
            {
                string[] s = { ".##.", "#oo#", ".##." };
                for (int y = 0; y < 3; y++) for (int x = 0; x < 4; x++) { char ch = s[y][x]; if (ch == '.') continue; t.Set(6 + x, 6 + y, ch == 'o' ? Stone[2] : Stone[7]); }
            }
        }

        // a skull, 6x5 (paper coordinates), eyes dark or burning green
        static void Skull(Tile t, int x0, int y0, bool burning, int shade)
        {
            string[] s = { ".####.", "######", "#o##o#", ".####.", ".#.#.." };
            for (int y = 0; y < 5; y++) for (int x = 0; x < 6; x++)
            {
                char ch = s[y][x]; if (ch == '.') continue;
                int c = ch == 'o' ? (burning ? Ecto[3] : Violet[0]) : BoneT[Clamp((y == 0 || x == 0 ? 5 : y >= 3 ? 3 : 4) - shade, 1, 6)];
                t.Set(x0 + x, y0 + y, c);
            }
            if (burning) { t.Set(x0 + 1, y0 + 1, Ecto[2]); t.Set(x0 + 4, y0 + 1, Ecto[2]); }
        }

        // the upper wall: an arched niche with a skull in it
        static void Niche(Tile t, int id)
        {
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                int tone = 4 + (int)(Hash(x / 4, y / 3, id) % 2);
                if (y == 0 || x == 0) tone = 1;
                else if (y == 1 || x == 1) tone++;
                uint h = Hash(x, y, id * 3);
                if (h % 19 == 0) tone--;
                t.Set(x, y, Stone[Clamp(tone, 1, 7)]);
            }
            // the arch: 10 wide, round top
            for (int y = 3; y < N; y++) for (int x = 3; x <= 12; x++)
            {
                float dx = x - 7.5f, dy = y - 7.5f;
                bool inside = y >= 8 ? true : dx * dx + dy * dy * 1.1f <= 21f;
                if (!inside) continue;
                int c = y == N - 1 ? Stone[6] : (y >= 13 ? Violet[1] : Violet[x <= 4 || y <= 5 ? 0 : 1]);
                t.Set(x, y, c);
            }
            // the rim: lit on the upper left of the opening, the sill bright
            for (int y = 3; y < N; y++) for (int x = 2; x <= 13; x++)
            {
                int c = t.Get(x, y);
                bool open = Array.IndexOf(Violet, c) >= 0;
                if (open) continue;
                bool next = Array.IndexOf(Violet, t.Get(x + 1, y)) >= 0 || Array.IndexOf(Violet, t.Get(x, y + 1)) >= 0;
                bool prev = Array.IndexOf(Violet, t.Get(x - 1, y)) >= 0 || Array.IndexOf(Violet, t.Get(x, y - 1)) >= 0;
                if (next) t.Set(x, y, Stone[7]); else if (prev) t.Set(x, y, Stone[2]);
            }
            Skull(t, 5, 9, Hash(id, 3, 3) % 4 == 0, 0);
            for (int x = 3; x <= 12; x++) t.Set(x, N - 1, Stone[6]);
        }

        // the wall's face: rows of stacked bones and skulls in the dark, every row different: a long femur, two short
        // bones, a skull and a bone, two skulls, now and then a gap
        static void Ossuary(Tile t, int id)
        {
            for (int i = 0; i < t.C.Length; i++) t.C[i] = Violet[(i / N + i % N) % 5 == 0 ? 1 : 0];
            for (int row = 0; row < 3; row++)
            {
                int y0 = 1 + row * 5 + (int)(Hash(id, row, 23) % 2);
                uint h = Hash(id, row, 17);
                int kind = (int)(h % 7), d = row == 2 ? 1 : 0;
                bool glow = (h >> 6) % 7 == 0;
                switch (kind)
                {
                    case 0: case 1: Femur(t, 1 + (int)((h >> 3) % 2), 13 + (int)((h >> 4) % 2), y0 + 1, d); break;
                    case 2: Femur(t, 1, 6, y0 + 1, d); Femur(t, 9, 14, y0 + 1, d + (int)((h >> 5) % 2)); break;
                    case 3: Skull(t, 1, y0, glow, d); Femur(t, 8, 14, y0 + 1, d); break;
                    case 4: Femur(t, 1, 7, y0 + 1, d); Skull(t, 9, y0, glow, d); break;
                    case 5: Skull(t, 1, y0, false, d + 1); Skull(t, 8, y0, glow, d); break;
                    default: Femur(t, 3, 11, y0 + 1, d + 1); break; // a lone bone sunk back in the dark
                }
            }
        }

        static void Femur(Tile t, int x0, int x1, int y, int d)
        {
            for (int x = x0; x <= x1; x++)
            {
                bool knob = x <= x0 + 1 || x >= x1 - 1;
                int hi = Clamp(4 - d, 1, 6), mid = Clamp(3 - d, 1, 6), lo = Clamp(2 - d, 0, 6);
                if (knob) { t.Set(x, y - 1, BoneT[mid]); t.Set(x, y, BoneT[hi]); t.Set(x, y + 1, BoneT[mid]); t.Set(x, y + 2, BoneT[lo]); }
                else { t.Set(x, y, BoneT[hi]); t.Set(x, y + 1, BoneT[mid]); t.Set(x, y + 2, Violet[1]); }
            }
            t.Set(x0, y - 1, BoneT[Clamp(4 - d, 1, 6)]); t.Set(x0 + 1, y - 1, BoneT[Clamp(5 - d, 1, 6)]);
        }

        // the base course: an ashlar block, a moulding, then grime toward the floor; wax drips or a candle on some
        static void Base(Tile t, int id)
        {
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                int tone;
                if (y == 0 || x == 0) tone = 1;
                else if (y <= 9) { tone = 4 + (int)(Hash(x / 3, y / 2, id) % 2); if (y == 1 || x == 1) tone++; if (y == 9) tone--; }
                else if (y == 10) tone = 6;
                else if (y == 11) tone = 2;
                else tone = 4 - (y - 11);
                uint h = Hash(x, y, id * 5 + 2);
                if (y < 10 && h % 21 == 0) tone--;
                t.Set(x, y, Stone[Clamp(tone, 1, 7)]);
            }
            int k = (int)(Hash(id, 2, 13) % 3);
            if (k == 0)
            {
                // a candle stub on the moulding, burning green
                int cx = 6 + (int)(Hash(id, 3, 13) % 4);
                for (int y = 6; y <= 10; y++) { t.Set(cx, y, Wax); t.Set(cx + 1, y, WaxShade); }
                t.Set(cx, 5, Ecto[3]); t.Set(cx, 4, Ecto[4]); t.Set(cx + 1, 4, Ecto[2]); t.Set(cx, 3, Ecto[2]);
                for (int y = 11; y <= 13; y++) if (Hash(cx, y, id) % 2 == 0) t.Set(cx + (y - 11) % 2, y, WaxShade); // wax run down
            }
            else if (k == 1)
            {
                for (int d = 0; d < 3; d++) { int x = 2 + (int)(Hash(id, d, 21) % 12), len = 2 + (int)(Hash(id, d, 22) % 4); for (int y = 10; y < 10 + len && y < N; y++) t.Set(x, y, y == 10 ? Wax : WaxShade); }
            }
        }

        // earth and bone strata (cliffs, pit walls); the fade into the dark comes from the original tile
        static void Strata(Tile t, int id, bool course)
        {
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                int c;
                if (course && y < 7)
                {
                    int tone = y == 0 || x % 8 == 0 ? 1 : y == 1 ? 6 : y >= 5 ? 3 : 4;
                    c = Stone[tone];
                }
                else
                {
                    int band = (y + (int)(Hash(x / 5, 0, id) % 2)) / 3;
                    int tone = 2 + (band % 2) + (Hash(x, y, id) % 7 == 0 ? 1 : 0) - (Bayer(x, y) < 2 ? 1 : 0);
                    c = Dirt[Clamp(tone, 0, 5)];
                }
                t.Set(x, y, c);
            }
            // bones and a skull buried in the earth
            uint h = Hash(id, 0, 31);
            if (h % 3 == 0) Skull(t, 3 + (int)(h % 7), course ? 9 : 4 + (int)((h >> 3) % 6), false, 2);
            int bx = 2 + (int)((h >> 5) % 8), by = course ? 13 : 2 + (int)((h >> 9) % 10);
            for (int x = bx; x < bx + 5; x++) { t.Set(x, by, BoneT[3]); t.Set(x, by + 1, BoneT[2]); }
            t.Set(bx - 1, by, BoneT[3]); t.Set(bx + 5, by + 1, BoneT[2]);
        }

        // ---------- a whole tile ----------
        // orig: the original cell (paper coordinates, 0xAARRGGBB as uint); returns paper-coordinate ARGB.
        internal static uint[] Paint(Role role, int id, uint[] orig)
        {
            Tile t = new Tile();
            switch (role)
            {
                case Role.Floor: Flags(t, id, 4); break;
                case Role.FloorVar: Flags(t, id, 4); Inlay(t, id); break;
                case Role.FloorTop: Flags(t, id, 4); Shadow(t, 0, 5); break;
                case Role.FloorLeft: Flags(t, id, 4); Shadow(t, 1, 4); break;
                case Role.FloorRight: Flags(t, id, 4); Shadow(t, 2, 4); break;
                case Role.FloorCorner: Flags(t, id, 3); Shadow(t, 0, 4); break;
                case Role.Cap: Cap(t, id, false); break;
                case Role.CapSide: Cap(t, id, true); break;
                case Role.WallTop: Niche(t, id); break;
                case Role.WallMid: Ossuary(t, id); break;
                case Role.WallLow: Base(t, id); break;
                case Role.PlatTop: Flags(t, id, 4); break;
                case Role.PlatTopWall: Strata(t, id, true); break;
                case Role.PlatMidWall: case Role.Pit: Strata(t, id, false); break;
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
                    // the game's cliffs fade to black downward: keep that fade, on our strata
                    float k = Math.Min(1f, Lum(orig[i]) / maxL * 1.15f);
                    int rr = (int)(((c >> 16) & 255) * k), gg = (int)(((c >> 8) & 255) * k), bb = (int)((c & 255) * k);
                    c = (rr << 16) | (gg << 8) | bb;
                }
                else if (role == Role.PlatTop)
                {
                    // a crumbled rim where the island meets the drop
                    int x = i % N, y = i / N;
                    bool rim = false;
                    for (int dy = -1; dy <= 1 && !rim; dy++) for (int dx = -1; dx <= 1 && !rim; dx++) { int xx = x + dx, yy = y + dy; if (xx >= 0 && yy >= 0 && xx < N && yy < N && (orig[yy * N + xx] >> 24) == 0) rim = true; }
                    if (rim) c = Hash(x, y, id) % 3 == 0 ? Stone[6] : Stone[2];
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
                case "Floor": return Hash(id, 0, 77) % 4 == 0 ? Role.FloorVar : Role.Floor; // a bone inlay now and then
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

        // Paints the crypt tiles over an atlas's tile cells (px: Unity's bottom-up rows). Returns how many cells.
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
