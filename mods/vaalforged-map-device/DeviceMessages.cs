namespace Vaalytics.Mods.MapDevice;

/// <summary>
/// Server to client: how the player's mapping stands, and what to do with the window. <paramref name="Say"/>: "window" opens it (the device was clicked), "lands" and "tree" open it from anywhere, "state" and
/// "here" only bring the news, "opened" when the portals stand, "stock" when the ordinary device window comes instead, "off" when our device is switched off, or else the reason why something was refused.
/// </summary>
/// <param name="Face">The Face worn, 0 to 7.</param>
/// <param name="Beaten">For each of the eight Faces: whether every land has its twelve maps.</param>
/// <param name="Have">For each land on this Face: maps completed, up to twelve.</param>
/// <param name="Done">For each land on this Face: one bit for each map that was completed.</param>
/// <param name="Cards">For each of the 48 maps: the card that lies on it, or "".</param>
/// <param name="Uses">For each of the 48 maps: how many maps the card still lasts.</param>
/// <param name="Deck">The cards that may be dealt.</param>
/// <param name="Deals">Deals ready.</param>
/// <param name="Steps">Maps completed towards the next deal.</param>
/// <param name="Fresh">For each land: the map a Mythic card was just dealt to, or -1.</param>
/// <param name="Road">Whether the Road of Seven Faces is on this server.</param>
/// <param name="Keys">What the player holds for the Thresholds and the Nightmare Maps.</param>
/// <param name="Tree">The nodes taken in The Eight Roads.</param>
/// <param name="Points">Points earned for it, spent ones too.</param>
/// <param name="Last">The land where the last card was played, or -1.</param>
/// <param name="Swapped">One bit for each land whose cards had their exchange.</param>
/// <param name="Bare">Maps without a card that counted twice towards the next deal.</param>
/// <param name="Here">Whether the player stands at the device, where portals can be opened.</param>
public sealed record DeviceMenu(string Say, int Face, bool[] Beaten, int[] Have, int[] Done, string[] Cards, int[] Uses, string[] Deck, int Deals, int Steps, int[] Fresh, bool Road, DeviceKeys Keys, int[] Tree, int Points, bool Here, int Last = -1, int Swapped = 0, int Bare = 0);

/// <summary>
/// Client to server. <paramref name="Do"/>: "open" (A the map, 48 the Road; B the tier; C who watches it, 0 for nobody), "face" (A the Face), "deal" (A the land), "swap" (A the map whose card is exchanged), "seen" (A the land whose Mythic card
/// was shown), "deck" (<paramref name="Deck"/>), "way" (A the land, B the fight behind its Threshold, C 1 for its uber fight), "night" (A the Nightmare Map), "stock" (the game's ordinary map device window),
/// "lands" and "tree" (the menu, from anywhere), "take" (<paramref name="Tree"/>: all nodes that shall be taken from now on).
/// </summary>
public sealed record DeviceAsk(string Do, int A, int B, int C, string[] Deck, int[] Tree);
