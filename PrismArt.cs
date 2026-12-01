using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.90: the Prism stage's tileset (a spire of crystal, on its host's atlas: the Fire stage's scene), every tile cell
    // by its class: dark faceted glass floors crossed by refracted rays, a prism inlaid now and then; crystal coping with a
    // rainbow edge; crystal clusters in every hue; faceted glass panels whose edges each catch a colour; a glowing spectrum
    // along the walls' foot; and drops into deep space with ribbons of aurora.
    internal static class PrismArt
    {
        #region pure (no Unity objects: tools/ossuary_preview.ps1 -Art PrismArt.cs renders these to PNG)
        internal enum Role { None, Floor, FloorVar, FloorTop, FloorLeft, FloorRight, FloorCorner, Cap, CapSide, WallTop, WallMid, WallLow, PlatTop, PlatTopWall, PlatMidWall, Pit }

        internal static readonly int[] Glass = { 0x0A0A1E, 0x12122E, 0x1C1C40, 0x282854, 0x363670, 0x48488C, 0x6060A8 };
        internal static readonly int[] Spectrum = { 0xFF4A5A, 0xFF9A3A, 0xFFE24A, 0x5AE070, 0x4AC8F0, 0x6A7CFF, 0xC060F0 };
        internal const int White = 0xF4F6FF;

        const int N = 16;
        static uint Hash(int x, int y, int s) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + s * 1442695041); h = (h ^ (h >> 13)) * 1274126177u; return h ^ (h >> 16); } }
        static readonly int[] Bayer4 = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
        static int Bayer(int x, int y) { return Bayer4[(y & 3) * 4 + (x & 3)]; }
        static int Clamp(int v, int lo, int hi) { return v < lo ? lo : v > hi ? hi : v; }
        static int Spec(int i) { i %= Spectrum.Length; if (i < 0) i += Spectrum.Length; return Spectrum[i]; }

        sealed class Tile
        {
            internal readonly int[] C = new int[N * N];
            internal Tile() { for (int i = 0; i < C.Length; i++) C[i] = -1; }
            internal void Set(int x, int y, int c) { if (x >= 0 && y >= 0 && x < N && y < N) C[y * N + x] = c; }
            internal int Get(int x, int y) { return x >= 0 && y >= 0 && x < N && y < N ? C[y * N + x] : -1; }
        }

        // dark glass, faceted into triangles (the cell's diagonal), each facet a shade, a bright edge on the lit facets
        static void Facets(Tile t, int id, int dim)
        {
            bool flip = Hash(id, 1, 5) % 2 == 0;
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                if (x == 0 || y == 0) { t.Set(x, y, Glass[1]); continue; }
                bool upper = flip ? x > y : x + y < N;
                int tone = (upper ? 4 : 2) - dim + (int)(Hash(id, upper ? 1 : 2, 9) % 2);
                bool edge = flip ? x == y : x + y == N - 1;
                t.Set(x, y, edge ? Glass[6] : Glass[Clamp(tone, 1, 6)]);
            }
            // a ray of refracted light crossing the glass, its colours in order
            if (Hash(id, 3, 11) % 3 == 0)
            {
                int y0 = 3 + (int)(Hash(id, 4, 11) % 10), s0 = (int)(Hash(id, 5, 11) % 7);
                for (int x = 1; x < N; x++) { int y = y0 + (x / 4) * (Hash(id, 6, 11) % 2 == 0 ? 1 : -1); t.Set(x, y, Spec(s0 + x / 3)); }
            }
        }

        // a prism inlaid: a white triangle, a beam in, a spectrum fanning out
        static void PrismInlay(Tile t, int id)
        {
            for (int y = 2; y < 13; y++) for (int x = 2; x < 14; x++)
            {
                float yy = y - 3f, half = yy * 0.55f;
                bool tri = yy >= 0 && Math.Abs(x + 0.5f - 8f) <= half && y <= 11;
                bool rim = tri && (Math.Abs(Math.Abs(x + 0.5f - 8f) - half) < 0.8f || y == 11);
                if (rim) t.Set(x, y, White); else if (tri) t.Set(x, y, Glass[5]);
            }
            for (int x = 1; x < 6; x++) t.Set(x, 8, White);                       // the beam in
            for (int k = 0; k < 4; k++) for (int x = 11; x < 16; x++) t.Set(x, 6 + k + (x - 11) / 2 * (k - 1) / 2, Spec(k * 2)); // the spectrum out
        }

        static void Shadow(Tile t, int side, int depth)
        {
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                int d = side == 0 ? y : side == 1 ? x : N - 1 - x;
                if (d >= depth) continue;
                int c = t.Get(x, y); int i = Array.IndexOf(Glass, c); if (i > 0) t.Set(x, y, Glass[Math.Max(0, i - (depth - d > 2 ? 2 : 1))]);
            }
        }

        // coping: dark crystal with a rainbow edge running along its front
        static void Cap(Tile t, int id, bool side)
        {
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                int u = side ? y : x, v = side ? x : y; int c;
                if (u == 0) c = Glass[0];
                else if (v >= 13) c = v == 13 ? Spec(u / 2 + id) : Glass[3];
                else { int tone = 3; if (v <= 1) tone = 5; else if (v <= 3) tone = 4; else if (v >= 11) tone = 2; c = Glass[Clamp(tone, 1, 6)]; }
                t.Set(x, y, c);
            }
        }

        // the top of the wall face: crystal clusters in every hue
        static void Clusters(Tile t, int id)
        {
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) t.Set(x, y, Glass[1 + (int)(Hash(x / 4, y / 3, id) % 2)]);
            int n = 3;
            for (int k = 0; k < n; k++)
            {
                int bx = 2 + (int)(Hash(id, k, 52) % 12), hgt = 5 + (int)(Hash(id, k, 53) % 8), hue = (int)(Hash(id, k, 54) % 7);
                for (int j = 0; j < hgt; j++)
                {
                    int y = N - 1 - j; float w = 2.2f * (1f - j / (float)hgt) + 0.5f;
                    for (int x = (int)(bx - w); x <= (int)(bx + w); x++) t.Set(x, y, j == hgt - 1 ? White : x < bx ? Spec(hue) : Darken(Spec(hue)));
                }
            }
        }
        static int Darken(int v) { return ((((v >> 16) & 255) * 3 / 5) << 16) | ((((v >> 8) & 255) * 3 / 5) << 8) | ((v & 255) * 3 / 5); }

        // the wall face: tall faceted glass panels, each edge catching a different colour
        static void Panels(Tile t, int id)
        {
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                int px = x / 8;
                int tone = 2 + (int)(Hash(id, px, 61) % 3);
                bool edge = x % 8 == 0;
                bool glint = (x + y) % 11 == 0 && Hash(id, px, 63) % 2 == 0;
                t.Set(x, y, edge ? (Hash(id, px, 62) % 2 == 0 ? Spec(px + id) : Glass[6]) : glint ? Glass[6] : Glass[Clamp(tone + (y < 3 ? 1 : 0) - (y > 12 ? 1 : 0), 1, 6)]);
            }
        }

        // the wall's foot: a glowing strip of the spectrum along the floor
        static void Strip(Tile t, int id)
        {
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                int c = y < 10 ? Glass[2 + (y < 2 ? 2 : 0)] : y == 10 ? White : y < 14 ? Spec((x + id * 3) / 2) : Glass[1];
                t.Set(x, y, c);
            }
        }

        // the drops: deep space with ribbons of aurora
        static void Aurora(Tile t, int id, bool course)
        {
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                int c;
                if (course && y < 3) c = y == 0 ? Spec(x / 2 + id) : Glass[3];
                else
                {
                    c = Glass[Clamp(1 - (Bayer(x, y) < 3 ? 1 : 0), 0, 6)];
                    float wave = (float)Math.Sin((x + id * 5) * 0.2f) * 3f + 8f;
                    if (Math.Abs(y - wave) < 1.4f && Bayer(x, y) < 6 && Hash(id, 9, 3) % 2 == 0) c = Spec((x + id * 5) / 5);
                    if (Hash(x, y, id * 5) % 61 == 0) c = White;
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
                case Role.Floor: Facets(t, id, 0); break;
                case Role.FloorVar: Facets(t, id, 0); PrismInlay(t, id); break;
                case Role.FloorTop: Facets(t, id, 0); Shadow(t, 0, 5); break;
                case Role.FloorLeft: Facets(t, id, 0); Shadow(t, 1, 4); break;
                case Role.FloorRight: Facets(t, id, 0); Shadow(t, 2, 4); break;
                case Role.FloorCorner: Facets(t, id, 1); Shadow(t, 0, 4); break;
                case Role.Cap: Cap(t, id, false); break;
                case Role.CapSide: Cap(t, id, true); break;
                case Role.WallTop: Clusters(t, id); break;
                case Role.WallMid: Panels(t, id); break;
                case Role.WallLow: Strip(t, id); break;
                case Role.PlatTop: Facets(t, id, 0); break;
                case Role.PlatTopWall: Aurora(t, id, true); break;
                case Role.PlatMidWall: case Role.Pit: Aurora(t, id, false); break;
                default: return orig;
            }
            uint[] r = new uint[N * N];
            for (int i = 0; i < r.Length; i++)
            {
                uint a = orig[i] >> 24;
                if (a == 0) { r[i] = 0; continue; }
                int c = t.C[i];
                if (c < 0) { r[i] = orig[i]; continue; }
                if (role == Role.PlatTop)
                {
                    int x = i % N, y = i / N; bool rim = false;
                    for (int dy = -1; dy <= 1 && !rim; dy++) for (int dx = -1; dx <= 1 && !rim; dx++) { int xx = x + dx, yy = y + dy; if (xx >= 0 && yy >= 0 && xx < N && yy < N && (orig[yy * N + xx] >> 24) == 0) rim = true; }
                    if (rim) c = Spec(x + y);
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
                case "Floor": return Hash(id, 0, 77) % 6 == 0 ? Role.FloorVar : Role.Floor; // a prism now and then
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
