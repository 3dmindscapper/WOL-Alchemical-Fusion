using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.90: the Radiance stage's tileset (a sanctum of light, on its host's atlas: the Air stage's scene), every tile
    // cell by its class: white marble floors on a gold grid with sunbursts inlaid; coping edged in gold leaf; a frieze of
    // gold halos; white stone walls with stained-glass windows of gold and amber; gold-leaf plinths; and drops that open
    // not on darkness but on bright sky with clouds far below.
    internal static class RadiantArt
    {
        #region pure (no Unity objects: tools/ossuary_preview.ps1 -Art RadiantArt.cs renders these to PNG)
        internal enum Role { None, Floor, FloorVar, FloorTop, FloorLeft, FloorRight, FloorCorner, Cap, CapSide, WallTop, WallMid, WallLow, PlatTop, PlatTopWall, PlatMidWall, Pit }

        internal static readonly int[] Stone = { 0x6E6458, 0x8E8478, 0xAEA496, 0xCCC4B4, 0xE4DECE, 0xF4F0E4, 0xFFFCF4 };
        internal static readonly int[] Gold = { 0x7A5418, 0xB4842C, 0xE0B448, 0xFFDC7E, 0xFFF4C8 };
        internal static readonly int[] Sky = { 0x9CC8F0, 0xBCDCF8, 0xDCEEFF, 0xF4FAFF };
        internal static readonly int[] Glass = { 0xC07A1E, 0xF0B040, 0xFFE08A, 0x8AB4E8, 0xFFFFFF };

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

        // white marble slabs with a gold seam on the cell's top and left edges, bevelled, a soft sheen
        static void Marble(Tile t, int id, int dim)
        {
            uint kh = Hash(id, 1, 7) % 8;
            int k = kh < 4 ? 0 : kh < 6 ? 1 : kh < 7 ? 2 : 3;
            int sx = k == 1 || k == 3 ? 8 : 99, sy = k == 2 || k == 3 ? 8 : 99;
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                if (x == 0 || y == 0) { t.Set(x, y, (x + y) % 6 == 0 ? Gold[3] : Gold[2]); continue; }
                if (x == sx || y == sy) { t.Set(x, y, Stone[2]); continue; }
                int tone = 4 - dim;
                bool top = y == 1 || y == sy + 1, left = x == 1 || x == sx + 1, bottom = y == N - 1 || y == sy - 1, right = x == N - 1 || x == sx - 1;
                if (top || left) tone += 1; if (bottom || right) tone -= 1;
                if ((x - y + (int)(Hash(id, 0, 3) % 9)) % 13 == 0 && Hash(x, y, id) % 3 != 0) tone--; // a pale vein
                t.Set(x, y, Stone[Clamp(tone, 1, 6)]);
            }
        }

        // a sunburst inlaid in gold: a disc and its rays
        static void Sun(Tile t, int id)
        {
            for (int y = 1; y < N; y++) for (int x = 1; x < N; x++)
            {
                float dx = x + 0.5f - 8.5f, dy = y + 0.5f - 8.5f, r = (float)Math.Sqrt(dx * dx + dy * dy);
                double a = Math.Atan2(dy, dx);
                bool disc = r < 2.4f, ring = r > 2.4f && r < 3.2f, ray = r >= 3.2f && r < 6.8f && Math.Abs(Math.Sin(a * 6)) > 0.93;
                if (disc) t.Set(x, y, r < 1.2f ? Gold[4] : Gold[3]);
                else if (ring) t.Set(x, y, Gold[1]);
                else if (ray) t.Set(x, y, r < 5f ? Gold[3] : Gold[2]);
            }
        }

        static void Shadow(Tile t, int side, int depth)
        {
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                int d = side == 0 ? y : side == 1 ? x : N - 1 - x;
                if (d >= depth) continue;
                int c = t.Get(x, y); int steps = depth - d > 2 ? 2 : 1;
                int i = Array.IndexOf(Stone, c); if (i >= 0) { t.Set(x, y, Stone[Math.Max(0, i - steps)]); continue; }
                i = Array.IndexOf(Gold, c); if (i >= 0) t.Set(x, y, Gold[Math.Max(0, i - steps)]);
            }
        }

        // coping: white stone with a gold-leaf front edge
        static void Cap(Tile t, int id, bool side)
        {
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                int u = side ? y : x, v = side ? x : y; int c;
                if (u == 0) c = Stone[1];
                else if (v >= 12) c = v == 12 ? Gold[4] : v == 13 ? Gold[3] : v == 14 ? Gold[2] : Gold[1];
                else { int tone = 4; if (v <= 1) tone = 6; else if (v <= 3) tone = 5; else if (v >= 10) tone = 3; if (u == 1) tone++; if (u == N - 1) tone--; c = Stone[Clamp(tone, 1, 6)]; }
                t.Set(x, y, c);
            }
        }

        // the top of the wall face: a frieze of gold halos (rings) on white stone
        static void Halos(Tile t, int id)
        {
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) t.Set(x, y, y == 0 || y == N - 1 ? Gold[2] : Stone[(y < 3 ? 5 : 4) - (Bayer(x, y) < 2 ? 1 : 0)]);
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                float dx = x + 0.5f - 8f, dy = y + 0.5f - 8f, r = (float)Math.Sqrt(dx * dx + dy * dy);
                if (r > 3.6f && r < 4.8f) t.Set(x, y, dy < 0 ? Gold[3] : Gold[2]);
                else if (r <= 1.2f) t.Set(x, y, Gold[4]);
            }
        }

        // the wall face: white stone courses; some hold a tall stained-glass window of gold and amber light
        static void Window(Tile t, int id)
        {
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                bool course = y % 8 == 7 || (x + (y / 8) * 8) % 16 == 0;
                t.Set(x, y, course ? Stone[2] : Stone[4 - (y % 8 == 0 ? -1 : 0) - (Hash(x, y, id) % 23 == 0 ? 1 : 0)]);
            }
            if (Hash(id, 1, 31) % 3 == 0)
            {
                for (int y = 1; y < N; y++) for (int x = 4; x < 12; x++)
                {
                    float dx = x + 0.5f - 8f; bool arch = y < 5 && dx * dx + (y - 5f) * (y - 5f) > 16f;
                    if (arch) continue;
                    bool lead = x == 4 || x == 11 || x == 8 || y == 9 || (y < 5 && dx * dx + (y - 5f) * (y - 5f) > 10f);
                    int pane = ((x < 8 ? 0 : 1) + (y < 9 ? 0 : 2) + (int)(Hash(id, x / 4, 33) % 3)) % 4;
                    t.Set(x, y, lead ? Gold[1] : Glass[pane]);
                }
            }
            else { int px = 3 + (int)(Hash(id, 2, 32) % 9); for (int y = 0; y < N; y++) { t.Set(px, y, Gold[3]); t.Set(px + 1, y, Gold[1]); } }
        }

        // the wall's foot: gold leaf over a white plinth, light pooling on the floor
        static void Plinth(Tile t, int id)
        {
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                int c = y < 3 ? Stone[5] : y == 3 ? Gold[3] : y < 12 ? Stone[3 + (y < 6 ? 1 : 0)] : y == 12 ? Gold[2] : Stone[2];
                if (y >= 4 && y < 12 && (x % 8 == 4) && y % 2 == 0) c = Gold[2]; // gold studs
                t.Set(x, y, c);
            }
        }

        // the drops: not darkness but bright sky, clouds drifting far below
        static void SkyDrop(Tile t, int id, bool course)
        {
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                int c;
                if (course && y < 4) c = y == 0 ? Gold[3] : y == 1 ? Stone[5] : Stone[3];
                else
                {
                    int band = (y + (int)(Hash(x / 6, 0, id) % 3)) / 5;
                    c = Sky[Clamp(band % 3, 0, 3)];
                    float cl = (float)Math.Sin((x + id * 3) * 0.6f) + (float)Math.Sin(y * 0.9f + id);
                    if (cl > 1.2f) c = Sky[3];
                }
                t.Set(x, y, c);
            }
        }

        // ---------- a whole tile ----------
        internal static uint[] Paint(Role role, int id, uint[] orig)
        {
            Tile t = new Tile();
            switch (role)
            {
                case Role.Floor: Marble(t, id, 0); break;
                case Role.FloorVar: Marble(t, id, 0); Sun(t, id); break;
                case Role.FloorTop: Marble(t, id, 0); Shadow(t, 0, 4); break;
                case Role.FloorLeft: Marble(t, id, 0); Shadow(t, 1, 3); break;
                case Role.FloorRight: Marble(t, id, 0); Shadow(t, 2, 3); break;
                case Role.FloorCorner: Marble(t, id, 1); Shadow(t, 0, 3); break;
                case Role.Cap: Cap(t, id, false); break;
                case Role.CapSide: Cap(t, id, true); break;
                case Role.WallTop: Halos(t, id); break;
                case Role.WallMid: Window(t, id); break;
                case Role.WallLow: Plinth(t, id); break;
                case Role.PlatTop: Marble(t, id, 0); break;
                case Role.PlatTopWall: SkyDrop(t, id, true); break;
                case Role.PlatMidWall: case Role.Pit: SkyDrop(t, id, false); break;
                default: return orig;
            }
            uint[] r = new uint[N * N];
            for (int i = 0; i < r.Length; i++)
            {
                uint a = orig[i] >> 24;
                int c = t.C[i];
                bool sky = role == Role.Pit || role == Role.PlatMidWall || role == Role.PlatTopWall;
                if (a == 0 && !(sky && c >= 0 && false)) { r[i] = 0; continue; }
                if (c < 0) { r[i] = orig[i]; continue; }
                if (role == Role.PlatTop)
                {
                    int x = i % N, y = i / N; bool rim = false;
                    for (int dy = -1; dy <= 1 && !rim; dy++) for (int dx = -1; dx <= 1 && !rim; dx++) { int xx = x + dx, yy = y + dy; if (xx >= 0 && yy >= 0 && xx < N && yy < N && (orig[yy * N + xx] >> 24) == 0) rim = true; }
                    if (rim) c = (x + y) % 3 == 0 ? Gold[4] : Gold[2];
                }
                r[i] = (0xFFu << 24) | (uint)(c & 0xFFFFFF); // the sky stays bright: no fade into the dark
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
                case "Floor": return Hash(id, 0, 77) % 6 == 0 ? Role.FloorVar : Role.Floor; // a sunburst now and then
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

        // Paints the tiles over an atlas's tile cells (px: Unity's bottom-up rows). Returns how many cells.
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
