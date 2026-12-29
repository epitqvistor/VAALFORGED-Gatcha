using System.Diagnostics;
using Vaalytics.Mods.PetShopTest.Client;

// args: folder with the .bin files, first clip, second clip, optional: frame of the first clip, that frame's picture as raw RGBA
FramePack Pack(int arg) => new(Path.Combine(args[0], args[arg] + ".bin"));
bool ok = true;
int first, second; Stopwatch w;
FramePack pack = Pack(1);
{
    byte[] rgba = new byte[pack.Width * pack.Height * 4];
    Jpeg jpeg = new();
    for (int i = 0; i < pack.Count; i++) pack.Decode(jpeg, i, rgba);
    w = Stopwatch.StartNew();
    for (int i = 0; i < pack.Count; i++) pack.Decode(jpeg, i, rgba);
    Console.WriteLine($"decode {w.Elapsed.TotalMilliseconds / pack.Count:0.0} ms per frame on one thread, {pack.Count} frames");
    if (args.Length > 4)
    {
        byte[] want = File.ReadAllBytes(args[4]); pack.Decode(jpeg, int.Parse(args[3]), rgba);
        double sum = 0; int worst = 0;
        for (int i = 0; i < rgba.Length; i++) { int d = Math.Abs(rgba[i] - want[i]); sum += d; worst = Math.Max(worst, d); }
        Console.WriteLine($"against the source picture: mean {sum / rgba.Length:0.00}, worst {worst}");
    }
    first = pack.Count;
}
second = Pack(2).Count;

// At 60 pictures a second in the game: two clips in a row must end on the last frame; a skip must land on its frame; a loop must not end.
int shown = 0, all = first + second;
using (Movie movie = new([Pack(1), Pack(2)], false, new Buffers()))
{
    w.Restart(); double last = 0;
    while (!movie.Ended && w.Elapsed.TotalSeconds < all / 30.0 + 3) { double now = w.Elapsed.TotalSeconds; movie.Step((float)(now - last), _ => shown++); last = now; Thread.Sleep(16); }
    ok &= movie.Ended && movie.Error is null;
    Console.WriteLine($"two clips, {all} frames: {(movie.Ended ? "ended" : "STUCK")} after {w.Elapsed.TotalSeconds:0.00} s, shown {shown}, skipped {movie.Skipped}, last frame {movie.Frame}, error {movie.Error ?? "none"}");
}
using (Movie movie = new([Pack(1), Pack(2)], false, new Buffers()))
{
    List<int> after = []; bool skipped = false; int to = all / 2;
    for (int i = 0; i < all * 3 && !movie.Ended; i++) { movie.Step(1 / 60f, _ => { }); if (!skipped && movie.Frame >= 2) { movie.SkipTo(to); skipped = true; } else if (skipped) after.Add(movie.Frame); Thread.Sleep(12); }
    ok &= movie.Ended && after.Count > 0 && after.Max() >= to;
    Console.WriteLine($"skip to {to}: first frames after it {string.Join(' ', after.Distinct().Take(4))}, {(movie.Ended ? "ended" : "STUCK")}");
}
using (Movie movie = new([Pack(1)], true, new Buffers()))
{
    int max = 0; for (int i = 0; i < first * 3; i++) { movie.Step(1 / 60f, _ => { }); max = Math.Max(max, movie.Frame); Thread.Sleep(12); }
    ok &= !movie.Ended && movie.Error is null;
    Console.WriteLine($"loop of {first}: reached frame {max}, ended {movie.Ended}");
}
Console.WriteLine(ok ? "ALL PASSED" : "FAILED");
return ok ? 0 : 1;
