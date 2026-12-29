using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace Vaalytics.Mods.ReliquaryHall.Client;

/// <summary>
/// The sounds of the Reliquary and the gate. The game plays only its own sounds from model files, so the server half says what happens and this
/// one plays our files: quieter from further away, and the two hums fade in, follow the player and fade out.
/// </summary>
internal sealed class HallVoices : IDisposable
{
    const string Files = "Audio/Mods/vaalforged-reliquary-hall/";
    /// <summary>Cells: a sound of the opening is heard in the whole hall and never softer than <see cref="Least"/>; a hum ends at its own distance.</summary>
    const float Heard = 260, Least = .35f, Loud = .85f;

    sealed class Hum(string file, float volume, float reach)
    {
        internal readonly string File = file;
        internal readonly float Volume = volume, Reach = reach;
        internal int X, Y, Channel;
        internal float Now;
    }

    readonly IClientContext _context;
    readonly Hum _altar = new("reliquary_hum", .34f, 120), _gate = new("gate_hum", .50f, 150);
    readonly List<int> _playing = [];

    internal HallVoices(IClientContext context)
    {
        _context = context;
        context.TrackDisposable(context.Net.OnGameThread<HallSounds>(OnSounds));
        context.Game.Lifecycle.AreaEntered += OnEntered;
        context.Game.Lifecycle.AreaLeft += OnLeft;
        context.Game.Frame += OnFrame;
    }

    public void Dispose()
    {
        _context.Game.Lifecycle.AreaEntered -= OnEntered;
        _context.Game.Lifecycle.AreaLeft -= OnLeft;
        _context.Game.Frame -= OnFrame;
        Silence();
    }

    void OnEntered(AreaEventArgs area) => Ask();
    void OnLeft(string area) => Silence();

    /// <summary>What sounds in this area?</summary>
    internal void Ask()
    {
        if (_context.Game.Lifecycle.IsConnected) _context.Net.Send(new HallAsk());
    }

    void OnSounds(HallSounds now)
    {
        (_altar.X, _altar.Y, _gate.X, _gate.Y) = (now.AltarX, now.AltarY, now.GateX, now.GateY);
        if (now.Play is not ("reliquary_open" or "gate_open" or "gate_close" or "gate_voice")) return;
        float gain = Loud * Math.Max(Least, 1 - Away(_altar.X, _altar.Y) / Heard);
        _playing.RemoveAll(c => !_context.Game.Audio.IsChannelPlaying(c));
        int channel = _context.Game.Audio.PlaySoundFile($"{Files}{now.Play}.ogg", gain);
        if (channel != 0) _playing.Add(channel);
        _context.Logger.Info($"[vaalforged-reliquary-hall] sound {now.Play}, volume {gain:0.00}, channel {channel}.");
    }

    void OnFrame(float seconds)
    {
        Follow(_altar, seconds);
        Follow(_gate, seconds);
    }

    void Follow(Hum hum, float seconds)
    {
        if (hum.X == 0 && hum.Channel == 0) return;
        float near = hum.X == 0 ? 0 : Math.Max(0, 1 - Away(hum.X, hum.Y) / hum.Reach), to = hum.Volume * near * near;
        float step = Math.Clamp(seconds, 0, .1f) * .5f, now = hum.Now < to ? Math.Min(to, hum.Now + step) : Math.Max(to, hum.Now - step);
        IAudioService audio = _context.Game.Audio;
        if (now <= .002f)
        {
            if (hum.Channel != 0) audio.StopChannel(hum.Channel);
            (hum.Channel, hum.Now) = (0, now);
            return;
        }
        if (hum.Channel == 0) hum.Channel = audio.PlaySoundFile($"{Files}{hum.File}.ogg", now, loop: true);
        else if (Math.Abs(now - hum.Now) > .0005f) audio.SetChannelVolume(hum.Channel, now);
        hum.Now = now;
    }

    /// <summary>Cells between the player and a place; 0 while the player is not known.</summary>
    float Away(int x, int y) => x != 0 && _context.Game.World.GetLocalPlayer() is { } player ? MathF.Sqrt(MathF.Pow(player.GridX - x, 2) + MathF.Pow(player.GridY - y, 2)) : 0;

    void Silence()
    {
        foreach (int channel in _playing) _context.Game.Audio.StopChannel(channel);
        _playing.Clear();
        foreach (Hum hum in (Hum[])[_altar, _gate])
        {
            if (hum.Channel != 0) _context.Game.Audio.StopChannel(hum.Channel);
            (hum.X, hum.Y, hum.Channel, hum.Now) = (0, 0, 0, 0);
        }
    }
}
