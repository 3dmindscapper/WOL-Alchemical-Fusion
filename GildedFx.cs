using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.57: the polish pass's effect kit. The game's own effect sheets (its white slash smears and hit sparks, which
    // vanilla tints per element), read from the game's bundle at runtime and tinted gold (nothing shipped), played as
    // flipbooks, so the gilded arcana's swings and impacts carry vanilla's detail; plus hit-stop and after-images.
    internal class GildedFx : MonoBehaviour
    {
        internal const string SlashSheet = "Assets/Sprites/Effects/LargeSlash.png", SparkSheet = "Assets/Sprites/Effects/HitSparks.png";
        internal static readonly Color Gold = new Color(1f, 0.82f, 0.32f), Pale = new Color(1f, 0.95f, 0.7f), Silver = new Color(0.84f, 0.9f, 1f);

        static GildedFx host;
        static GildedFx Host
        {
            get
            {
                if (host == null) { GameObject go = new GameObject("HB_GildedFx"); DontDestroyOnLoad(go); host = go.AddComponent<GildedFx>(); }
                return host;
            }
        }

        static readonly Dictionary<string, Sprite[]> sheets = new Dictionary<string, Sprite[]>();

        // Every sprite of a game sheet, in frame order (name_0, name_1...); null if it can't be read.
        internal static Sprite[] Sheet(string path)
        {
            Sprite[] r;
            if (sheets.TryGetValue(path, out r)) return r;
            r = null;
            try
            {
                Sprite[] all = ChaosBundle.GetWithSubAssets<Sprite>(path);
                List<Sprite> l = new List<Sprite>();
                if (all != null) foreach (Sprite s in all) if (s != null) l.Add(s);
                l.Sort((a, b) => Num(a.name).CompareTo(Num(b.name)));
                if (l.Count > 0) r = l.ToArray();
                Plugin.Log.LogInfo("GILDED fx " + path + ": " + (r != null ? r.Length + " frames (" + r[0].name + " " + r[0].rect.width + "x" + r[0].rect.height + ")" : "not found"));
            }
            catch (Exception ex) { Plugin.Log.LogWarning("GILDED fx " + path + ": " + ex.Message); }
            sheets[path] = r;
            return r;
        }

        static int Num(string n) { int i = n != null ? n.LastIndexOf('_') : -1, v; return i >= 0 && int.TryParse(n.Substring(i + 1), out v) ? v : 0; }

        // A flipbook of frames [from, from + count) at a spot; it removes itself when done.
        internal static SpriteRenderer Play(Sprite[] frames, int from, int count, Vector2 at, float angle, float frameTime, Color tint, float scale, bool mirror, int order)
        {
            if (frames == null || frames.Length == 0) return null;
            from = Mathf.Clamp(from, 0, frames.Length - 1);
            count = Mathf.Clamp(count, 1, frames.Length - from);
            SpriteRenderer sr = TransmuteArt.Renderer("GildedFx", frames[from], at);
            if (sr == null) return null;
            sr.color = tint;
            sr.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            sr.transform.localScale = new Vector3(mirror ? -scale : scale, scale, 1f);
            sr.sortingOrder += order;
            Host.StartCoroutine(Run(sr, frames, from, count, frameTime));
            return sr;
        }

        static IEnumerator Run(SpriteRenderer sr, Sprite[] frames, int from, int count, float frameTime)
        {
            for (int k = 0; k < count; k++)
            {
                if (sr == null) yield break;
                sr.sprite = frames[from + k];
                yield return new WaitForSeconds(frameTime);
            }
            if (sr != null) Destroy(sr.gameObject);
        }

        // A swing: the game's large slash smear bulging toward angle (degrees), tinted.
        internal static void Slash(Vector2 at, float angle, float scale, bool mirror, Color tint)
        {
            Sprite[] f = Sheet(SlashSheet);
            if (f == null) { AlchemyArt.Bolt(at, angle, 1, AlchemyArt.Gold, false, 0.1f); return; }
            Play(f, 0, f.Length, at, angle + 90f, 0.03f, tint, scale, mirror, 4); // the smear bulges downward on the sheet
            Play(f, 0, f.Length, at, angle + 90f, 0.03f, new Color(1f, 1f, 1f, 0.55f), scale * 0.82f, mirror, 5); // a bright core inside it
        }

        // Hit sparks (size 0 small .. 2 big, the sheet's three rows of six).
        internal static void Sparks(Vector2 at, int size, Color tint, float scale = 1f)
        {
            Sprite[] f = Sheet(SparkSheet);
            if (f == null) { AlchemyArt.Motes(at, 4 + size * 3, AlchemyArt.Gold, 0.2f + 0.15f * size, 1.2f); return; }
            int per = f.Length >= 18 ? f.Length / 3 : f.Length, row = f.Length >= 18 ? Mathf.Clamp(size, 0, 2) : 0;
            Play(f, row * per, per, at, UnityEngine.Random.Range(0, 4) * 90f, 0.035f, tint, scale, false, 8);
        }

        // A ring of sparks round a point (impacts).
        internal static void Burst(Vector2 at, float r, int n, Color tint)
        {
            for (int i = 0; i < n; i++)
            {
                float a = (i + UnityEngine.Random.value * 0.5f) * Mathf.PI * 2f / n;
                Vector2 o = new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.65f) * r * UnityEngine.Random.Range(0.6f, 1f);
                Sparks(at + o, UnityEngine.Random.value < 0.3f ? 1 : 0, tint, UnityEngine.Random.Range(0.7f, 1f));
            }
        }

        // A short freeze that sells an impact. It only touches time it set itself, so pausing or the game's own freezes win.
        static bool stopping;
        internal static void HitStop(float secs)
        {
            if (stopping || Time.timeScale < 0.99f || secs <= 0f) return;
            Host.StartCoroutine(Stop(secs));
        }

        static IEnumerator Stop(float secs)
        {
            stopping = true;
            const float Slow = 0.05f;
            Time.timeScale = Slow;
            float end = Time.realtimeSinceStartup + secs;
            while (Time.realtimeSinceStartup < end) yield return null;
            if (Mathf.Abs(Time.timeScale - Slow) < 0.001f) Time.timeScale = 1f;
            stopping = false;
        }

        // A fading copy of a sprite where it stands (dashes, thrown blades).
        internal static void Ghost(SpriteRenderer src, Color tint, float life)
        {
            if (src == null || src.sprite == null) return;
            SpriteRenderer g = new GameObject("HB_Ghost").AddComponent<SpriteRenderer>();
            g.sprite = src.sprite;
            g.flipX = src.flipX; g.flipY = src.flipY;
            g.transform.position = src.transform.position;
            g.transform.rotation = src.transform.rotation;
            g.transform.localScale = src.transform.lossyScale;
            g.sortingLayerID = src.sortingLayerID;
            g.sortingOrder = src.sortingOrder - 1;
            Material mat = null;
            try
            {
                if (src.sharedMaterial != null && src.sharedMaterial.HasProperty("_Palette")) { mat = new Material(src.sharedMaterial); g.material = mat; } // the player's palette sprite keeps its colours
            }
            catch (Exception) { mat = null; }
            g.color = tint;
            Host.StartCoroutine(Fade(g, mat, tint, life));
        }

        static IEnumerator Fade(SpriteRenderer g, Material mat, Color tint, float life)
        {
            for (float t = 0f; t < life && g != null; t += Time.deltaTime)
            {
                Color c = new Color(tint.r, tint.g, tint.b, tint.a * (1f - t / life));
                g.color = c;
                if (mat != null && mat.HasProperty("_Color")) mat.SetColor("_Color", c);
                yield return null;
            }
            if (g != null) Destroy(g.gameObject);
            if (mat != null) Destroy(mat);
        }

        // A sprite that pops in, holds and fades (palms, coins).
        internal static SpriteRenderer Pop(string name, Sprite s, Vector2 at, float angle, float scale, float hold, float fade, int order)
        {
            SpriteRenderer sr = TransmuteArt.Renderer(name, s, at);
            if (sr == null) return null;
            sr.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            sr.transform.localScale = new Vector3(scale, scale, 1f);
            sr.sortingOrder += order;
            Host.StartCoroutine(PopRun(sr, hold, fade));
            return sr;
        }

        static IEnumerator PopRun(SpriteRenderer sr, float hold, float fade)
        {
            yield return new WaitForSeconds(hold);
            for (float t = 0f; t < fade && sr != null; t += Time.deltaTime) { sr.color = new Color(1f, 1f, 1f, 1f - t / fade); yield return null; }
            if (sr != null) Destroy(sr.gameObject);
        }

        internal static Coroutine Spawn(IEnumerator e) { return Host.StartCoroutine(e); }
    }
}
