using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace Vaalytics.Mods.ReliquaryBoss.Client;

/// <summary>
/// Plays the sound of the Reliquary's light: the game itself plays only its own sounds from model files. Both files are as long as the light's clip and
/// start with it. The body of the sound comes from the Reliquary; the fire of the light swells as its edge comes near the player and is full inside it.
/// The moment a beam meets the player there is a short circuit, and it crackles on until the player is out: heard in the very frame, without a word from the server.
/// </summary>
public sealed class ReliquaryBossClientMod : IClientMod
{
    const string Files = "Audio/Mods/vaalforged-reliquary-boss/", Owner = "[vaalforged-reliquary-boss]";
    const double HeardMetres = 45, NearMetres = 3.2;
    const float Body = .80f, Fire = .50f, Strike = .78f, Burn = .58f;
    const float Wail = .70f, Roar = .56f;
    const double RoarMetres = 4.5;
    const double OutMetres = .15, AgainSeconds = .5;

    IClientContext? _context;
    BearerLight? _light;
    int _body, _fire, _burn;
    double _time, _lastIn;
    float _bodyNow, _fireNow, _burnNow;
    bool _in;
    BearerScream? _scream;
    int _wail, _roar;
    double _wailed;
    float _wailNow, _roarNow;
    static readonly (string File, float Volume)[] Cues = [("chain_taut", .62f), ("chain_tears", .78f), ("chain_snaps", .84f), ("web_out", .58f), ("web_bursts", .74f)];
    readonly List<int> _cues = [];

    public void Load(IClientContext context)
    {
        _context = context;
        context.TrackDisposable(context.Net.OnGameThread<BearerLight>(OnLight));
        context.TrackDisposable(context.Net.OnGameThread<BearerScream>(OnScream));
        context.TrackDisposable(context.Net.OnGameThread<BearerSound>(OnSound));
        context.Game.Lifecycle.AreaLeft += OnLeft;
        context.Game.Frame += OnFrame;
        context.Logger.Info($"{Owner} loaded (SDK {context.SdkVersion}).");
    }

    public void Unload()
    {
        if (_context is not { } context) return;
        context.Game.Lifecycle.AreaLeft -= OnLeft;
        context.Game.Frame -= OnFrame;
        Silence();
        Hush();
        Quiet();
        _context = null;
    }

    void OnLeft(string area) { Silence(); Hush(); Quiet(); }

    /// <summary>A short sound plays to its end by itself; it is only stopped when the player leaves.</summary>
    void OnSound(BearerSound sound)
    {
        if (_context is not { } context || (int)sound.Cue < 0 || (int)sound.Cue >= Cues.Length) return;
        var (file, volume) = Cues[(int)sound.Cue];
        if (context.Game.World.GetLocalPlayer() is { } player)
        {
            double dx = player.GridX - sound.X, dy = player.GridY - sound.Y;
            volume *= (float)Math.Max(.15, 1 - Math.Sqrt(dx * dx + dy * dy) / LightPath.CellsPerMetre / HeardMetres);
        }
        _cues.RemoveAll(c => !context.Game.Audio.IsChannelPlaying(c));
        if (context.Game.Audio.PlaySoundFile(Files + file + ".ogg", volume) is var channel and not 0) _cues.Add(channel);
        context.Logger.Info($"{Owner} {file}, volume {volume:0.00}.");
    }

    void Quiet()
    {
        if (_context is { } context) foreach (int channel in _cues) context.Game.Audio.StopChannel(channel);
        _cues.Clear();
    }

    void OnLight(BearerLight light)
    {
        Silence();
        if (light.X == 0 || _context is not { } context) return;
        (_light, _time, _lastIn) = (light, 0, double.NegativeInfinity);
        (_bodyNow, _fireNow) = Gains(context, light, 0);
        _body = context.Game.Audio.PlaySoundFile(Files + "light_body.ogg", _bodyNow);
        _fire = context.Game.Audio.PlaySoundFile(Files + "light_fire.ogg", _fireNow);
        context.Logger.Info($"{Owner} the light sounds, volume {_bodyNow:0.00}, channels {_body} and {_fire}.");
    }

    void OnScream(BearerScream scream)
    {
        Hush();
        if (scream.X == 0 || _context is not { } context) return;
        (_scream, _wailed) = (scream, 0);
        (_wailNow, _roarNow) = Gains(context, scream, 0);
        _wail = context.Game.Audio.PlaySoundFile(Files + "scream_body.ogg", _wailNow);
        _roar = context.Game.Audio.PlaySoundFile(Files + "scream_fire.ogg", _roarNow);
        context.Logger.Info($"{Owner} she screams, volume {_wailNow:0.00}, channels {_wail} and {_roar}.");
    }

    void StepScream(float seconds)
    {
        if (_context is not { } context || _scream is not { } scream) return;
        _wailed += seconds;
        if (_wailed > ScreamPath.Seconds + 1) { Hush(); return; }
        (float wail, float roar) = Gains(context, scream, _wailed);
        float step = Math.Clamp(seconds, 0, .1f) * 6;
        Set(context.Game.Audio, _wail, ref _wailNow, wail, step);
        Set(context.Game.Audio, _roar, ref _roarNow, roar, step);
    }

    static (float Wail, float Roar) Gains(IClientContext context, BearerScream scream, double time)
    {
        if (context.Game.World.GetLocalPlayer() is not { } player) return (Wail * .6f, .02f);
        double dx = player.GridX - scream.X, dy = player.GridY - scream.Y, far = Math.Max(0, 1 - Math.Sqrt(dx * dx + dy * dy) / LightPath.CellsPerMetre / HeardMetres);
        double away = ScreamPath.Away(scream, time, player.GridX, player.GridY) / RoarMetres;
        return ((float)(Wail * far), (float)(Roar * Math.Max(.05, Math.Exp(-away * away))));
    }

    void Hush()
    {
        if (_context is { } context)
            foreach (int channel in (int[])[_wail, _roar])
                if (channel != 0) context.Game.Audio.StopChannel(channel);
        (_scream, _wail, _roar) = (null, 0, 0);
    }

    void OnFrame(float seconds)
    {
        StepScream(seconds);
        if (_context is not { } context || _light is not { } light) return;
        _time += seconds;
        if (_time > LightPath.Seconds + 1) { Silence(); return; }
        (float body, float fire) = Gains(context, light, _time);
        float step = Math.Clamp(seconds, 0, .1f) * 6;   // no clicks: a sixth of a second from silence to full
        Set(context.Game.Audio, _body, ref _bodyNow, body, step);
        Set(context.Game.Audio, _fire, ref _fireNow, fire, step);
        Touch(context, light, step);
    }

    void Touch(IClientContext context, BearerLight light, float step)
    {
        var audio = context.Game.Audio;
        // A hand's breadth further out than in, so the edge of a beam does not switch it on and off.
        _in = _time is >= LightPath.Opens and < LightPath.Shuts && context.Game.World.GetLocalPlayer() is { IsAlive: true } player
            && LightPath.Away(light, _time, player.GridX, player.GridY) <= (_in ? OutMetres : 0);
        if (_in)
        {
            if (_time - _lastIn > AgainSeconds) audio.PlaySoundFile(Files + "touch_strike.ogg", Strike);
            _lastIn = _time;
            if (_burn == 0) _burn = audio.PlaySoundFile(Files + "touch_burn.ogg", _burnNow = .05f, true);
        }
        Set(audio, _burn, ref _burnNow, _in ? Burn : 0, step * 1.5f);
        if (_in || _burn == 0 || _burnNow > .01f) return;
        audio.StopChannel(_burn);
        _burn = 0;
    }

    static void Set(IAudioService audio, int channel, ref float now, float to, float step)
    {
        float next = Math.Clamp(to, now - step, now + step);
        if (channel == 0 || Math.Abs(next - now) < .002f) return;
        audio.SetChannelVolume(channel, now = next);
    }

    static (float Body, float Fire) Gains(IClientContext context, BearerLight light, double time)
    {
        if (context.Game.World.GetLocalPlayer() is not { } player) return (Body * .6f, .02f);
        double dx = player.GridX - light.X, dy = player.GridY - light.Y, far = Math.Max(0, 1 - Math.Sqrt(dx * dx + dy * dy) / LightPath.CellsPerMetre / HeardMetres);
        double away = LightPath.Away(light, time, player.GridX, player.GridY) / NearMetres;
        return ((float)(Body * far), (float)(Fire * Math.Max(.02, Math.Exp(-away * away))));
    }

    void Silence()
    {
        if (_context is { } context)
            foreach (int channel in (int[])[_body, _fire, _burn])
                if (channel != 0) context.Game.Audio.StopChannel(channel);
        (_light, _body, _fire, _burn, _in) = (null, 0, 0, 0, false);
    }
}
