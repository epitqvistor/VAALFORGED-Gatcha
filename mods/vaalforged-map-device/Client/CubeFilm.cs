using System.Collections.Concurrent;
using LocalExile.Client.Sdk.Engine;

namespace Vaalytics.Mods.MapDevice.Client;

/// <summary>The Cube that turns in the middle of the tree. From afar a small sheet of all its pictures is enough; from near each picture is unpacked beside the game as it is needed, in the size
/// it was rendered for. The file: "VPF1", width, height, count, count + 1 offsets, then JPEGs with the colour above and how opaque it is below.</summary>
sealed class CubeFilm
{
    /// <summary>Pictures a second; the whole picture in the film's pixels, and where its filled part lies in it.</summary>
    const int Rate = 28, Whole = 720, Left = 54, Top = 50, Ahead = 4, Workers = 3;
    /// <summary>The sheet: every second picture, twelve in a row.</summary>
    internal const int Cell = 160, Row = 12;

    readonly byte[] _file;
    readonly int _w, _h, _count;
    readonly Lock _gate = new();
    readonly Dictionary<long, byte[]> _ready = [];
    readonly HashSet<long> _working = [];
    readonly ConcurrentBag<(Jpeg Jpeg, byte[] Both)> _tools = [];
    readonly ConcurrentBag<byte[]> _free = [];
    readonly ManualResetEventSlim _idle = new(true);
    OverlayTextureHandle _picture;
    long _shown = -1;
    int _level = -1;
    bool _closed, _broken;

    internal CubeFilm(byte[] file)
    {
        _file = file;
        if (file.Length < 20 || !file.AsSpan(0, 4).SequenceEqual("VPF1"u8)) throw new InvalidDataException("cube_turns.bin is not a film of this mod");
        (_w, _h, _count) = (Int(4), Int(8) / 2, Int(12));
        if (_w is < 2 or > Whole || _h is < 2 or > Whole || _count is < 2 or > 1000 || file.Length < 20 + _count * 4 || Int(16 + _count * 4) != file.Length) throw new InvalidDataException("cube_turns.bin is damaged");
    }

    int Int(int at) => BitConverter.ToInt32(_file, at);

    /// <summary>One picture, colours not multiplied; level 1 is half as wide and high.</summary>
    void Open(int frame, int level, byte[] into)
    {
        if (!_tools.TryTake(out var tool)) tool = (new Jpeg(), new byte[_w * _h * 8]);
        int from = Int(16 + frame * 4), half = _w * _h * 4;
        tool.Jpeg.Decode(_file, from, Int(20 + frame * 4) - from, _w, _h * 2, tool.Both);
        byte[] b = tool.Both;
        if (level == 0) for (int i = 0; i < half; i += 4) { into[i] = b[i]; into[i + 1] = b[i + 1]; into[i + 2] = b[i + 2]; into[i + 3] = Opaque(b[half + i]); }
        else
        {
            int w = _w / 2, h = _h / 2, line = _w * 4;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                int p = (y * 2 * _w + x * 2) * 4, to = (y * w + x) * 4;
                for (int c = 0; c < 3; c++) into[to + c] = (byte)((b[p + c] + b[p + 4 + c] + b[p + line + c] + b[p + line + 4 + c] + 2) / 4);
                into[to + 3] = Opaque((b[half + p] + b[half + p + 4] + b[half + p + line] + b[half + p + line + 4] + 2) / 4);
            }
        }
        _tools.Add(tool);
    }

    /// <summary>JPEG leaves a faint haze where there should be nothing, and nearly solid where it should be solid.</summary>
    static byte Opaque(int a) => (byte)Math.Clamp((a - 8) * 255 / 238, 0, 255);

    Pix Small(int frame, int size)
    {
        byte[] flat = new byte[_w * _h * 4];
        Open(frame, 0, flat);
        Pix whole = new(Whole, Whole);
        for (int y = 0; y < _h; y++) for (int x = 0; x < _w; x++)
        {
            int from = (y * _w + x) * 4, to = ((y + Top) * Whole + x + Left) * 4, a = flat[from + 3];
            for (int c = 0; c < 3; c++) whole.Data[to + c] = (byte)((flat[from + c] * a + 127) / 255);
            whole.Data[to + 3] = (byte)a;
        }
        GameCanvas made = new(1, size, size);
        made.Image(whole, 0, 0, size, size);
        return made.Pix;
    }

    /// <summary>The Cube at rest, for the passives that show it.</summary>
    internal Pix Still() => Small(0, 400);

    internal Pix Sheet()
    {
        int frames = _count / 2;
        Pix sheet = new(Row * Cell, (frames + Row - 1) / Row * Cell);
        Parallel.For(0, frames, new ParallelOptions { MaxDegreeOfParallelism = Math.Clamp(Environment.ProcessorCount / 2, 1, 6) }, i =>
        {
            Pix one = Small(i * 2, Cell);
            for (int y = 0; y < Cell; y++) one.Data.AsSpan(y * Cell * 4, Cell * 4).CopyTo(sheet.Data.AsSpan(((i / Row * Cell + y) * sheet.Width + i % Row * Cell) * 4));
        });
        return sheet;
    }

    /// <summary>Draws the Cube round a point, the whole picture this wide on the page.</summary>
    internal void Draw(Pen pen, IOverlayService overlay, float time, float x, float y, float wide)
    {
        float pixels = wide * pen.Across, k = wide / Whole;
        long due = (long)(time * Rate);
        if (pixels > Cell * 1.1f && !_broken)
        {
            Film(overlay, due, pixels > Whole * .55f ? 0 : 1);
            if (_picture.IsValid) { pen.Image(_picture, x - wide / 2 + Left * k, y - wide / 2 + Top * k, _w * k, _h * k); return; }
        }
        else if (_level >= 0 || _picture.IsValid) Forget(overlay);
        int turn = (int)(due % _count) / 2, rows = (_count / 2 + Row - 1) / Row;
        pen.Piece(("cube turns", turn % Row / (float)Row, turn / Row / (float)rows, (turn % Row + 1) / (float)Row, (turn / Row + 1) / (float)rows), x - wide / 2, y - wide / 2, wide, wide);
    }

    void Film(IOverlayService overlay, long due, int level)
    {
        lock (_gate)
        {
            if (level != _level || due < _shown) { Empty(); (_level, _shown) = (level, -1); }   // the last picture stays until the first of the other size is there
            long best = _ready.Keys.Where(n => n <= due).DefaultIfEmpty(-1).Max();
            if (best > _shown) { _picture = overlay.CreateOrUpdateTexture((uint)(_w >> level), (uint)(_h >> level), _ready[best], _picture); _shown = best; }
            foreach (long n in _ready.Keys.Where(n => n <= _shown).ToArray()) { Give(_ready[n]); _ready.Remove(n); }
            for (long n = Math.Max(_shown + 1, due); n < due + Ahead && _working.Count < Workers; n++)
                if (!_ready.ContainsKey(n) && _working.Add(n * 2 + level)) { long frame = n; _idle.Reset(); Task.Run(() => Unpack(frame, level)); }
        }
    }

    void Unpack(long n, int level)
    {
        int size = (_w >> level) * (_h >> level) * 4;
        byte[]? into = null;
        try
        {
            if (!_free.TryTake(out into) || into.Length != size) into = new byte[size];
            Open((int)(n % _count), level, into);
        }
        catch (Exception e) when (e is InvalidDataException or IndexOutOfRangeException or ArgumentException) { (into, _broken) = (null, true); }
        lock (_gate)
        {
            _working.Remove(n * 2 + level);
            if (into is not null && !_closed && level == _level) _ready[n] = into;
            if (_working.Count == 0) _idle.Set();
        }
    }

    void Give(byte[] buffer) { if (_free.Count < 8) _free.Add(buffer); }
    void Empty() { foreach (byte[] b in _ready.Values) Give(b); _ready.Clear(); }

    /// <summary>Gives back what only the near view needs.</summary>
    internal void Forget(IOverlayService overlay)
    {
        lock (_gate) { Empty(); (_shown, _level) = (-1, -1); }
        _free.Clear(); _tools.Clear();
        if (_picture.IsValid) overlay.DestroyTexture(_picture);
        _picture = default;
    }

    /// <summary>Waits for what is still being unpacked, so that nothing of this mod runs when it is unloaded.</summary>
    internal void Stop() { lock (_gate) _closed = true; _idle.Wait(2000); }
}
