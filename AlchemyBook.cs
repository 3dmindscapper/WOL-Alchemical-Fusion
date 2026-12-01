using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.39: the Alchemy page in Tomi's and Tomix's books. Neither the game nor LegendAPI draws a page for a new
    // element. With WoL Arcanos installed, Alchemy joins its element array (ElementosNuevos.Todos: Arcanos draws rows,
    // card-view tabs, mini icons and selection from it) and Arcanos' icon, name and tab-colour functions answer for it.
    // v2.4.40: without Arcanos, the mod draws the page itself (AlchemyPage), no other content mod needed.
    // Icons: BepInEx/plugins/<mod>/icons/AlchemyElement_<Use>.png (Use = Color, Tinta, Lista, ListaElegido, Mini) or
    // AlchemyElement.png for all; otherwise the philosopher's stone glyph, drawn in the size and inks of Arcanos' own.
    internal static class AlchemyBook
    {
        static Type elements;
        static MethodInfo icono;
        static readonly string[] Uses = { "Color", "Tinta", "Lista", "ListaElegido", "Mini" };
        static readonly Dictionary<int, Sprite> icons = new Dictionary<int, Sprite>(); // key: use, +100 for necromancy
        static bool building;

        static Type Elements() { if (elements == null) elements = AccessTools.TypeByName("WolArcanos.ElementosNuevos"); return elements; }
        internal static bool ArcanosPresent { get { return Elements() != null; } }
        static bool Is(ElementType el) { return (AlchemyElement.Value.HasValue && el == AlchemyElement.Value.Value) || NecroElement.Is(el); } // v2.4.60: necromancy too

        // Arcanos' element list (ElementosNuevos.Todos). Its book code reads it each time it lays out a page
        // (LibroElementos.Ampliar, AmpliarPestanas...), so Alchemy can join or leave it at any time.
        static FieldInfo TodosField() { Type t = Elements(); return t != null ? AccessTools.Field(t, "<Todos>k__BackingField") : null; }

        internal static bool ArcanosListFound()
        {
            try
            {
                FieldInfo f = TodosField();
                if (f != null && f.GetValue(null) is ElementType[]) return true;
                Plugin.Log.LogWarning("ARCANA Alchemy page: Arcanos' element list not found");
            }
            catch (Exception ex) { Plugin.Log.LogWarning("ARCANA Alchemy page: " + ex.Message); }
            return false;
        }

        // v2.4.51: Alchemy is in Arcanos' list only while its page is open (the first win over the Primordial Alchemist).
        internal static void SetInArcanos(ElementType el, bool on)
        {
            try
            {
                FieldInfo f = TodosField();
                ElementType[] cur = f != null ? f.GetValue(null) as ElementType[] : null;
                if (cur == null) return;
                bool has = Array.IndexOf(cur, el) >= 0;
                if (on == has) return;
                List<ElementType> l = new List<ElementType>(cur);
                if (on) l.Add(el); else l.Remove(el);
                f.SetValue(null, l.ToArray());
            }
            catch (Exception ex) { Plugin.Log.LogWarning("ARCANA Alchemy page: " + ex.Message); }
        }

        // Once patching is allowed: with Arcanos, its icon, name and tab-colour functions answer for Alchemy; without it,
        // the mod draws the page itself (AlchemyPage).
        internal static void Patch(Harmony h)
        {
            if (!AlchemyElement.PageReady) return;
            Type t = Elements();
            if (t == null) { AlchemyPage.Patch(h); return; }
            try
            {
                icono = AccessTools.Method(t, "Icono");
                if (icono != null) h.Patch(icono, prefix: new HarmonyMethod(typeof(AlchemyBook), "IconoPre"));
                foreach (string n in new[] { "Nombre", "NombreVisible" }) { MethodInfo m = AccessTools.Method(t, n); if (m != null) h.Patch(m, prefix: new HarmonyMethod(typeof(AlchemyBook), "NombrePre")); }
                MethodInfo tonos = AccessTools.Method(t, "TonosPestana");
                if (tonos != null) h.Patch(tonos, prefix: new HarmonyMethod(typeof(AlchemyBook), "TonosPre"));
                Plugin.Log.LogInfo("ARCANA Alchemy page ready (through WoL Arcanos' book pages)");
            }
            catch (Exception ex) { Plugin.Log.LogWarning("ARCANA Alchemy page patches: " + ex.Message); }
        }

        static bool IconoPre(ElementType __0, object[] __args, ref Sprite __result)
        {
            if (building || !Is(__0)) return true;
            try
            {
                Sprite s = Icon(__args != null && __args.Length > 1 ? __args[1] : null, NecroElement.Is(__0));
                if (s != null) { __result = s; return false; }
            }
            catch (Exception) { }
            return true;
        }

        static bool NombrePre(ElementType __0, ref string __result)
        {
            if (!Is(__0)) return true;
            __result = NecroElement.Is(__0) ? "Necromancy" : "Alchemy";
            return false;
        }

        static bool TonosPre(ElementType __0, ref Color32[] __result)
        {
            if (!Is(__0)) return true;
            __result = NecroElement.Is(__0) ? new[] { new Color32(220, 212, 196, 255), new Color32(80, 190, 130, 255), new Color32(46, 22, 64, 255) } // bone, green, violet-black
                : new[] { new Color32(240, 220, 160, 255), new Color32(196, 70, 56, 255), new Color32(112, 34, 32, 255) }; // gold, crimson, dark crimson
            return false;
        }

        // The page icon LegendAPI shows (the card view's mini element icon).
        internal static Sprite PageIcon() { return Icon(null, false); }
        internal static Sprite PageIcon(ElementType el) { return Icon(null, NecroElement.Is(el)); }

        static Sprite Icon(object use, bool necro)
        {
            int u = 0;
            try { if (use != null) u = Convert.ToInt32(use); else if (icono != null) use = Enum.ToObject(icono.GetParameters()[1].ParameterType, 0); } catch (Exception) { }
            Sprite s;
            if (icons.TryGetValue(u + (necro ? 100 : 0), out s) && s != null) return s;
            string useName = u >= 0 && u < Uses.Length ? Uses[u] : "Color", png = necro ? "NecroElement" : "AlchemyElement";
            s = IconOverride.Get(png + "_" + useName) ?? IconOverride.Get(png);
            if (s == null && icono != null && use != null)
            {
                // The same use's Prism icon, for its size, pivot and inks; the glyph drawn in them.
                Sprite basis = null;
                building = true;
                try { object prisma = Traverse.Create(Elements()).Property("Prisma").GetValue(); basis = icono.Invoke(null, new[] { prisma, use }) as Sprite; }
                catch (Exception) { }
                finally { building = false; }
                if (basis != null) s = Glyph(basis, u == 0, u == 4, necro);
            }
            if (s != null) icons[u + (necro ? 100 : 0)] = s;
            return s;
        }

        // The philosopher's stone: a circle, a triangle in it, a dot at its heart. Coloured (gold and crimson) for the
        // coloured use; otherwise in the base icon's own ink.
        internal static Sprite Glyph(Sprite basis, bool coloured, bool mini) { return Glyph(basis, coloured, mini, false); }

        // v2.4.60: necro = a skull instead (bone and green when coloured; its eye sockets and nose cut out).
        internal static Sprite Glyph(Sprite basis, bool coloured, bool mini, bool necro)
        {
            try
            {
                Rect r; try { r = basis.textureRect; } catch (Exception) { r = basis.rect; }
                int tw, th;
                Color32[] src = IntroUI.ReadAll(basis.texture, out tw, out th);
                if (src == null) return null;
                int w = Mathf.RoundToInt(r.width), h = Mathf.RoundToInt(r.height), x0 = Mathf.RoundToInt(r.x), y0 = Mathf.RoundToInt(r.y);
                int minX = w, minY = h, maxX = -1, maxY = -1;
                Dictionary<int, int> inks = new Dictionary<int, int>();
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        Color32 c = src[(y0 + y) * tw + (x0 + x)];
                        if (c.a < 128) continue;
                        if (x < minX) minX = x; if (y < minY) minY = y; if (x > maxX) maxX = x; if (y > maxY) maxY = y;
                        int key = (c.r << 16) | (c.g << 8) | c.b; int n; inks.TryGetValue(key, out n); inks[key] = n + 1;
                    }
                if (maxX < minX) return null;
                int ink = 0, best = -1;
                foreach (KeyValuePair<int, int> kv in inks) if (kv.Value > best) { best = kv.Value; ink = kv.Key; }
                Color32 main = coloured ? (necro ? new Color32(226, 218, 200, 255) : new Color32(236, 196, 96, 255)) : new Color32((byte)(ink >> 16), (byte)((ink >> 8) & 255), (byte)(ink & 255), 255);
                Color32 heart = coloured ? (necro ? new Color32(110, 222, 156, 255) : new Color32(200, 56, 48, 255)) : main;
                Color32[] px = new Color32[w * h];
                float cx = (minX + maxX) / 2f, cy = (minY + maxY) / 2f, R = Mathf.Min(maxX - minX, maxY - minY) / 2f;
                if (necro)
                {
                    // a skull: the cranium, the jaw, sockets and nose cut out (green in the coloured one), teeth lines
                    for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                    {
                        float dx = (x - cx) / R, dy = (y - cy) / R; // y grows upward here (texture rows)
                        bool cran = dx * dx / 0.78f + (dy - 0.16f) * (dy - 0.16f) / 0.62f <= 1f;
                        bool jaw = dy < -0.36f && dy > -0.95f && Mathf.Abs(dx) <= 0.52f - (-0.36f - dy) * 0.25f;
                        if (!(cran || jaw)) continue;
                        bool socket = ((dx - 0.32f) * (dx - 0.32f) + (dy - 0.1f) * (dy - 0.1f) <= 0.05f) || ((dx + 0.32f) * (dx + 0.32f) + (dy - 0.1f) * (dy - 0.1f) <= 0.05f);
                        bool nose = dy < -0.08f && dy > -0.3f && Mathf.Abs(dx) <= (dy + 0.3f) * 0.45f;
                        bool teeth = jaw && dy < -0.6f && dy > -0.75f && ((int)Mathf.Floor((dx + 2f) * 6f)) % 2 == 0;
                        if (socket) { if (coloured) px[y * w + x] = heart; continue; }
                        if (nose || teeth) continue;
                        px[y * w + x] = main;
                    }
                    Texture2D tk = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                    tk.SetPixels32(px); tk.Apply(false);
                    Vector2 pv = new Vector2(basis.pivot.x / Mathf.Max(1f, basis.rect.width), basis.pivot.y / Mathf.Max(1f, basis.rect.height));
                    Sprite sk = Sprite.Create(tk, new Rect(0, 0, w, h), pv, basis.pixelsPerUnit);
                    sk.name = "HB_NecroElement";
                    return sk;
                }
                float th1 = Mathf.Max(0.6f, R / 9f);
                // circle
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)); if (Mathf.Abs(d - R) <= th1) px[y * w + x] = main; }
                if (!mini)
                {
                    // triangle (point up), inscribed
                    Vector2[] v = new Vector2[3];
                    for (int i = 0; i < 3; i++) { float a = (90f + i * 120f) * Mathf.Deg2Rad; v[i] = new Vector2(cx + Mathf.Cos(a) * R * 0.86f, cy + Mathf.Sin(a) * R * 0.86f); }
                    for (int i = 0; i < 3; i++) Line(px, w, h, v[i], v[(i + 1) % 3], main, th1 * 0.9f);
                }
                // the heart
                float hr = Mathf.Max(0.8f, R * (mini ? 0.38f : 0.22f));
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= hr * hr) px[y * w + x] = heart;
                Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                t.SetPixels32(px);
                t.Apply(false);
                Vector2 pivot = new Vector2(basis.pivot.x / Mathf.Max(1f, basis.rect.width), basis.pivot.y / Mathf.Max(1f, basis.rect.height));
                Sprite s = Sprite.Create(t, new Rect(0, 0, w, h), pivot, basis.pixelsPerUnit);
                s.name = "HB_AlchemyElement";
                return s;
            }
            catch (Exception ex) { Plugin.Log.LogWarning("ARCANA Alchemy glyph: " + ex.Message); return null; }
        }

        static void Line(Color32[] px, int w, int h, Vector2 a, Vector2 b, Color32 c, float thick)
        {
            float len = Vector2.Distance(a, b);
            int steps = Mathf.Max(2, Mathf.CeilToInt(len * 4f));
            for (int i = 0; i <= steps; i++)
            {
                Vector2 p = Vector2.Lerp(a, b, i / (float)steps);
                int r = Mathf.CeilToInt(thick);
                for (int dy = -r; dy <= r; dy++)
                    for (int dx = -r; dx <= r; dx++)
                    {
                        int x = Mathf.RoundToInt(p.x) + dx, y = Mathf.RoundToInt(p.y) + dy;
                        if (x < 0 || y < 0 || x >= w || y >= h) continue;
                        if ((x - p.x) * (x - p.x) + (y - p.y) * (y - p.y) <= thick * thick + 0.25f) px[y * w + x] = c;
                    }
            }
        }
    }

    // v2.4.51: before the book lists arcana by element (its pages, its card view), the Alchemy arcana are filed under
    // Alchemy once its page is open, under Chaos before (AlchemyElement.Refile).
    [HarmonyPatch]
    static class AlchemyRefilePatch
    {
        static IEnumerable<MethodBase> TargetMethods()
        {
            foreach (string n in new[] { "LoadEleSkillDict", "LoadInfoSkills" })
            {
                MethodInfo m = AccessTools.Method(typeof(SpellBookUI), n);
                if (m != null) yield return m;
            }
        }

        [HarmonyPriority(Priority.First)]
        static void Prefix() { AlchemyElement.Refile(); }
    }

    // v2.4.40: the Alchemy page drawn by the mod (no other content mod needed), doing for Alchemy what Arcanos does for
    // its own elements:
    //   - the element page: the Chaos row cloned as "Alchemy" (icon, selected icon, name, counter, new marker), the seven
    //     rows spaced evenly within the span the six had, registered in the page's dictionaries; selection cycles seven;
    //   - the card view: the Chaos tab, selected tab and new marker cloned one step past the last, registered likewise;
    //   - LegendAPI already files Alchemy's cards in the book, counts its new cards and draws its mini icon.
    // The game rebuilds those dictionaries in its Init methods, so the entries are added after each (the clones are made
    // once and found again). The card view's tab refresh is replaced by one that skips a tab without a new-marker instead
    // of throwing (an unknown element left the book stuck in 2.4.36).
    internal static class AlchemyPage
    {
        static readonly ElementType[] Vanilla = { ElementType.Fire, ElementType.Air, ElementType.Earth, ElementType.Lightning, ElementType.Water, ElementType.Chaos };
        static readonly HashSet<string> logged = new HashSet<string>();

        internal static void Patch(Harmony h)
        {
            try
            {
                Type page = typeof(SBElementPageUI), info = typeof(SBCardInfoPageUI);
                h.Patch(AccessTools.Method(page, "InitElementIcons"), postfix: new HarmonyMethod(typeof(AlchemyPage), "PageIcons"));
                h.Patch(AccessTools.Method(page, "InitElementTxt"), postfix: new HarmonyMethod(typeof(AlchemyPage), "PageTexts"));
                h.Patch(AccessTools.Method(page, "SetElementEntries"), postfix: new HarmonyMethod(typeof(AlchemyPage), "PageName"));
                h.Patch(AccessTools.Method(page, "HandleElementSelection"), prefix: new HarmonyMethod(typeof(AlchemyPage), "Select"));
                h.Patch(AccessTools.Method(info, "InitElementalTabs"), postfix: new HarmonyMethod(typeof(AlchemyPage), "Tabs"));
                h.Patch(AccessTools.Method(info, "UpdateTabs"), prefix: new HarmonyMethod(typeof(AlchemyPage), "UpdateTabs"));
                MethodInfo mini = AccessTools.Method(info, "InitMiniElementIndicator");
                if (mini != null) h.Patch(mini, postfix: new HarmonyMethod(AccessTools.Method(typeof(AlchemyPage), "Mini")) { priority = Priority.Last });
                Plugin.Log.LogInfo("ARCANA Alchemy page ready (drawn by the mod)");
            }
            catch (Exception ex) { Plugin.Log.LogWarning("ARCANA Alchemy page patches: " + ex.Message); }
        }

        // v2.4.60: the extra pages in book order, each once open: Alchemy (the Primordial Alchemist beaten), then
        // Necromancy (the Necromancer beaten). Each gets a row on the element page and a tab in the card view.
        static List<ElementType> Extras()
        {
            List<ElementType> l = new List<ElementType>();
            if (AlchemyElement.Value.HasValue && AlchemyElement.PageReady && AlchemyElement.Open) l.Add(AlchemyElement.Value.Value);
            if (NecroElement.Open) l.Add(NecroElement.Value.Value);
            return l;
        }
        static bool On { get { return Extras().Count > 0; } }
        static bool IsNecro(ElementType el) { return NecroElement.Is(el); }
        static string Png(ElementType el) { return IsNecro(el) ? "NecroElement" : "AlchemyElement"; }
        static string Label(ElementType el) { return IsNecro(el) ? "Necromancy" : "Alchemy"; }

        // ---------- the element page ----------
        static readonly Dictionary<int, Vector3[]> spans = new Dictionary<int, Vector3[]>(); // the six vanilla rows' first and last spots, per page

        // Every open extra page's row (cloned from Chaos the first time), and all rows spaced evenly within the span the
        // six vanilla rows had.
        static void Layout(SBElementPageUI page, List<ElementType> ex)
        {
            Transform eleTrans = Traverse.Create(page).Field("eleTrans").GetValue<Transform>();
            if (eleTrans == null) return;
            List<Transform> rows = Siblings(eleTrans);
            if (rows.Count < 2) { Plugin.Log.LogWarning("ARCANA extra pages: the rows weren't found"); return; }
            Vector3[] span;
            int id = eleTrans.GetInstanceID();
            if (!spans.TryGetValue(id, out span)) { span = new[] { rows[0].localPosition, rows[rows.Count - 1].localPosition }; spans[id] = span; }
            int n = rows.Count + ex.Count;
            Vector3 step = (span[1] - span[0]) / Mathf.Max(1, n - 1);
            for (int i = 0; i < rows.Count; i++) rows[i].localPosition = span[0] + step * i;
            for (int k = 0; k < ex.Count; k++) { Transform r = Row(eleTrans, ex[k]); if (r != null) r.localPosition = span[0] + step * (rows.Count + k); }
        }

        static Transform Row(Transform eleTrans, ElementType el)
        {
            Transform row = eleTrans.Find(el.ToString());
            if (row != null) return row;
            Transform chaos = eleTrans.Find(ElementType.Chaos.ToString());
            if (chaos == null) return null;
            row = UnityEngine.Object.Instantiate(chaos.gameObject, eleTrans).transform;
            row.name = el.ToString();
            row.localScale = chaos.localScale;
            Restyle(Child(row, "ElementIcon"), Png(el) + "_Tinta", false, IsNecro(el));
            Restyle(Child(row, "ElementSelIcon"), Png(el) + "_Color", true, IsNecro(el));
            Unlocalise(Child(row, "ElementText"));
            if (logged.Add("row" + el)) { Plugin.Log.LogInfo("ARCANA " + Label(el) + " row added"); Describe("row", row); }
            return row;
        }

        static Transform RowOf(SBElementPageUI page, ElementType el)
        {
            Transform eleTrans = Traverse.Create(page).Field("eleTrans").GetValue<Transform>();
            return eleTrans != null ? eleTrans.Find(el.ToString()) : null;
        }

        static void PageIcons(SBElementPageUI __instance)
        {
            if (!On || __instance == null) return;
            try
            {
                List<ElementType> ex = Extras();
                Layout(__instance, ex);
                Traverse t = Traverse.Create(__instance);
                foreach (ElementType el in ex)
                {
                    Transform row = RowOf(__instance, el);
                    if (row == null) continue;
                    Put(t.Field("eleIconDict").GetValue<Dictionary<ElementType, GameObject>>(), el, Child(row, "ElementIcon"));
                    Put(t.Field("eleIconSelDict").GetValue<Dictionary<ElementType, GameObject>>(), el, Child(row, "ElementSelIcon"));
                }
            }
            catch (Exception ex) { Plugin.Log.LogWarning("ARCANA extra page icons: " + ex.Message); }
        }

        static void PageTexts(SBElementPageUI __instance)
        {
            if (!On || __instance == null) return;
            try
            {
                List<ElementType> ex = Extras();
                Layout(__instance, ex);
                Traverse t = Traverse.Create(__instance);
                Dictionary<ElementType, UnityEngine.UI.Text> texts = t.Field("eleTextDict").GetValue<Dictionary<ElementType, UnityEngine.UI.Text>>();
                Dictionary<ElementType, UnityEngine.UI.Text> counts = t.Field("eleCounterDict").GetValue<Dictionary<ElementType, UnityEngine.UI.Text>>();
                Dictionary<ElementType, UnityEngine.UI.Image> news = t.Field("eleNewDict").GetValue<Dictionary<ElementType, UnityEngine.UI.Image>>();
                if (texts == null || counts == null || news == null) return;
                foreach (ElementType el in ex)
                {
                    Transform row = RowOf(__instance, el);
                    if (row == null) continue;
                    UnityEngine.UI.Text name = Comp<UnityEngine.UI.Text>(Child(row, "ElementText")), count = Comp<UnityEngine.UI.Text>(Child(row, "ElementCounter"));
                    UnityEngine.UI.Image fresh = Comp<UnityEngine.UI.Image>(Child(row, "NewMarker"));
                    // the counter and new marker go in only as a pair with the name: the game's loops index all three by one key
                    if (name == null || count == null || fresh == null) { Plugin.Log.LogWarning("ARCANA " + Label(el) + " row: its text parts weren't found"); continue; }
                    texts[el] = name; counts[el] = count; news[el] = fresh;
                }
                SetNames(texts);
            }
            catch (Exception ex) { Plugin.Log.LogWarning("ARCANA extra page texts: " + ex.Message); }
        }

        static void PageName(SBElementPageUI __instance)
        {
            if (!On || __instance == null) return;
            try { SetNames(Traverse.Create(__instance).Field("eleTextDict").GetValue<Dictionary<ElementType, UnityEngine.UI.Text>>()); }
            catch (Exception) { }
        }

        static void SetNames(Dictionary<ElementType, UnityEngine.UI.Text> texts)
        {
            if (texts == null) return;
            UnityEngine.UI.Text chaos;
            texts.TryGetValue(ElementType.Chaos, out chaos);
            bool upper = chaos != null && !string.IsNullOrEmpty(chaos.text) && chaos.text == chaos.text.ToUpperInvariant();
            foreach (ElementType el in Extras())
            {
                UnityEngine.UI.Text mine;
                if (!texts.TryGetValue(el, out mine) || mine == null) continue;
                string want = upper ? Label(el).ToUpperInvariant() : Label(el);
                if (mine.text != want) mine.text = want;
            }
        }

        // Up / down through the six rows and the open extra pages, as the game does for six.
        static bool Select(SBElementPageUI __instance, ChaosInputDevice __0)
        {
            if (!On || __instance == null || __0 == null) return true;
            try
            {
                Traverse t = Traverse.Create(__instance);
                Dictionary<ElementType, GameObject> sel = t.Field("eleIconSelDict").GetValue<Dictionary<ElementType, GameObject>>();
                List<ElementType> ex = Extras();
                ex.RemoveAll(e => sel == null || !sel.ContainsKey(e));
                if (ex.Count == 0) return true;
                InputDirection dir = Globals.GetInputDirection(__0.GetMoveVector());
                if (!__instance.PreHandleSelection(dir)) return false;
                int count = Vanilla.Length + ex.Count, index = t.Field("currentElementIndex").GetValue<int>();
                if (dir == InputDirection.Up) index = (index + count - 1) % count;
                else if (dir == InputDirection.Down) index = (index + 1) % count;
                else return false;
                ElementType el = index < Vanilla.Length ? Globals.IntToElement(index) : ex[index - Vanilla.Length];
                t.Field("currentElementIndex").SetValue(index);
                t.Field("currentElement").SetValue(el);
                SpellBookUI book = t.Field("spellBookUI").GetValue<SpellBookUI>();
                if (book != null) Traverse.Create(book).Field("currentElement").SetValue(el);
                t.Method("SetElementEntries").GetValue();
                __instance.PostHandleSelection();
                return false;
            }
            catch (Exception) { return true; }
        }

        // ---------- the card view ----------
        static void Tabs(SBCardInfoPageUI __instance)
        {
            if (!On || __instance == null) return;
            try
            {
                Traverse t = Traverse.Create(__instance);
                Dictionary<ElementType, GameObject> tabs = t.Field("eleTabDict").GetValue<Dictionary<ElementType, GameObject>>();
                Dictionary<ElementType, GameObject> sels = t.Field("eleTabSelDict").GetValue<Dictionary<ElementType, GameObject>>();
                Dictionary<ElementType, UnityEngine.UI.Image> news = t.Field("eleNewTabDict").GetValue<Dictionary<ElementType, UnityEngine.UI.Image>>();
                List<ElementType> ex = Extras();
                for (int k = 0; k < ex.Count; k++)
                {
                    ElementType el = ex[k];
                    GameObject tab = Tab(t.Field("eleTabs").GetValue<Transform>(), el, k, Png(el) + "_Lista", false);
                    GameObject sel = Tab(t.Field("eleSelTabs").GetValue<Transform>(), el, k, Png(el) + "_ListaElegido", true);
                    GameObject mark = Tab(t.Field("eleNewTabMarkers").GetValue<Transform>(), el, k, null, false);
                    UnityEngine.UI.Image fresh = Comp<UnityEngine.UI.Image>(mark);
                    if (tab != null && tabs != null) tabs[el] = tab;
                    if (sel != null && sels != null) sels[el] = sel;
                    if (fresh != null && news != null) news[el] = fresh;
                    if (logged.Add("tab" + el)) { Plugin.Log.LogInfo("ARCANA " + Label(el) + " tabs added (" + (tab != null) + "/" + (sel != null) + "/" + (fresh != null) + ")"); Describe("tab", tab != null ? tab.transform : null); }
                }
            }
            catch (Exception ex) { Plugin.Log.LogWarning("ARCANA extra page tabs: " + ex.Message); }
        }

        // The k-th extra tab: cloned from Chaos, k + 1 steps past the last vanilla tab.
        static GameObject Tab(Transform parent, ElementType el, int k, string icon, bool selected)
        {
            if (parent == null) return null;
            List<Transform> tabs = Siblings(parent);
            Transform tab = parent.Find(el.ToString());
            if (tab == null)
            {
                Transform chaos = parent.Find(ElementType.Chaos.ToString());
                if (chaos == null) return null;
                tab = UnityEngine.Object.Instantiate(chaos.gameObject, parent).transform;
                tab.name = el.ToString();
                tab.localScale = chaos.localScale;
                if (icon != null) Restyle(tab.gameObject, icon, selected, IsNecro(el));
            }
            if (tabs.Count >= 2) tab.localPosition = tabs[tabs.Count - 1].localPosition + (tabs[tabs.Count - 1].localPosition - tabs[tabs.Count - 2].localPosition) * (k + 1);
            return tab.gameObject;
        }

        // The game's tab refresh, skipping a tab whose new-marker is missing instead of throwing.
        static bool UpdateTabs(SBCardInfoPageUI __instance, ElementType __0, SpellBookUI.SkillEquipType __1)
        {
            if (!On || __instance == null) return true;
            try
            {
                Traverse t = Traverse.Create(__instance);
                Dictionary<ElementType, GameObject> sels = t.Field("eleTabSelDict").GetValue<Dictionary<ElementType, GameObject>>();
                Dictionary<ElementType, UnityEngine.UI.Image> news = t.Field("eleNewTabDict").GetValue<Dictionary<ElementType, UnityEngine.UI.Image>>();
                if (sels == null) return true;
                NewSpellHandler handler = Player.NewSpellManager;
                foreach (KeyValuePair<ElementType, GameObject> kv in sels)
                {
                    if (kv.Value != null) kv.Value.SetActive(kv.Key == __0);
                    UnityEngine.UI.Image fresh;
                    if (news == null || !news.TryGetValue(kv.Key, out fresh) || fresh == null) continue;
                    int n = 0;
                    try { n = handler != null ? handler.GetUnlockCount(__1, kv.Key) : 0; } catch (Exception) { }
                    fresh.enabled = n > 0;
                }
                return false;
            }
            catch (Exception) { return true; }
        }

        // The small element icon on each extra page's cards (LegendAPI adds it): its glyph in the Chaos one's size.
        static void Mini(SBCardInfoPageUI __instance)
        {
            if (!On || __instance == null) return;
            try
            {
                Dictionary<ElementType, GameObject> minis = Traverse.Create(__instance).Field("miniEleIconDict").GetValue<Dictionary<ElementType, GameObject>>();
                GameObject chaos;
                if (minis == null || !minis.TryGetValue(ElementType.Chaos, out chaos) || chaos == null) return;
                UnityEngine.UI.Image basis = Comp<UnityEngine.UI.Image>(chaos);
                foreach (ElementType el in Extras())
                {
                    GameObject mine;
                    if (!minis.TryGetValue(el, out mine) || mine == null) continue;
                    UnityEngine.UI.Image img = Comp<UnityEngine.UI.Image>(mine);
                    if (img == null) continue;
                    Sprite s = IconOverride.Get(Png(el) + "_Mini");
                    if (s == null && basis != null && basis.sprite != null) s = AlchemyBook.Glyph(basis.sprite, true, true, IsNecro(el));
                    if (s != null) img.sprite = s;
                }
            }
            catch (Exception ex) { Plugin.Log.LogWarning("ARCANA extra page mini icons: " + ex.Message); }
        }

        // ---------- helpers ----------
        // The six vanilla children of a row or tab parent, in order along the axis they're laid out on.
        static List<Transform> Siblings(Transform parent)
        {
            List<Transform> list = new List<Transform>();
            foreach (ElementType e in Vanilla) { Transform c = parent.Find(e.ToString()); if (c != null) list.Add(c); }
            if (list.Count < 2) return list;
            float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
            foreach (Transform c in list) { Vector3 v = c.localPosition; minX = Mathf.Min(minX, v.x); maxX = Mathf.Max(maxX, v.x); minY = Mathf.Min(minY, v.y); maxY = Mathf.Max(maxY, v.y); }
            if (maxY - minY >= maxX - minX) list.Sort((a, b) => b.localPosition.y.CompareTo(a.localPosition.y)); // top to bottom
            else list.Sort((a, b) => a.localPosition.x.CompareTo(b.localPosition.x));                         // left to right
            return list;
        }

        static GameObject Child(Transform row, string name) { Transform c = row != null ? row.Find(name) : null; return c != null ? c.gameObject : null; }
        static T Comp<T>(GameObject go) where T : Component { if (go == null) return null; T c = go.GetComponent<T>(); return c != null ? c : go.GetComponentInChildren<T>(true); }
        static void Put(Dictionary<ElementType, GameObject> d, ElementType el, GameObject go) { if (d != null && go != null) d[el] = go; }

        // A cloned Chaos icon becomes Alchemy's: your PNG if there is one, else the philosopher's stone drawn in the
        // icon's own size and ink. A tab with more than one image keeps its frame (the smallest image is the icon); a
        // lone tab image is recoloured white and crimson instead (Rubedo), keeping its shape.
        static void Restyle(GameObject go, string png, bool coloured) { Restyle(go, png, coloured, false); }
        static void Restyle(GameObject go, string png, bool coloured, bool necro)
        {
            if (go == null) return;
            List<UnityEngine.UI.Image> imgs = new List<UnityEngine.UI.Image>(go.GetComponentsInChildren<UnityEngine.UI.Image>(true));
            imgs.RemoveAll(i => i == null || i.sprite == null);
            if (imgs.Count == 0) return;
            imgs.Sort((a, b) => (a.sprite.rect.width * a.sprite.rect.height).CompareTo(b.sprite.rect.width * b.sprite.rect.height));
            UnityEngine.UI.Image icon = imgs[0];
            Sprite s = IconOverride.Get(png) ?? IconOverride.Get(necro ? "NecroElement" : "AlchemyElement");
            bool lone = imgs.Count == 1 && png != null && png.Contains("Element_Lista");
            if (s == null && lone) s = necro ? RecolorEngine.DualTwin(icon.sprite, "Necro", "Rot") : RecolorEngine.DualTwin(icon.sprite, "Pure", "Rubedo");
            if (s == null) s = AlchemyBook.Glyph(icon.sprite, coloured, false, necro);
            if (s != null) icon.sprite = s;
        }

        // A cloned label must not be reset to "Chaos" by a localisation component.
        static void Unlocalise(GameObject go)
        {
            if (go == null) return;
            foreach (MonoBehaviour mb in go.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb == null || mb is UnityEngine.UI.Graphic || mb is UnityEngine.UI.BaseMeshEffect) continue;
                string n = mb.GetType().Name;
                if (n.IndexOf("Locali", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("Translat", StringComparison.OrdinalIgnoreCase) >= 0) UnityEngine.Object.Destroy(mb);
            }
        }

        // Test mode: what the cloned row or tab is made of, in case its layout needs adjusting.
        static void Describe(string what, Transform root)
        {
            if (root == null || !Plugin.TestMode) return;
            try
            {
                System.Text.StringBuilder sb = new System.Text.StringBuilder("ARCANA Alchemy " + what + " parts:");
                foreach (Transform c in root.GetComponentsInChildren<Transform>(true))
                {
                    UnityEngine.UI.Image img = c.GetComponent<UnityEngine.UI.Image>();
                    sb.Append(" [" + c.name + " @" + c.localPosition.x.ToString("0") + "," + c.localPosition.y.ToString("0"));
                    if (img != null && img.sprite != null) sb.Append(" " + img.sprite.name + " " + img.sprite.rect.width.ToString("0") + "x" + img.sprite.rect.height.ToString("0"));
                    sb.Append("]");
                }
                Plugin.Log.LogMessage(sb.ToString());
            }
            catch (Exception) { }
        }
    }
}
namespace WolHybridBosses
{
    // v2.4.65: the spellbook got stuck on opening (the user's Hub, 2.4.63): SpellBookUI.SetEquipSlots files your first slots
    // by their arcana's flags (isBasic, isDash, isSignature, else standard), and SBPlayerPageUI.Load then reads all four
    // types. When no slot qualified for one (two basics, a non-signature arcana in the signature slot...), Load threw a
    // KeyNotFoundException every time the book opened. Any missing type now gets the free slot it normally has.
    [HarmonyLib.HarmonyPatch(typeof(SBPlayerPageUI), "Load")]
    static class BookSlotGuard
    {
        static bool logged;
        // v2.4.66: Load reads each type's slot and the arcana in it, then your input device's prompts. When a slot is
        // empty or a type has none, Load is done here instead, skipping what's missing (the 2.4.65 fill-in still pointed
        // at an empty slot, and Load threw on it).
        static bool Prefix(SBPlayerPageUI __instance, Player __0, System.Collections.Generic.Dictionary<SpellBookUI.SkillEquipType, int> __1)
        {
            if (__instance == null || __0 == null || __1 == null) return true;
            try
            {
                Player.SkillState[] a = __0.assignedSkills;
                bool ok = a != null && __0.inputDevice != null;
                for (int t = 0; t < 4 && ok; t++)
                {
                    int slot;
                    if (!__1.TryGetValue((SpellBookUI.SkillEquipType)t, out slot) || slot < 0 || slot >= a.Length || a[slot] == null) ok = false;
                }
                if (ok) return true;
                if (!logged) { logged = true; Plugin.Log.LogWarning("BOOK your loadout has a gap the book can't show; it opens anyway. " + Describe(__0, __1)); }
                UnityEngine.UI.Image[] icons = HarmonyLib.Traverse.Create(__instance).Field("spellIconArray").GetValue() as UnityEngine.UI.Image[];
                for (int t = 0; t < 4; t++)
                {
                    int slot;
                    if (icons == null || t >= icons.Length || icons[t] == null || a == null) continue;
                    if (__1.TryGetValue((SpellBookUI.SkillEquipType)t, out slot) && slot >= 0 && slot < a.Length && a[slot] != null) icons[t].sprite = IconManager.GetSkillIcon(a[slot].skillID);
                }
                if (__0.inputDevice != null)
                {
                    UnityEngine.UI.Image sel = HarmonyLib.Traverse.Create(__instance).Field("selectPrompt").GetValue() as UnityEngine.UI.Image;
                    UnityEngine.UI.Image can = HarmonyLib.Traverse.Create(__instance).Field("cancelPrompt").GetValue() as UnityEngine.UI.Image;
                    if (sel != null) sel.sprite = GameUI.GetInputSprite(__0.inputDevice.inputScheme, "Confirm");
                    if (can != null) can.sprite = GameUI.GetInputSprite(__0.inputDevice.inputScheme, "Cancel");
                }
                return false;
            }
            catch (System.Exception ex) { Plugin.Log.LogWarning("BOOK guard: " + ex.Message); return true; }
        }

        internal static string Describe(Player p, System.Collections.Generic.Dictionary<SpellBookUI.SkillEquipType, int> slots)
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder("Player " + p.name + " (id " + p.playerID + ", input " + (p.inputDevice != null ? "yes" : "NONE") + "); slots:");
            if (p.assignedSkills == null) sb.Append(" none");
            else for (int s = 0; s < p.assignedSkills.Length; s++)
                {
                    Player.SkillState st = p.assignedSkills[s];
                    sb.Append(" [" + s + " " + (st == null ? "EMPTY" : st.skillID + (st.isBasic ? " basic" : "") + (st.isDash ? " dash" : "") + (st.isSignature ? " signature" : "")) + "]");
                }
            if (slots != null) { sb.Append("; types:"); foreach (System.Collections.Generic.KeyValuePair<SpellBookUI.SkillEquipType, int> kv in slots) sb.Append(" " + kv.Key + "=" + kv.Value); }
            return sb.ToString();
        }
    }
}

namespace WolHybridBosses
{
    // v2.4.65: the same gap in the book's type -> arcana table (read when you move between slots): filled to match.
    [HarmonyLib.HarmonyPatch(typeof(SpellBookUI), "SetEquipSlots")]
    static class BookSlotTypeGuard
    {
        static bool logged;
        static void Postfix(SpellBookUI __instance)
        {
            try
            {
                object sb = HarmonyLib.Traverse.Create(__instance).Field("sbRef").GetValue();
                Player p = HarmonyLib.Traverse.Create(__instance).Field("player").GetValue() as Player;
                if (sb == null || p == null || p.assignedSkills == null) return;
                System.Collections.Generic.Dictionary<SpellBookUI.SkillEquipType, int> slots = HarmonyLib.Traverse.Create(sb).Field("playerSkillSlots").GetValue() as System.Collections.Generic.Dictionary<SpellBookUI.SkillEquipType, int>;
                System.Collections.IDictionary types = HarmonyLib.Traverse.Create(sb).Field("plTypeSkillDict").GetValue() as System.Collections.IDictionary;
                if (slots == null) return;
                for (int t = 0; t < 4; t++)
                {
                    SpellBookUI.SkillEquipType k = (SpellBookUI.SkillEquipType)t;
                    if (slots.ContainsKey(k)) continue;
                    // a type with no arcana: point it at a filled slot nothing else uses, if there is one
                    for (int s = 0; s < p.assignedSkills.Length && s < 6; s++)
                        if (p.assignedSkills[s] != null && !slots.ContainsValue(s)) { slots[k] = s; if (types != null && !types.Contains(k)) types[k] = p.assignedSkills[s]; break; }
                    if (!logged) { logged = true; Plugin.Log.LogWarning("BOOK no " + k + " arcana in your first slots. " + BookSlotGuard.Describe(p, slots)); }
                }
            }
            catch (System.Exception) { }
        }
    }
}

namespace WolHybridBosses
{
    // v2.4.67: the element page scrolls. With WoL Arcanos' Prism and Radiance plus Alchemy and Necromancy there are ten
    // rows, and the page only fits nine (Necromancy sat below the page, selectable but unseen). The rows keep the spots
    // they were laid out on; the page shows nine of them at a time and slides as the selection moves past either end.
    // Small arrows show there's more above or below.
    [HarmonyLib.HarmonyPatch(typeof(SBElementPageUI), "SetElementEntries")]
    static class BookScroll
    {
        const int Cap = 9;
        static readonly System.Collections.Generic.Dictionary<int, UnityEngine.Vector3> home = new System.Collections.Generic.Dictionary<int, UnityEngine.Vector3>(); // each row's laid-out spot
        static readonly System.Collections.Generic.Dictionary<int, int> tops = new System.Collections.Generic.Dictionary<int, int>(); // per page: the first row shown
        static readonly System.Collections.Generic.Dictionary<int, UnityEngine.UI.Text[]> arrows = new System.Collections.Generic.Dictionary<int, UnityEngine.UI.Text[]>();

        static void Postfix(SBElementPageUI __instance)
        {
            if (__instance == null) return;
            try
            {
                HarmonyLib.Traverse t = HarmonyLib.Traverse.Create(__instance);
                UnityEngine.Transform eleTrans = t.Field("eleTrans").GetValue<UnityEngine.Transform>();
                System.Collections.Generic.Dictionary<ElementType, UnityEngine.UI.Text> texts = t.Field("eleTextDict").GetValue<System.Collections.Generic.Dictionary<ElementType, UnityEngine.UI.Text>>();
                if (eleTrans == null || texts == null) return;
                // the rows (direct children of the row container), each with its element, in laid-out order (top first)
                System.Collections.Generic.List<UnityEngine.Transform> rows = new System.Collections.Generic.List<UnityEngine.Transform>();
                System.Collections.Generic.Dictionary<ElementType, UnityEngine.Transform> rowOf = new System.Collections.Generic.Dictionary<ElementType, UnityEngine.Transform>();
                foreach (System.Collections.Generic.KeyValuePair<ElementType, UnityEngine.UI.Text> kv in texts)
                {
                    if (kv.Value == null) continue;
                    UnityEngine.Transform r = kv.Value.transform;
                    while (r != null && r.parent != eleTrans) r = r.parent;
                    if (r == null) continue;
                    if (!home.ContainsKey(r.GetInstanceID())) home[r.GetInstanceID()] = r.localPosition;
                    if (!rows.Contains(r)) rows.Add(r);
                    rowOf[kv.Key] = r;
                }
                rows.Sort((a, b) => home[b.GetInstanceID()].y.CompareTo(home[a.GetInstanceID()].y));
                int page = __instance.GetInstanceID(), n = rows.Count;
                if (n <= Cap)
                {
                    foreach (UnityEngine.Transform r in rows) { r.localPosition = home[r.GetInstanceID()]; if (!r.gameObject.activeSelf) r.gameObject.SetActive(true); }
                    Arrows(page, eleTrans, rows, false, false);
                    return;
                }
                ElementType cur = t.Field("currentElement").GetValue<ElementType>();
                UnityEngine.Transform sel;
                int k = rowOf.TryGetValue(cur, out sel) ? rows.IndexOf(sel) : 0;
                int top; if (!tops.TryGetValue(page, out top)) top = 0;
                if (k < top) top = k;
                if (k >= top + Cap) top = k - Cap + 1;
                top = UnityEngine.Mathf.Clamp(top, 0, n - Cap);
                tops[page] = top;
                for (int i = 0; i < n; i++)
                {
                    int slot = i - top;
                    bool shown = slot >= 0 && slot < Cap;
                    if (shown) rows[i].localPosition = home[rows[slot].GetInstanceID()];
                    if (rows[i].gameObject.activeSelf != shown) rows[i].gameObject.SetActive(shown);
                }
                Arrows(page, eleTrans, rows, top > 0, top + Cap < n);
            }
            catch (System.Exception ex) { if (!warned) { warned = true; Plugin.Log.LogWarning("BOOK scroll: " + ex.Message); } }
        }
        static bool warned;

        // Two small arrows (copies of a row's counter text) beside the top and bottom rows shown.
        static void Arrows(int page, UnityEngine.Transform eleTrans, System.Collections.Generic.List<UnityEngine.Transform> rows, bool up, bool down)
        {
            UnityEngine.UI.Text[] a;
            if (!arrows.TryGetValue(page, out a) || a == null || a[0] == null || a[1] == null)
            {
                if (!up && !down) return;
                UnityEngine.UI.Text basis = null;
                foreach (UnityEngine.Transform r in rows) { UnityEngine.Transform c = r.Find("ElementCounter"); if (c != null) { basis = c.GetComponent<UnityEngine.UI.Text>(); if (basis != null) break; } }
                if (basis == null) return;
                a = new UnityEngine.UI.Text[2];
                for (int i = 0; i < 2; i++)
                {
                    UnityEngine.GameObject go = UnityEngine.Object.Instantiate(basis.gameObject, eleTrans);
                    go.name = i == 0 ? "HB_ScrollUp" : "HB_ScrollDown";
                    foreach (UnityEngine.MonoBehaviour mb in go.GetComponents<UnityEngine.MonoBehaviour>()) if (!(mb is UnityEngine.UI.Graphic) && !(mb is UnityEngine.UI.BaseMeshEffect)) UnityEngine.Object.Destroy(mb);
                    a[i] = go.GetComponent<UnityEngine.UI.Text>();
                    a[i].text = i == 0 ? "^" : "v";
                    a[i].alignment = UnityEngine.TextAnchor.MiddleCenter;
                }
                arrows[page] = a;
            }
            int cap = UnityEngine.Mathf.Min(Cap, rows.Count);
            UnityEngine.Vector3 first = home[rows[0].GetInstanceID()], last = home[rows[cap - 1].GetInstanceID()];
            UnityEngine.Vector3 step = cap > 1 ? (last - first) / (cap - 1) : new UnityEngine.Vector3(0f, -40f, 0f);
            a[0].gameObject.SetActive(up); a[1].gameObject.SetActive(down);
            a[0].transform.localPosition = first - step * 0.55f;
            a[1].transform.localPosition = last + step * 0.55f;
        }
    }
}

namespace WolHybridBosses
{
    // v2.4.68: basics and dashes stay out of the signature slot. The book's signature list takes any unlocked arcana with
    // a signature version (hasSignatureVariant); the game's basics and dashes have none, but the mod's do, so Reaper's
    // Scythe could be equipped as a signature, which then broke the book (2.4.64-66). So:
    //   - the signature card list (LoadInfoSkills, Signature) and each element's signature list (eleOverdriveDict) drop
    //     basics and dashes;
    //   - a basic or dash already marked as a signature (an old loadout) has the mark taken off.
    static class SignatureSlotFilter
    {
        static bool Wrong(Player.SkillState s) { return s != null && (s.isBasic || s.isDash); }

        internal static void Clean(SpellBookUI ui)
        {
            if (ui == null) return;
            try
            {
                System.Collections.IDictionary od = HarmonyLib.Traverse.Create(ui).Field("eleOverdriveDict").GetValue() as System.Collections.IDictionary;
                if (od != null) foreach (object l in od.Values) { System.Collections.Generic.List<Player.SkillState> list = l as System.Collections.Generic.List<Player.SkillState>; if (list != null) list.RemoveAll(Wrong); }
                Player p = HarmonyLib.Traverse.Create(ui).Field("player").GetValue() as Player;
                if (p != null && p.skillsDict != null) foreach (Player.SkillState s in p.skillsDict.Values) if (Wrong(s) && s.isSignature) s.isSignature = false;
            }
            catch (System.Exception) { }
        }
    }

    [HarmonyLib.HarmonyPatch(typeof(SpellBookUI), "LoadEleSkillDict")]
    static class SignatureSlotFilterDict
    {
        [HarmonyLib.HarmonyPriority(HarmonyLib.Priority.Last)]
        static void Postfix(SpellBookUI __instance) { SignatureSlotFilter.Clean(__instance); }
    }

    [HarmonyLib.HarmonyPatch(typeof(SpellBookUI), "LoadSpellPage")]
    static class SignatureSlotFilterPage
    {
        static void Prefix(SpellBookUI __instance) { SignatureSlotFilter.Clean(__instance); } // LegendAPI refills the lists after LoadEleSkillDict
    }

    [HarmonyLib.HarmonyPatch(typeof(SpellBookUI), "LoadInfoSkills")]
    static class SignatureSlotFilterCards
    {
        [HarmonyLib.HarmonyPriority(HarmonyLib.Priority.Last)]
        static void Postfix(SpellBookUI __instance, SpellBookUI.SkillEquipType __0)
        {
            if (__0 != SpellBookUI.SkillEquipType.Signature || __instance == null) return;
            try
            {
                HarmonyLib.Traverse t = HarmonyLib.Traverse.Create(__instance);
                System.Collections.Generic.List<Player.SkillState> all = t.Field("infoSkillList").GetValue() as System.Collections.Generic.List<Player.SkillState>;
                if (all != null) all.RemoveAll(s => s != null && (s.isBasic || s.isDash));
                System.Collections.IEnumerable tuples = t.Field("infoEleSkillTupleList").GetValue() as System.Collections.IEnumerable;
                if (tuples != null)
                    foreach (object tu in tuples)
                    {
                        System.Collections.Generic.List<Player.SkillState> l = HarmonyLib.Traverse.Create(tu).Property("Second").GetValue() as System.Collections.Generic.List<Player.SkillState>;
                        if (l != null) l.RemoveAll(s => s != null && (s.isBasic || s.isDash));
                    }
            }
            catch (System.Exception) { }
        }
    }
}
