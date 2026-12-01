using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.86: the Chaos stage's tileset (Sura's corruption made a stage of its own), drawn on the Ossuary's method over
    // its host's atlas (the Lightning stage's scene), every tile cell by its class, the original's alpha kept:
    //   floors       glassy obsidian slabs, rifts of violet light cracking through some; Sura's chaos star inlaid now and then
    //   wall caps    obsidian coping lit violet from below
    //   wall tops    violet crystals jutting from the dark rock
    //   wall faces   void rock with fissures of light; now and then an eye of chaos light
    //   wall bases   cracked rock with violet light seeping out along the floor
    //   cliffs, pits void rock fading into the dark, stars far below
    internal static class ChaosArt
    {
        #region pure (no Unity objects: tools/ossuary_preview.ps1 -Art ChaosArt.cs renders these to PNG)
        internal enum Role { None, Floor, FloorVar, FloorTop, FloorLeft, FloorRight, FloorCorner, Cap, CapSide, WallTop, WallMid, WallLow, PlatTop, PlatTopWall, PlatMidWall, Pit }

        internal static readonly int[] Void = { 0x060309, 0x0D0814, 0x150D20, 0x1F142E, 0x2A1C3C, 0x37264C, 0x46325E };
        internal static readonly int[] Glow = { 0x3C1A6A, 0x6430B0, 0x9A5CF0, 0xC8A0FF, 0xF0E4FF };
        internal static readonly int[] Rose = { 0x7A1E66, 0xC03AA0, 0xFF6AD0 };
        internal const int Star = 0xE8DCFF;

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
        // obsidian slabs: dark glassy stone split by the variant, bevelled, a glassy glint on some edges
        static void Obsidian(Tile t, int id, int dim)
        {
            uint kh = Hash(id, 1, 7) % 8;
            int k = kh < 3 ? 0 : kh < 5 ? 1 : kh < 7 ? 2 : 3;
            int sx = k == 1 || k == 3 ? 8 : 99, sy = k == 2 || k == 3 ? 8 : 99;
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                bool seam = x == 0 || y == 0 || x == sx || y == sy;
                if (seam) { t.Set(x, y, Void[0]); continue; }
                int slab = (x > sx ? 1 : 0) + (y > sy ? 2 : 0);
                int tone = 3 + (int)(Hash(id, slab, 3) % 2) - dim;
                bool top = y == 1 || y == sy + 1, left = x == 1 || x == sx + 1, bottom = y == N - 1 || y == sy - 1, right = x == N - 1 || x == sx - 1;
                if (top || left) tone += 2;
                if (bottom || right) tone--;
                if ((x + y) % 7 == 0 && (top || left) && Hash(id, slab, 5) % 2 == 0) tone++; // a glassy glint
                if (Hash(x, y, id * 13 + 5) % 37 == 0) tone--;
                t.Set(x, y, Void[Clamp(tone, 1, 6)]);
            }
        }

        // a rift: a wandering crack that glows from inside, its core bright, a soft glow round it
        static void Rift(Tile t, int id, int salt, bool inside = false)
        {
            int cx = 2 + (int)(Hash(id, 2, salt) % 12), cy = inside ? 2 + (int)(Hash(id, 5, salt) % 2) : 0;
            int len = inside ? 10 + (int)(Hash(id, 6, salt) % 3) : 18;
            int dx = Hash(id, 4, salt) % 2 == 0 ? 1 : -1;
            List<int> path = new List<int>();
            for (int i = 0; i < len && cy < (inside ? N - 2 : N); i++)
            {
                path.Add(cy * N + cx);
                cy++; if (Hash(id, i, salt + 9) % 3 == 0) cx += dx; if (Hash(id, i, salt + 11) % 7 == 0) dx = -dx;
                if (cx < 1 || cx > N - 2) { dx = -dx; cx += 2 * dx; }
            }
            foreach (int p in path)
            {
                int x = p % N, y = p / N;
                foreach (int ox in new[] { -1, 1 }) { int c = t.Get(x + ox, y); if (c >= 0 && Array.IndexOf(Glow, c) < 0 && Bayer(x + ox, y) < 10) t.Set(x + ox, y, Glow[0]); }
            }
            foreach (int p in path) { int x = p % N, y = p / N; t.Set(x, y, Hash(x, y, id) % 3 == 0 ? Glow[3] : Glow[2]); }
        }

        // Sura's chaos star inlaid: eight arrows out from a ring, in violet light
        static void ChaosStar(Tile t, int id)
        {
            for (int y = 1; y < N; y++) for (int x = 1; x < N; x++)
            {
                float dx = x + 0.5f - 8.5f, dy = y + 0.5f - 8.5f, r = (float)Math.Sqrt(dx * dx + dy * dy);
                bool ring = r > 2.2f && r < 3.2f;
                bool spoke = r >= 3.2f && r < 6.6f && (Math.Abs(dx) < 0.6f || Math.Abs(dy) < 0.6f || Math.Abs(Math.Abs(dx) - Math.Abs(dy)) < 0.7f);
                bool head = r >= 5.4f && r < 7f && (Math.Abs(dx) < 1.6f && Math.Abs(dy) > 5f || Math.Abs(dy) < 1.6f && Math.Abs(dx) > 5f);
                if (ring || spoke || head) t.Set(x, y, r < 3.2f ? Glow[3] : Glow[2]);
                else if (r < 2.2f) t.Set(x, y, Void[1]);
            }
            t.Set(8, 8, Rose[2]);
        }

        static void Shadow(Tile t, int side, int depth)
        {
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                int d = side == 0 ? y : side == 1 ? x : N - 1 - x;
                if (d >= depth) continue;
                int c = t.Get(x, y); int steps = depth - d > 2 ? 2 : 1;
                int i = Array.IndexOf(Void, c); if (i >= 0) t.Set(x, y, Void[Math.Max(0, i - steps)]);
            }
        }

        // coping: obsidian blocks lit violet along their front edge (light rising from the rifts)
        static void Cap(Tile t, int id, bool side)
        {
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                int u = side ? y : x, v = side ? x : y;
                int c;
                if (u == 0) c = Void[0];
                else if (v >= 13) c = v == 13 ? Glow[1] : v == 14 ? Void[4] : Void[2];          // the violet-lit front edge
                else
                {
                    int tone = 3; if (v <= 1) tone = 5; else if (v <= 3) tone = 4; else if (v >= 11) tone = 2;
                    if (u == 1) tone++; if (u == N - 1) tone--;
                    if (Hash(x, y, id * 7 + 1) % 31 == 0) tone++;
                    c = Void[Clamp(tone, 1, 6)];
                }
                t.Set(x, y, c);
            }
        }

        // the top of the wall face: violet crystals jutting from the dark rock
        static void Crystals(Tile t, int id)
        {
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) t.Set(x, y, Void[2 + (int)(Hash(x / 4, y / 3, id) % 2) - (Bayer(x, y) < 3 ? 1 : 0)]);
            int n = 2 + (int)(Hash(id, 1, 51) % 2);
            for (int k = 0; k < n; k++)
            {
                int bx = 2 + (int)(Hash(id, k, 52) % 12), hgt = 6 + (int)(Hash(id, k, 53) % 7), wid = 2 + (int)(Hash(id, k, 54) % 2);
                int lean = (int)(Hash(id, k, 55) % 3) - 1;
                for (int j = 0; j < hgt; j++)
                {
                    int y = N - 1 - j; float w = wid * (1f - j / (float)hgt) + 0.6f;
                    int cx = bx + (lean * j) / 4;
                    for (int x = (int)(cx - w); x <= (int)(cx + w); x++)
                    {
                        int c = x < cx ? Glow[3] : x == cx ? Glow[2] : Glow[1];
                        if (j == hgt - 1) c = Glow[4];
                        t.Set(x, y, c);
                    }
                }
            }
        }

        // the wall face: void rock with fissures of light running down it; some hold a shard of crystal or an eye of light
        static void Fissured(Tile t, int id)
        {
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                int tone = 2 + (int)(Hash(x / 5, y / 4, id) % 2);
                if (x == 0 || y % 8 == 0 && Hash(x / 6, y, id) % 2 == 0) tone = 1;
                if (Hash(x, y, id * 3) % 29 == 0) tone++;
                t.Set(x, y, Void[tone]);
            }
            Rift(t, id, 61);
            if (Hash(id, 2, 62) % 4 == 0)
            {
                // an eye of chaos light: an almond of violet, a rose pupil
                for (int y = 5; y < 11; y++) for (int x = 4; x < 12; x++)
                {
                    float dx = (x + 0.5f - 8f) / 4f, dy = (y + 0.5f - 8f) / 2.4f;
                    if (dx * dx + dy * dy < 1f) t.Set(x, y, dx * dx + dy * dy < 0.25f ? Rose[2] : dx * dx + dy * dy < 0.55f ? Glow[3] : Glow[1]);
                }
            }
        }

        // the wall's foot: cracked rock with violet light seeping out along the floor line
        static void Seep(Tile t, int id)
        {
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                int tone = y < 2 ? 4 : 2 + (int)(Hash(x / 4, y / 3, id) % 2);
                int c = Void[tone];
                if (y >= 12) { int g = y - 12; if (Bayer(x, y) < 4 + g * 3) c = Glow[g >= 3 ? 1 : 0]; }
                t.Set(x, y, c);
            }
            Rift(t, id, 71);
        }

        // the drops: void rock fading into the dark, with stars far below
        static void Abyss(Tile t, int id, bool course)
        {
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                int c;
                if (course && y < 4) c = y == 0 ? Glow[1] : y == 1 ? Void[5] : Void[3];
                else
                {
                    int band = (y + (int)(Hash(x / 5, 0, id) % 2)) / 4;
                    c = Void[Clamp(1 + band % 2 - (Bayer(x, y) < 2 ? 1 : 0), 0, 6)];
                    if (Hash(x, y, id * 5 + 1) % 53 == 0) c = Star;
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
                case Role.Floor: Obsidian(t, id, 0); if (Hash(id, 3, 81) % 3 == 0) Rift(t, id, 82, true); break;
                case Role.FloorVar: Obsidian(t, id, 0); ChaosStar(t, id); break;
                case Role.FloorTop: Obsidian(t, id, 0); Shadow(t, 0, 5); break;
                case Role.FloorLeft: Obsidian(t, id, 0); Shadow(t, 1, 4); break;
                case Role.FloorRight: Obsidian(t, id, 0); Shadow(t, 2, 4); break;
                case Role.FloorCorner: Obsidian(t, id, 1); Shadow(t, 0, 4); break;
                case Role.Cap: Cap(t, id, false); break;
                case Role.CapSide: Cap(t, id, true); break;
                case Role.WallTop: Crystals(t, id); break;
                case Role.WallMid: Fissured(t, id); break;
                case Role.WallLow: Seep(t, id); break;
                case Role.PlatTop: Obsidian(t, id, 0); break;
                case Role.PlatTopWall: Abyss(t, id, true); break;
                case Role.PlatMidWall: case Role.Pit: Abyss(t, id, false); break;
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
                if (fade && c != Star)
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
                    if (rim) c = (x + y) % 3 == 0 ? Glow[3] : Glow[1]; // a violet rim where the island meets the void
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
                case "Floor": return Hash(id, 0, 77) % 6 == 0 ? Role.FloorVar : Role.Floor; // a chaos star now and then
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

        // Paints the Chaos tiles over an atlas's tile cells (px: Unity's bottom-up rows). Returns how many cells.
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
