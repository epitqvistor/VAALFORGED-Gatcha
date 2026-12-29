using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace Vaalytics.Mods.PetShopTest.Client;

/// <summary>
/// The Hollow Shards at the side of the screen, under the plan of the drop pets, while the mechanic is in the area. The server half counts;
/// here a slain monster's shards fly from where it fell to the counter, which goes up as each arrives.
/// </summary>
public sealed partial class PetShopTestClientMod
{
    const float HollowTop = 292, HollowW = 340, HollowH = 64, HollowIcon = 50, FlyTime = 0.85f, FlyGap = 0.07f;
    const uint Ember = 0x4C96F2, Ash = 0x8FA3AD; // blue, green, red
    const int MostFlying = 24;

    /// <summary>A shard on its way: where it started, how far it is (below 0 it has yet to start), its bend, and how many shards it stands for.</summary>
    sealed class Flight { internal float X, Y, T, Bend, Rise; internal int Worth; }

    readonly List<Flight> _flights = [];
    HollowState _hollow = new(0, 8, false, false, 0, 0);
    float _hollowFade, _hollowGlow, _hollowWait, _hollowTick, _hollowWaiting;
    bool _hollowHidden;
    int _hollowRise; // the channel of its entrance

    void OnHollow(HollowState hollow)
    {
        if (hollow is not { Shards: >= 0, Cost: > 0, Free: >= 0 }) { _context?.Logger.Warn($"[{Id}] the server's Hollow Shards are not sound."); return; }
        if (hollow.Shown != _hollow.Shown || hollow.Waiting != _hollow.Waiting) _context?.Logger.Info($"[{Id}] Hollow Shards: {hollow.Shards}, {(hollow.Shown ? "shown" : "hidden")}{(hollow.Waiting ? ", the Reliquary is here" : "")}.");
        // It appears before the player's eyes, in time with the model's entrance. (An .ogg of a mod named in the model's own file would be silent.)
        if (hollow.Waiting && _hollow is { Shown: true, Waiting: false } && _context is { } context) { HushHollow(); _hollowRise = context.Game.Audio.PlaySoundFile($"{Sounds}reliquary_emerge.ogg", 0.7f); }
        _hollow = hollow;
        if (!hollow.Shown) { _flights.Clear(); return; }
        if (hollow.Gain <= 0) return;
        if (_hollowHidden || _place != Place.Closed || _flights.Count >= MostFlying || StartOf(hollow.From) is not { } at) { _hollowGlow = 1; return; }
        int count = Math.Min(hollow.Gain, 6);
        for (int i = 0; i < count; i++)
            _flights.Add(new() { X = at.X, Y = at.Y, T = -i * FlyGap, Bend = (_random.NextSingle() - 0.35f) * 0.5f, Rise = 0.06f + 0.05f * _random.NextSingle(),
                Worth = hollow.Gain / count + (i < hollow.Gain % count ? 1 : 0) });
    }

    /// <summary>Where the monster fell on the screen; the character's place when it is gone already.</summary>
    (float X, float Y)? StartOf(long monster)
    {
        if (_context is not { } context) return null;
        WorldPosition3D? at = monster > 0 ? context.Game.World.GetEntityPosition((uint)monster) : null;
        at ??= context.Game.World.GetLocalPlayer()?.Position;
        return at is { } place && context.Game.Camera.TryWorldToScreen(place, out float x, out float y) && float.IsFinite(x) && float.IsFinite(y) ? (x, y) : null;
    }

    void HushHollow() { if (_hollowRise != 0) _context?.Game.Audio.StopChannel(_hollowRise); _hollowRise = 0; }

    void ForgetHollow() { HushHollow(); _hollow = _hollow with { Shown = false, Waiting = false }; _flights.Clear(); _hollowFade = _hollowGlow = _hollowWaiting = 0; }

    void StepHollow(IClientContext context, float seconds)
    {
        if ((_hollowWait -= seconds) <= 0) { _hollowWait = 0.25f; _hollowHidden = _hollow.Shown && (OpenPanels(context) & OverHud) != 0; }
        _hollowFade = Math.Clamp(_hollowFade + (_hollow.Shown && !_hollowHidden ? seconds : -seconds) / 0.25f, 0, 1);
        _hollowGlow = Math.Max(0, _hollowGlow - seconds / 0.9f);
        _hollowWaiting = Math.Clamp(_hollowWaiting + (_hollow.Waiting ? seconds : -seconds) / 0.8f, 0, 1);
        _hollowTick -= seconds;
        if (_flights.Count == 0) return;
        if (_hollowHidden || _place != Place.Closed) { _flights.Clear(); return; }
        foreach (Flight f in _flights) f.T += Math.Min(seconds, 0.05f) / FlyTime; // after a stutter they go on from where they were
        if (_flights.RemoveAll(f => f.T >= 1) == 0) return;
        _hollowGlow = 1;
        if (_hollowTick > 0) return;
        _hollowTick = 0.05f;
        context.Game.Audio.PlaySoundFile($"{Sounds}hollow_shard.ogg", 0.4f);
    }

    void DrawHollow(IOverlayDraw ui)
    {
        float height = ui.State.DisplayHeight, width = ui.State.DisplayWidth;
        if (_place != Place.Closed || _hollowFade <= 0 || height < 1) return;
        float s = height / ArtHeight * HudScale, left = MathF.Round(HudLeft * height / BuffScreen), top = MathF.Round(HollowTop * height / BuffScreen);
        if (Covered(left, top, HollowW * s, HollowH * s, height)) return;
        int shards = Math.Max(0, _hollow.Shards - _flights.Sum(f => f.Worth)), draws = _hollow.Draws(shards);
        OverlayWindow(ui, "hollow", left, top, HollowW * s, HollowH * s, OverlayWindowFlags.NoInputs, _ =>
        {
            Fit fit = new(ui, 0, 0, s);
            float a = _hollowFade, beat = _hollowGlow * _hollowGlow, size = HollowIcon * (1 + 0.12f * beat);
            fit.Image(Picture("plan_hud"), 0, 0, HollowW, HollowH, a);
            fit.Image(Picture("hollow_glow"), -14, -23, 108, 108, a * (0.35f + 0.65f * beat), Ember);
            fit.Image(Picture("hollow_shard"), 38 - size / 2, HollowH / 2 - size / 2, size, size, a);
            string number = shards.ToString(System.Globalization.CultureInfo.InvariantCulture);
            Write(fit, number, 74, -1, Mix(Cream, 0xFFFFFF, beat), a, size: 27);
            Write(fit, shards == 1 ? "Hollow Shard" : "Hollow Shards", 81 + Wide(number, 27), 2, Cream, a, size: 21);
            string enough = draws switch { 0 => $"{_hollow.Cost - shards} more for a draw", 1 => "Enough for 1 draw", _ => $"Enough for {draws} draws" };
            Write(fit, enough, 74, 30, Ash, a * (1 - _hollowWaiting), size: 18);
            Write(fit, "The Reliquary has appeared", 74, 30, Ember, a * _hollowWaiting, size: 18);
        });
        if (_flights.Count == 0) return;
        float tx = left + 38 * s, ty = top + HollowH / 2 * s;
        OverlayWindow(ui, "hollowfly", 0, 0, width, height, OverlayWindowFlags.NoInputs, _ =>
        {
            Fit screen = new(ui, 0, 0, 1);
            foreach (Flight f in _flights)
            {
                if (f.T < 0) continue;
                // Its light is one unbroken streak: a new spot every few pixels of the way back, not every few moments.
                (float x, float y) = Along(f, f.T, tx, ty, height);
                float come = Math.Min(1, f.T * 8) * _hollowFade, length = 130 * s, gone = 0, last = 0, px = x, py = y;
                for (float t = f.T - 0.003f; t > 0 && gone < length; t -= 0.003f)
                {
                    (float gx, float gy) = Along(f, t, tx, ty, height);
                    float step = MathF.Sqrt((gx - px) * (gx - px) + (gy - py) * (gy - py));
                    // A fast shard passes several spots within one step.
                    for (; last + 4 * s <= gone + step && last < length; last += 4 * s)
                    {
                        float k = step > 0 ? Math.Clamp((last + 4 * s - gone) / step, 0, 1) : 0, away = 1 - last / length, g = (7 + 13 * away) * s;
                        screen.Image(Picture("hollow_glow"), px + (gx - px) * k - g / 2, py + (gy - py) * k - g / 2, g, g, 0.42f * away * away * come, Ember);
                    }
                    gone += step; (px, py) = (gx, gy);
                }
                screen.Image(Picture("hollow_glow"), x - 27 * s, y - 27 * s, 54 * s, 54 * s, 0.6f * come, Ember);
                float size = (20 + 14 * f.T) * s;
                screen.Image(Picture("hollow_shard"), x - size / 2, y - size / 2, size, size, Math.Min(1, f.T * 10) * _hollowFade);
            }
        });
    }

    /// <summary>It rises slowly from the ground, then falls faster and faster into the counter along a bent line.</summary>
    static (float X, float Y) Along(Flight f, float t, float toX, float toY, float height)
    {
        float e = t * t * (1.6f * t - 0.6f); // 0 at 0, 1 at 1; it draws back a little before it goes
        float dx = toX - f.X, dy = toY - f.Y, bend = MathF.Sin(Math.Clamp(e, 0, 1) * MathF.PI) * f.Bend, rise = MathF.Sin(MathF.Min(1, t * 1.25f) * MathF.PI) * f.Rise * height;
        return (f.X + dx * e - dy * bend * 0.5f, f.Y + dy * e + dx * bend * 0.5f - rise);
    }

    static float Wide(string text, float size) => text.Sum(c => LetterWidths[Math.Max(0, Alphabet.IndexOf(c))]) * size / LetterSize;
}
