namespace Vaalytics.Mods.ReliquaryBoss;

/// <summary>The short sounds of the puppet and the web. Each has a file of its own in the client's payload (art-src/make_puppet.py).</summary>
public enum Cue { ChainTaut, ChainTears, ChainSnaps, WebOut, WebBursts }

/// <summary>Server to client: this sounds now, from this cell.</summary>
public sealed record BearerSound(int X, int Y, Cue Cue);
