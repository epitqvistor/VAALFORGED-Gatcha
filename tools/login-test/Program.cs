// Checks of the login mod's own logic. usage: LoginTest <login.bin> <out.rgba>
using System.Diagnostics;
using Vaalytics.Mods.VaalforgedLogin.Client;

int bad = 0;
void Check(bool ok, string what) { Console.WriteLine($"{(ok ? "ok  " : "FAIL")} {what}"); if (!ok) bad++; }

// Holes: what is drawn never lies on a window, never twice in one place, and misses nothing.
Random random = new(5);
bool exact = true;
for (int run = 0; run < 300; run++)
{
    Area all = new(0, 0, 80, 45);
    Area[] holes = [.. Enumerable.Range(0, random.Next(0, 7)).Select(_ => { float x = random.Next(-10, 80), y = random.Next(-10, 45); return new Area(x, y, x + random.Next(0, 50), y + random.Next(0, 30)); })];
    List<Area> parts = Openings.Without(all, holes);
    for (int y = 0; y < 45; y++)
        for (int x = 0; x < 80; x++)
        {
            bool In(Area a) => x + .5f > a.Left && x + .5f < a.Right && y + .5f > a.Top && y + .5f < a.Bottom;
            if (parts.Count(In) != (holes.Any(In) ? 0 : 1)) exact = false;
        }
}
Check(exact, "300 random sets of windows: every point outside them is drawn once, none inside");
foreach ((int w, int h) in new[] { (1920, 1080), (2560, 1369), (3440, 1440), (1280, 1024) })
{
    Area c = Openings.Cover(w, h, 1920, 1080);
    float sx = w / ((c.Right - c.Left) * 1920), sy = h / (c.Bottom * 1080);
    Check(Math.Abs(sx - sy) < .001 && c.Left >= -.0001 && c.Right <= 1.0001 && c.Bottom <= 1.0001, $"{w} x {h}: filled, same scale both ways ({sx:0.000})");
}

// The film, played in real time.
FramePack pack = new(args[0]);
Console.WriteLine($"     {pack.Width} x {pack.Height}, {pack.Count} pictures");
byte[] first = new byte[pack.Width * pack.Height * 4], last = new byte[first.Length], second = new byte[first.Length];
Jpeg jpeg = new();
Stopwatch clock = Stopwatch.StartNew();
pack.Decode(jpeg, 0, first); pack.Decode(jpeg, 1, second); pack.Decode(jpeg, pack.Count - 1, last);
Console.WriteLine($"     {clock.ElapsedMilliseconds / 3.0:0.0} ms for a picture");
double Apart(byte[] a, byte[] b) { long sum = 0; for (int i = 0; i < a.Length; i++) sum += Math.Abs(a[i] - b[i]); return sum / (a.Length * .75); }
double seam = Apart(last, first), step = Apart(first, second);
Check(seam < step * 1.25, $"the end meets the start: {seam:0.000}, an ordinary step {step:0.000}");
File.WriteAllBytes(args[1], first);
Film film = new(pack, 30);
int shown = 0; double before = 0; clock.Restart();
while (clock.Elapsed.TotalSeconds < 12) { double now = clock.Elapsed.TotalSeconds; film.Step((float)(now - before), _ => shown++); before = now; Thread.Sleep(7); }
Check(film.Error is null && shown > 340 && film.Skipped <= 3, $"12 s of film: {shown} pictures shown, {film.Skipped} skipped {film.Error}");
film.Dispose();
return bad;
