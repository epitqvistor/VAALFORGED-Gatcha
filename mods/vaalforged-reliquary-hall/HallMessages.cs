namespace Vaalytics.Mods.ReliquaryHall;

/// <summary>Server to client: a sound to play now (a file name without its ending, or empty), and where the Reliquary and an open gate hum, in cells of the area; 0 is nowhere.</summary>
public sealed record HallSounds(string Play, int AltarX, int AltarY, int GateX, int GateY);

/// <summary>Client to server, on entering any area: what is to be heard here?</summary>
public sealed record HallAsk;
