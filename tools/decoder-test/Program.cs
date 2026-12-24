using System.Diagnostics;
using Vaalytics.Mods.PetShopTest.Client;

// args: assets folder, reference raw RGBA of one frame, clip, frame
FramePack pack = new(Path.Combine(args[0], args[2] + ".bin"));
byte[] rgba = new byte[pack.Width * pack.Height * 4], want = File.ReadAllBytes(args[1]);
Jpeg jpeg = new();
for (int i = 0; i < pack.Count; i++) pack.Decode(jpeg, i, rgba);
Stopwatch w = Stopwatch.StartNew();
for (int i = 0; i < pack.Count; i++) pack.Decode(jpeg, i, rgba);
Console.WriteLine($"decode {w.Elapsed.TotalMilliseconds / pack.Count:0.0} ms per frame on one thread, {pack.Count} frames");
pack.Decode(jpeg, int.Parse(args[3]), rgba);
double sum = 0; int worst = 0;
for (int i = 0; i < rgba.Length; i++) { int d = Math.Abs(rgba[i] - want[i]); sum += d; worst = Math.Max(worst, d); }
Console.WriteLine($"against the source picture: mean {sum / rgba.Length:0.00}, worst {worst}");

// A 60 fps game: deal + flip must show every frame in order and end; a skip must land on the hit; a loop must not end.
int shown = 0; long uploads = 0;
using (Movie movie = new([new FramePack(Path.Combine(args[0], "deal2.bin")), new FramePack(Path.Combine(args[0], "p0.bin"))], false, new Buffers()))
{
    w.Restart(); double last = 0;
    while (!movie.Ended && w.Elapsed.TotalSeconds < 12) { double now = w.Elapsed.TotalSeconds; movie.Step((float)(now - last), b => { shown++; uploads += b.Length; }); last = now; Thread.Sleep(16); }
    Console.WriteLine($"opening: {(movie.Ended ? "ended" : "STUCK")} after {w.Elapsed.TotalSeconds:0.00} s, shown {shown}, skipped {movie.Skipped}, last frame {movie.Frame}, error {movie.Error ?? "none"}");
}
using (Movie movie = new([new FramePack(Path.Combine(args[0], "deal0.bin")), new FramePack(Path.Combine(args[0], "p8.bin"))], false, new Buffers()))
{
    List<int> after = []; bool skipped = false;
    for (int i = 0; i < 400 && !movie.Ended; i++) { movie.Step(1 / 60f, _ => { }); if (!skipped && movie.Frame >= 10) { movie.SkipTo(55); skipped = true; } else if (skipped) after.Add(movie.Frame); Thread.Sleep(12); }
    Console.WriteLine($"skip: first frames after it {string.Join(' ', after.Distinct().Take(4))}, {(movie.Ended ? "ended" : "STUCK")}");
}
using (Movie movie = new([new FramePack(Path.Combine(args[0], "deal0.bin"))], true, new Buffers()))
{
    int max = 0; for (int i = 0; i < 200; i++) { movie.Step(1 / 60f, _ => { }); max = movie.Frame; Thread.Sleep(12); }
    Console.WriteLine($"loop of 40: reached running frame {max}, ended {movie.Ended}");
}
