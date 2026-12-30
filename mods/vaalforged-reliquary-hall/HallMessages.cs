namespace Vaalytics.Mods.ReliquaryHall;

/// <summary>Server to client: a sound to play now (a file name without its ending, or empty), and where the Reliquary and an open gate hum, in cells of the area; 0 is nowhere.</summary>
public sealed record HallSounds(string Play, int AltarX, int AltarY, int GateX, int GateY);

/// <summary>Client to server, on entering any area: what is to be heard here?</summary>
public sealed record HallAsk;

/// <summary>Client to server: the mouse has come upon the Reliquary; how many fragments has the player?</summary>
public sealed record HallLook;

/// <summary>
/// Server to client: the state of the offering. <paramref name="Say"/> is empty for the numbers alone, "window" to open the window, "opened" when the
/// fragments were taken, or else the reason why they were not. <paramref name="Left"/>: entries left of an open gate, 0 when it is closed.
/// </summary>
public sealed record HallOffering(string Say, int Left, int UpperLeft, int UpperRight, int LowerLeft, int LowerRight);

/// <summary>Client to server: the button was pressed with these fragments in the four places (0 to 3 in the order of <see cref="HallOffering"/>).</summary>
public sealed record HallOffer(int UpperLeft, int UpperRight, int LowerLeft, int LowerRight);
