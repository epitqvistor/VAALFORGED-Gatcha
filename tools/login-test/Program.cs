// Checks of the login mod's own logic. usage: LoginTest <login.bin> <out.rgba> <design.rgb>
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

// The login screen as the game's log listed it on 2026-12-26.
Part Kind(string type, float x, float y, float w, float h, bool beside = false) => Parts.Of(type, x, y, w, h, 2560, 1600, beside);
Check(Kind("Picture", 972, 20, 1, 1, true) == Part.Logo, "the game's logo, with the 1000 x 700 control inside it, is covered");
Check(Kind("Frame", 868, 1000, 1108, 570, true) == Part.Window, "the login window stays visible");
Check(Kind("Label", 2655, 1550, 140, 33, true) == Part.Text, "the version stands on the scene");
Check(Kind("Frame", 0, 0, 725, 68, true) == Part.Holder && Kind("FlowLayout", 0, 0, 725, 68) == Part.Holder, "the bar of the flags is covered");
Check(Enumerable.Range(0, 9).All(i => Kind("Control", 5 + 80 * i, 5, 75, 58) == Part.Window && Parts.Flag(5, 75, 58)), "the nine flags stay visible");
Check(Kind("Frame", 922, 500, 1000, 500) == Part.Window && !Parts.Flag(500, 1000, 500), "a message in the middle stays visible");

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
// The scene behind text keeps its colours, and a dark point leaves the text alone.
byte[] four = [200, 100, 40, 255, 0, 0, 0, 255], glass = new byte[8];
Glass.Fill(four, 2, 0, 0, 2, 1, Glass.Clear, glass);
Check(Enumerable.Range(0, 3).All(i => Math.Abs(glass[i] * glass[3] / 255 - four[i]) <= 2) && glass[7] == 0, "the scene behind text keeps its colours and spares the text");
Check(Kind("Control", 10, 1521, 502, 26) == Part.Text && Kind("Control", 10, 1443, 502, 104) == Part.Text, "the lines about connecting stand on the scene");
// The login window, against the same picture of the design (args[2], RGB): its empty parts, where the design shows only glass.
int At(int point) => point * pack.Width / 1920; // measured in a design 1920 points wide
int X = At(586), Y = At(675), Wide = At(748), High = At(385);
byte[] sharp = new byte[Wide * High * 4], soft = new byte[Glass.Small(Wide) * Glass.Small(High) * 4], design = File.ReadAllBytes(args[2]);
Glass.Fill(first, pack.Width, X, Y, Wide, High, Glass.Sharp, sharp); Glass.FillSoft(first, pack.Width, X, Y, Wide, High, Glass.Soft, soft); clock.Restart();
for (int i = 0; i < 50; i++) { Glass.Fill(first, pack.Width, X, Y, Wide, High, Glass.Sharp, sharp); Glass.FillSoft(first, pack.Width, X, Y, Wide, High, Glass.Soft, soft); }
Console.WriteLine($"     {clock.Elapsed.TotalMilliseconds / 50:0.00} ms for the login window");
double off = 0, bias = 0; int points = 0; byte[] made = new byte[Wide * High * 3]; int[] ground = [4, 3, 2];
for (int y = 0; y < High; y++)
    for (int x = 0; x < Wide; x++)
        for (int k = 0; k < 3; k++)
        {
            double v = ground[k]; int s = (y / Glass.Step * Glass.Small(Wide) + x / Glass.Step) * 4, p = (y * Wide + x) * 4;
            v += (soft[s + k] - v) * soft[s + 3] / 255; v += (sharp[p + k] - v) * sharp[p + 3] / 255;
            made[(y * Wide + x) * 3 + k] = (byte)v;
            int px = x + X, py = y + Y;
            if (px < At(640) || px > At(1160) || py < At(935) || py > At(1035)) continue;
            double d = v - design[(py * pack.Width + px) * 3 + k]; off += Math.Abs(d); bias += d; points++;
        }
File.WriteAllBytes(args[1] + ".window", made);
Check(off / points < 4 && Math.Abs(bias / points) < 2.5, $"the login window is as in the design: {off / points:0.0} of 255 apart, {bias / points:+0.0;-0.0} brighter");
Film film = new(pack, 30);
int shown = 0; double before = 0; clock.Restart();
while (clock.Elapsed.TotalSeconds < 12) { double now = clock.Elapsed.TotalSeconds; film.Step((float)(now - before), _ => shown++); before = now; Thread.Sleep(7); }
Check(film.Error is null && shown > 340 && film.Skipped <= 3, $"12 s of film: {shown} pictures shown, {film.Skipped} skipped, waited {film.Waited:0.00} s {film.Error}");
film.Dispose();
// Too little power: every picture comes late, and the film slows down but never jumps.
using (FramePack again = new(args[0]))
{
    Film slow = new(again, 300);
    shown = 0; before = 0; clock.Restart();
    while (clock.Elapsed.TotalSeconds < 5) { double now = clock.Elapsed.TotalSeconds; slow.Step((float)(now - before), _ => shown++); before = now; Thread.Sleep(1); }
    Check(slow.Error is null && shown > 30 && slow.Waited > 0 && slow.Skipped < shown / 2, $"ten times too fast for the computer: {shown} shown, {slow.Skipped} skipped, waited {slow.Waited:0.0} s");
    slow.Dispose();
}
return bad;
