using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using HarmonyLib;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.70: test key Alt+D, for drawing custom art against the game's real layouts (the Ossuary, EXPANSION_PLAN.md).
    // Writes to BepInEx/hb_dump/<scene>/:
    //   - every loaded tileset: its atlas as a PNG, and a text file listing each tile class (floorTiles, wallTiles,
    //     pitTiles, topWallTiles...) with each tile ID's cell in the atlas (x, y, w, h in pixels from the top left);
    //   - every enemy kind on screen: each body sheet (the palette-indexed texture), its palette, the sheet decoded with
    //     the enemy's own palette row, and its frames (name, rect, pivot).
    // Nothing of the game's is shipped: this is a local reference for drawing.
    internal static class ArtDump
    {
        internal static void Run()
        {
            string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            string dir = Path.Combine(Path.Combine(BepInEx.Paths.BepInExRootPath, "hb_dump"), scene);
            Directory.CreateDirectory(dir);
            int tilesets = 0, sheets = 0;
            try { tilesets = Tilesets(dir); } catch (Exception ex) { Plugin.Log.LogWarning("DUMP tilesets: " + ex); }
            try { sheets = Enemies(dir); } catch (Exception ex) { Plugin.Log.LogWarning("DUMP enemies: " + ex); }
            int bosses = 0;
            try { bosses = Bosses(Path.Combine(Path.Combine(BepInEx.Paths.BepInExRootPath, "hb_dump"), "Bosses")); } catch (Exception ex) { Plugin.Log.LogWarning("DUMP bosses: " + ex); }
            sheets += bosses;
            int prefabs = 0;
            try { prefabs = EnemyPrefabs(Path.Combine(Path.Combine(BepInEx.Paths.BepInExRootPath, "hb_dump"), "Prefabs")); } catch (Exception ex) { Plugin.Log.LogWarning("DUMP prefabs: " + ex); }
            sheets += prefabs;
            string msg = "DUMP " + scene + " (tileset " + Level.tileSetName + "): " + tilesets + " tileset(s), " + sheets + " sheet(s) (" + bosses + " from the Council's prefabs) -> " + dir;
            Plugin.Log.LogInfo(msg);
            try { IntroUI.Show("Art dump", tilesets + " tilesets, " + sheets + " enemy sheets saved", new Color(0.6f, 0.9f, 0.7f), null, 2.5f); } catch (Exception) { }
        }

        static void Png(string path, Color32[] px, int w, int h)
        {
            Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.SetPixels32(px); t.Apply(false);
            File.WriteAllBytes(path, t.EncodeToPNG());
            UnityEngine.Object.Destroy(t);
        }

        static string Safe(string n) { foreach (char c in Path.GetInvalidFileNameChars()) n = n.Replace(c, '_'); return n.Replace(' ', '_'); }

        // ---------- tilesets ----------
        static int Tilesets(string dir)
        {
            IDictionary sets = Traverse.Create(typeof(TileSet)).Field("tileSets").GetValue() as IDictionary;
            if (sets == null) return 0;
            int n = 0;
            foreach (DictionaryEntry kv in sets)
            {
                TileSet ts = kv.Value as TileSet; string name = kv.Key as string;
                if (ts == null || ts.material == null || ts.material.mainTexture == null) continue;
                int w, h;
                Color32[] px = IntroUI.ReadAll(ts.material.mainTexture, out w, out h);
                if (px == null) continue;
                string baseName = Safe("tileset_" + name);
                Png(Path.Combine(dir, baseName + ".png"), px, w, h);
                Traverse tr = Traverse.Create(ts);
                int cols = tr.Field("width").GetValue<int>();
                MethodInfo uv = AccessTools.Method(typeof(TileSet), "GetUVFromTilePosition");
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("tileset " + name + "  atlas " + w + "x" + h + "  columns " + cols + "  tileWidth " + ts.tileWidth + " tileHeight " + ts.tileHeight
                    + "  cellWidth " + tr.Field("cellWidth").GetValue<float>() + " cellHeight " + tr.Field("cellHeight").GetValue<float>()
                    + "  pixelOffset " + tr.Field("pixelOffsetWidth").GetValue<float>() + "," + tr.Field("pixelOffsetHeight").GetValue<float>());
                sb.AppendLine("each id: x,y,w,h in atlas pixels from the TOP LEFT");
                foreach (FieldInfo f in typeof(TileSet).GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
                {
                    List<int> ids = new List<int>();
                    if (f.FieldType == typeof(int[])) { int[] a = f.GetValue(ts) as int[]; if (a != null) ids.AddRange(a); }
                    else if (f.FieldType == typeof(int) && f.Name.EndsWith("Tile")) ids.Add((int)f.GetValue(ts));
                    else continue;
                    if (ids.Count == 0) continue;
                    sb.Append(f.Name + ":");
                    foreach (int id in ids) sb.Append(" " + id + "@" + Cell(ts, uv, cols, id, w, h));
                    sb.AppendLine();
                }
                File.WriteAllText(Path.Combine(dir, baseName + ".txt"), sb.ToString());
                n++;
            }
            return n;
        }

        static string Cell(TileSet ts, MethodInfo uv, int cols, int id, int w, int h)
        {
            if (cols <= 0 || id < 0) return "?";
            try
            {
                Vector2[] c = uv.Invoke(ts, new object[] { new Vector2(id % cols, id / cols) }) as Vector2[];
                if (c == null || c.Length < 4) return "?";
                float minX = Mathf.Min(Mathf.Min(c[0].x, c[1].x), Mathf.Min(c[2].x, c[3].x)), maxX = Mathf.Max(Mathf.Max(c[0].x, c[1].x), Mathf.Max(c[2].x, c[3].x));
                float minY = Mathf.Min(Mathf.Min(c[0].y, c[1].y), Mathf.Min(c[2].y, c[3].y)), maxY = Mathf.Max(Mathf.Max(c[0].y, c[1].y), Mathf.Max(c[2].y, c[3].y));
                int x0 = Mathf.RoundToInt(minX * w), y0 = Mathf.RoundToInt((1f - maxY) * h), x1 = Mathf.RoundToInt(maxX * w), y1 = Mathf.RoundToInt((1f - minY) * h);
                return x0 + "," + y0 + "," + (x1 - x0) + "," + (y1 - y0);
            }
            catch (Exception) { return "?"; }
        }

        // ---------- v2.4.78: the Council's sheets, straight from their prefabs (no need to be in their rooms) ----------
        static int Bosses(string dir)
        {
            Directory.CreateDirectory(dir);
            HashSet<int> doneTex = new HashSet<int>();
            int n = 0;
            foreach (string id in CouncilSpecials.Members)
            {
                GameObject prefab = null;
                try { prefab = ChaosBundle.Get(CouncilSpecials.PrefabPath(id)); } catch (Exception) { prefab = null; }
                if (prefab == null) { Plugin.Log.LogWarning("DUMP: no prefab for " + id); continue; }
                foreach (SpriteRenderer sr in prefab.GetComponentsInChildren<SpriteRenderer>(true))
                    if (DumpPart(dir, id, sr, doneTex, false)) n++;
            }
            return n;
        }

        // ---------- v2.4.83: enemies drawn next, from their prefabs (no need to meet them) ----------
        static readonly string[] PrefabKeys = { "MovingStatue", "SuperMovingStatue", "Lancer", "Coffin", "GhoulLarge", "Cyclops", "Blob", "BlobSpitter" };
        static int EnemyPrefabs(string dir)
        {
            Directory.CreateDirectory(dir);
            IDictionary paths = Traverse.Create(typeof(Enemy)).Field("enemyPrefabPaths").GetValue() as IDictionary;
            if (paths == null) paths = Traverse.Create(typeof(Enemy)).Property("enemyPrefabPaths").GetValue() as IDictionary;
            if (paths == null) { Plugin.Log.LogWarning("DUMP: no enemy prefab paths"); return 0; }
            HashSet<int> doneTex = new HashSet<int>();
            int n = 0;
            foreach (string key in PrefabKeys)
            {
                object path = null;
                foreach (DictionaryEntry kv in paths) if (kv.Key != null && kv.Key.ToString() == key) { path = kv.Value; break; }
                GameObject prefab = null;
                try { if (path != null) prefab = ChaosBundle.Get(path.ToString()); } catch (Exception) { prefab = null; }
                if (prefab == null) { Plugin.Log.LogWarning("DUMP: no prefab for " + key); continue; }
                foreach (SpriteRenderer sr in prefab.GetComponentsInChildren<SpriteRenderer>(true))
                    if (DumpPart(dir, key, sr, doneTex, false)) n++;
            }
            return n;
        }

        // ---------- enemy sheets ----------
        static int Enemies(string dir)
        {
            HashSet<int> doneTex = new HashSet<int>();
            int n = 0;
            foreach (Enemy e in UnityEngine.Object.FindObjectsOfType<Enemy>())
            {
                if (e == null) continue;
                string kind = Safe(e.GetType().Name);
                foreach (SpriteRenderer sr in e.GetComponentsInChildren<SpriteRenderer>(true))
                    if (DumpPart(dir, kind, sr, doneTex, true)) n++;
            }
            return n;
        }

        // One body part's sheet: its index texture, palette, a colour decode, its frames. live = an instance (its own
        // material); otherwise a prefab (its shared material).
        static bool DumpPart(string dir, string kind, SpriteRenderer sr, HashSet<int> doneTex, bool live)
        {
            {
                {
                    if (sr == null || sr.sprite == null || sr.sprite.texture == null) return false;
                    Texture sheet = sr.sprite.texture;
                    if (sheet.name.StartsWith("HB_") || !doneTex.Add(sheet.GetInstanceID())) return false;
                    int sw, shh;
                    Color32[] px = IntroUI.ReadAll(sheet, out sw, out shh);
                    if (px == null) return false;
                    string baseName = Safe(kind + "_" + sheet.name);
                    Png(Path.Combine(dir, baseName + "_index.png"), px, sw, shh);
                    StringBuilder sb = new StringBuilder();
                    sb.AppendLine(kind + " part " + sr.name + "  sheet " + sheet.name + " " + sw + "x" + shh + "  material " + (sr.sharedMaterial != null ? sr.sharedMaterial.name + " / " + sr.sharedMaterial.shader.name : "none"));
                    Material m = sr.sharedMaterial;
                    if (m != null && m.HasProperty("_Palette") && m.GetTexture("_Palette") != null)
                    {
                        int pw, ph;
                        Color32[] pal = IntroUI.ReadAll(m.GetTexture("_Palette"), out pw, out ph);
                        if (pal != null)
                        {
                            Png(Path.Combine(dir, baseName + "_palette.png"), pal, pw, ph);
                            int count = m.HasProperty("_PaletteCount") ? Mathf.Max(1, Mathf.RoundToInt(m.GetFloat("_PaletteCount"))) : 1;
                            int idx = m.HasProperty("_PaletteIndex") ? Mathf.RoundToInt((live ? sr.material : m).GetFloat("_PaletteIndex")) : 0;
                            int row = Mathf.Clamp(Mathf.FloorToInt((idx + 0.5f) / count * ph), 0, ph - 1), slots = Mathf.Max(2, pw / 2);
                            Color32[] col = new Color32[px.Length];
                            for (int i = 0; i < px.Length; i++)
                            {
                                if (px[i].a == 0) continue;
                                int s = Mathf.Min(slots - 1, px[i].r * slots / 256), x = Mathf.Min(pw - 1, s * pw / slots);
                                Color32 c = pal[row * pw + x]; c.a = px[i].a; col[i] = c;
                            }
                            Png(Path.Combine(dir, baseName + "_colour.png"), col, sw, shh);
                            sb.AppendLine("palette " + pw + "x" + ph + "  _PaletteCount " + count + "  _PaletteIndex " + idx + " (decoded with row " + row + " from the bottom)  slots " + slots);
                        }
                    }
                    sb.AppendLine("frames (name: x,y,w,h from the BOTTOM LEFT, pivot px):");
                    foreach (Sprite s in Resources.FindObjectsOfTypeAll<Sprite>())
                        if (s != null && s.texture == sheet)
                        {
                            Rect r = s.rect;
                            sb.AppendLine("  " + s.name + ": " + r.x + "," + r.y + "," + r.width + "," + r.height + "  pivot " + s.pivot.x + "," + s.pivot.y + "  ppu " + s.pixelsPerUnit);
                        }
                    File.WriteAllText(Path.Combine(dir, baseName + ".txt"), sb.ToString());
                    return true;
                }
            }
        }
    }
}
