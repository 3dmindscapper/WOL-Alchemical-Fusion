# Renders the Ossuary's crypt tileset ("#region pure" of OssuaryArt.cs) over a dumped stage atlas (Alt+D in game):
#   ossuary_preview.ps1 -Atlas <tileset_X.png> -Classes <tileset_X.txt> [-Out <folder>] [-Scale 3]
# Writes ossuary_atlas.png (the repainted atlas) and ossuary_room.png (a mock room laid out from the tile classes:
# wall cap, niches, ossuary face, base, floor with its edges, and a platform over a pit).
param([string]$Art = "OssuaryArt.cs", [Parameter(Mandatory)][string]$Atlas, [Parameter(Mandatory)][string]$Classes, [string]$Out = (Join-Path $PSScriptRoot "..\preview"), [int]$Scale = 3)
$src = [IO.File]::ReadAllText((Join-Path $PSScriptRoot ("..\" + $Art)))
$parts = [regex]::Matches($src, '(?s)#region pure[^\n]*\n(.*?)#endregion') | ForEach-Object { $_.Groups[1].Value }
$code = @"
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
public static class OssuaryPreview {
$($parts -join "`n")
    public static string Run(string atlasPath, string classesPath, string outDir, int s) {
        Bitmap atlas = new Bitmap(atlasPath);
        int W = atlas.Width, H = atlas.Height;
        // the classes: "name: id@x,y,w,h ..."
        Dictionary<string, List<int[]>> cls = new Dictionary<string, List<int[]>>();
        foreach (string line in System.IO.File.ReadAllLines(classesPath)) {
            int c = line.IndexOf(':'); if (c < 0 || line.StartsWith("tileset") || line.StartsWith("each")) continue;
            List<int[]> l = new List<int[]>();
            foreach (string tok in line.Substring(c + 1).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) {
                string[] a = tok.Split('@'); if (a.Length < 2 || a[1] == "?") continue; string[] r = a[1].Split(',');
                l.Add(new[] { int.Parse(a[0]), int.Parse(r[0]), int.Parse(r[1]) });
            }
            cls[line.Substring(0, c)] = l;
        }
        Bitmap outA = new Bitmap(atlas);
        Dictionary<int, bool> done = new Dictionary<int, bool>();
        foreach (string[] group in Classes)
            for (int k = 1; k < group.Length; k++) {
                List<int[]> l; if (!cls.TryGetValue(group[k], out l)) continue;
                foreach (int[] e in l) {
                    if (done.ContainsKey(e[0]) || e[1] + 16 > W || e[2] + 16 > H) continue; done[e[0]] = true;
                    Role role = RoleOf(group[0], e[0]); if (role == Role.None) continue;
                    uint[] orig = new uint[256];
                    for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++) orig[y * 16 + x] = (uint)atlas.GetPixel(e[1] + x, e[2] + y).ToArgb();
                    uint[] r = Paint(role, e[0], orig);
                    for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++) outA.SetPixel(e[1] + x, e[2] + y, Color.FromArgb((int)r[y * 16 + x]));
                }
            }
        string pa = System.IO.Path.Combine(outDir, "ossuary_atlas.png"); outA.Save(pa, ImageFormat.Png);
        // a mock room, 14 x 13 cells
        Random rng = new Random(3);
        Func<string, int[]> pick = n => { List<int[]> l; return cls.TryGetValue(n, out l) && l.Count > 0 ? l[rng.Next(l.Count)] : null; };
        string[][] rows = {
            new[] { "topWallOverlayTiles" }, new[] { "topWallTiles" }, new[] { "wallTiles" }, new[] { "lowerWallTiles" },
            new[] { "topFloorTiles" }, new[] { "floorTiles" }, new[] { "floorTiles" }, new[] { "floorTiles" },
            new[] { "platformTopTiles" }, new[] { "platformTopWallTiles" }, new[] { "platformMidWallTiles" }, new[] { "pitTiles" }, new[] { "blackTile" } };
        int cw = 14;
        Bitmap room = new Bitmap(cw * 16 * s, rows.Length * 16 * s);
        using (Graphics g = Graphics.FromImage(room)) {
            g.Clear(Color.Black); g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor; g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
            for (int ry = 0; ry < rows.Length; ry++) for (int rx = 0; rx < cw; rx++) {
                string n = rows[ry][0];
                if (ry >= 4 && ry <= 7 && rx == 0) n = ry == 4 ? "topLeftFloorTile" : "leftFloorTiles";
                if (ry >= 4 && ry <= 7 && rx == cw - 1) n = ry == 4 ? "topRightFloorTile" : "rightFloorTiles";
                int[] e = pick(n); if (e == null) continue;
                g.DrawImage(outA, new Rectangle(rx * 16 * s, ry * 16 * s, 16 * s, 16 * s), new Rectangle(e[1], e[2], 16, 16), GraphicsUnit.Pixel);
            }
        }
        string pr = System.IO.Path.Combine(outDir, "ossuary_room.png"); room.Save(pr, ImageFormat.Png);
        return pr;
    }
}
"@
New-Item -ItemType Directory -Force $Out | Out-Null
Add-Type -TypeDefinition $code -ReferencedAssemblies System.Drawing -ErrorAction Stop
[OssuaryPreview]::Run((Resolve-Path $Atlas).Path, (Resolve-Path $Classes).Path, (Resolve-Path $Out).Path, $Scale)
