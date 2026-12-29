using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace Vaalytics.Mods.PetShopTest.Client;

/// <summary>
/// The Reliquary of the hideout. A click on it (the server half sends ShopState with Event 1) begins a talk: the game darkens, the Reliquary comes
/// close and offers what an NPC of the game would. "Pact Seals" opens the shelves with unopened Seals of three tiers. The server half takes the
/// price and rolls; here its answer is played: the letter comes forward, its wax breaks and the Seal rises out of it.
/// </summary>
public sealed partial class PetShopTestClientMod
{
    const float ShelfW = 214, ShelfH = 306, StepW = 238, ShelfY = 566, LetterY = 122, LetterSizeInCell = 166, SureFor = 4;
    const int RefreshPlace = 99; // among the places, for the second click
    /// <summary>The parts of an opening, in seconds: the letter comes, trembles, its wax breaks, and the Seal has risen.</summary>
    const float Comes = 0.45f, Breaks = 1.15f, Risen = 1.85f;
    static readonly string[] TierNames = ["Magic Seal", "Rare Seal", "Mythical Seal"],
        StallIcons = ["Art/2DItems/Currency/CurrencyRerollRare.dds", "Art/2DItems/Currency/CurrencyModValues.dds"],
        StallPictures = ["stall_shade", "stall_bar", "stall_bar_hover", "stall_icon", "stall_div", "cube_title", "pact_glow", "dot", "seal_text", "plan_text", "stall_letter0", "stall_letter1", "stall_letter2", "stall_leave", "stall_leave_hover",
            "stall_cell", "stall_again", "stall_again_hover", "stall_band", "stall_on", "stall_purse", "stall_packet0", "stall_packet1", "stall_packet2", "seal_tip", "seal_rule", "seal_h1", "seal_h2", "seal_h4", "seal_h5", "stall_seal1", "stall_seal2", "stall_seal3", "stall_seal4", "stall_seal6", "stall_seal7"];
    static readonly uint[] TierColour = [0xFF8888, 0x77FFFF, 0x69C4F0], TierLight = [0xF0966E, 0x5ABEE6, 0x3C8CFF];
    static readonly string[] Sayings =
    [
        "Coin for a sealed promise. You will not know its name until the wax breaks.",
        "Each of these was sworn by something that no longer has a voice. Choose, Exile.",
        "I kept what they left behind. Pay, and I will let one of them speak again.",
    ];
    static readonly Box BarSeals = new(330, 430, 660, 76), BarUpgrades = new(330, 516, 660, 76), BarLeave = new(330, 602, 660, 76), StallLeave = new(40, 102, 134, 60), StallAgain = new(790, 904, 340, 64);

    ShopState? _stall;
    string _saying = "";
    float _talkTime, _talkShown, _stallShown, _stallWait, _stallNoteFor, _sureFor, _opening, _refill = 1;
    int _sure = -1, _wanted = -1, _stallAt; // _wanted: the place on the shelves whose letter is paid for
    SealItem? _won;
    int _wonTier, _stallHeard; // how far the sounds of an opening have come
    string _stallNote = "";
    Movie? _talkMovie;
    Task<FramePack>? _talkPack;
    Task<(byte[] Rgba, int W, int H)>? _stallLoad;
    OverlayTextureHandle _talkCube, _stallBack;
    readonly OverlayTextureHandle[] _orbs = new OverlayTextureHandle[2];
    readonly List<string> _stallOwn = []; // pictures that this window loaded; another may have some already
    readonly List<int> _stallSounds = [];

    static bool IsSound(ShopState? s) => s is { Event: >= 0 and <= 3, Chaos: >= 0, Divine: >= 0, Costs.Length: 3, Shelf.Length: >= 1 and <= 7, Sold: >= 0, Refresh: > 0, Refused: not null } && s.Costs.All(c => c > 0) && s.Shelf.All(t => t is >= 0 and <= 2)
        && s.Place >= 0 && s.Place < s.Shelf.Length && (s.Event != 2 || s.Bought is { Name: not null, Base: not null, Lines: not null, Kind: >= Lesser and <= Flame, Rarity: >= 0 and <= 3 });

    void OnStall(ShopState state)
    {
        if (_context is not { } context || !IsSound(state)) return;
        if (_place is not (Place.Talk or Place.Stall or Place.Tree))
        {
            if (state.Event != 1 || !CanDraw(context)) return;
            if (_place != Place.Closed) Close();
            OpenTalk(context, state);
            return;
        }
        _stall = state; _stallWait = 0;
        if (state.Refused.Length > 0) { Say(state.Refused); _wanted = -1; }
        if (state.Event == 3) { _refill = 0; PlayStall("flip1", 0.7f); }
        if (state is not { Event: 2, Bought: { } bought }) return;
        if (_place != Place.Stall) return; // it was left meanwhile; the Seal is in the inventory
        (_won, _wonTier, _opening, _stallHeard, _stallNoteFor) = (bought, state.Shelf[state.Place], 0, 0, 0);
        _wanted = state.Place;
        PlayStall("flip" + _wonTier, 0.7f);
    }

    void OpenTalk(IClientContext context, ShopState state) => Try(() =>
    {
        _failed = false; _place = Place.Talk; HushHollow();
        _stall = state;
        (_talkTime, _talkShown, _stallShown, _stallWait, _stallNoteFor, _sure, _wanted, _stallAt, _won, _refill) = (0, 0, 0, 0, 0, -1, -1, 0, null, 1);
        _saying = Sayings[_random.Next(Sayings.Length)];
        _stallOwn.AddRange(StallPictures.Where(p => !_pictures.ContainsKey(p)));
        string cube = FileOf("stall_cube.bin"), back = FileOf("stall_back.bin");
        _talkPack = Task.Run(() => new FramePack(cube));
        _stallLoad = Task.Run(() => { FramePack pack = new(back); byte[] rgba = new byte[pack.Width * pack.Height * 4]; pack.Decode(new Jpeg(), 0, rgba); return (rgba, pack.Width, pack.Height); });
        PlayStall("cube_stir", 0.8f);
        context.Logger.Info($"[{Id}] the Reliquary speaks.");
    });

    void CloseStall(IClientContext context)
    {
        if (_stall is null) return;
        _stall = null; _won = null;
        CloseTree();
        DropMovie(ref _talkMovie);
        _cubeEnding.AddRange(new Task?[] { _talkPack, _stallLoad }.OfType<Task>().Where(t => !t.IsCompleted));
        _talkPack = null; _stallLoad = null;
        Drop(ref _talkCube); Drop(ref _stallBack);
        for (int i = 0; i < _orbs.Length; i++) Drop(ref _orbs[i]);
        foreach (string name in _stallOwn.Where(_pictures.ContainsKey)) { OverlayTextureHandle picture = _pictures[name]; Drop(ref picture); _pictures.Remove(name); }
        _stallOwn.Clear();
        foreach (int channel in _stallSounds) context.Game.Audio.StopChannel(channel);
        _stallSounds.Clear();
    }

    void PlayStall(string name, float volume) => _stallSounds.Add(PlayPage(name, volume));

    void Say(string note) { _stallNote = note; _stallNoteFor = 4; PlayStall("pact_back", 0.6f); }

    /// <summary>Escape: from an opened Seal to the shelves, from the shelves to the talk, and out of it.</summary>
    void StallBack()
    {
        if (_won is not null) { EndOpening(); return; }
        if (_place == Place.Stall) { _place = Place.Talk; _talkTime = 1; _sure = -1; } else Close();
    }

    /// <summary>A click during an opening. Those of a double click are not meant for it.</summary>
    void SkipOpening() { if (_opening is > Comes and < Risen or > Risen + 0.35f) EndOpening(); }

    void EndOpening()
    {
        if (_opening < Risen) { _opening = Risen; if (_stallHeard < 2) PlayStall(BreakSound, 0.9f); _stallHeard = 2; return; } // first straight to the Seal
        _won = null; _wanted = -1;
    }

    string BreakSound => _wonTier switch { 0 => "pact_small", 1 => "pact_notable", _ => "pact_mythic" };

    static bool IsSold(ShopState stall, int place) => (stall.Sold & 1 << place) != 0;

    void BuyAt(int place)
    {
        if (_context is not { } context || _stall is not { } stall || _stallWait > 0 || _won is not null || IsSold(stall, place)) return;
        int tier = stall.Shelf[place];
        if ((tier == 2 ? stall.Divine : stall.Chaos) < stall.Costs[tier]) { _sure = -1; Say(tier == 2 ? "Not enough Divine Orbs." : "Not enough Chaos Orbs."); return; }
        if (tier == 2 && _sure != place) { _sure = place; _sureFor = SureFor; return; } // what costs Divine Orbs asks once
        _sure = -1; _wanted = place; _stallWait = 0.001f; _stallNoteFor = 0;
        Send(context, new ShopBuy(place));
    }

    void RefreshShelf()
    {
        if (_context is not { } context || _stall is not { Sold: > 0 } stall || _stallWait > 0 || _won is not null) return;
        if (stall.Divine < stall.Refresh) { _sure = -1; Say("Not enough Divine Orbs."); return; }
        if (_sure != RefreshPlace) { _sure = RefreshPlace; _sureFor = SureFor; return; }
        _sure = -1; _stallWait = 0.001f; _stallNoteFor = 0;
        Send(context, new ShopRefresh());
    }

    // ---- time

    void StepStall(IClientContext context, float seconds)
    {
        if ((_talkPack?.Exception ?? _stallLoad?.Exception) is { } error) { Fail(error.GetBaseException().Message); return; }
        for (int i = 0; i < 2 && _stallAt < StallPictures.Length + _orbs.Length; i++, _stallAt++) // two pictures a frame
            if (_stallAt >= StallPictures.Length) _orbs[_stallAt - StallPictures.Length] = context.Game.Overlay.LoadGameTexture(StallIcons[_stallAt - StallPictures.Length]);
            else Picture(StallPictures[_stallAt]);
        if (_failed) return;
        if (_stallLoad is { IsCompletedSuccessfully: true } load) { _stallBack = context.Game.Overlay.CreateOrUpdateTexture((uint)load.Result.W, (uint)load.Result.H, load.Result.Rgba); _stallLoad = null; }
        if (_talkPack is { IsCompletedSuccessfully: true } pack) { _talkMovie = new([pack.Result], true, _buffers, fps: 30, finish: Join); _talkPack = null; }
        _talkMovie?.Step(seconds, rgba => _talkCube = context.Game.Overlay.CreateOrUpdateTexture((uint)_talkMovie.Width, (uint)_talkMovie.Height / 2, rgba.AsSpan(0, rgba.Length / 2), _talkCube));
        if (_talkMovie?.Error is { } broken) { Fail(broken); return; }

        StepTree(context, seconds);
        if (_failed) return;
        _talkTime += seconds;
        _talkShown = Math.Min(1, _talkShown + seconds / 0.5f);
        _stallShown = Math.Clamp(_stallShown + (_place == Place.Stall && _stallBack.IsValid ? seconds : -seconds) / 0.3f, 0, 1);
        _stallNoteFor = Math.Max(0, _stallNoteFor - seconds);
        _refill = Math.Min(1, _refill + seconds / 0.9f);
        if (_sure >= 0 && (_sureFor -= seconds) <= 0) _sure = -1;
        if (_stallWait > 0 && (_stallWait += seconds) >= AnswerTime) { _stallWait = 0; _wanted = -1; Say("The Reliquary gave no answer."); Send(context, new ShopAsk()); }
        if (_won is null) return;
        _opening += seconds;
        if (_stallHeard == 0 && _opening >= Comes) { _stallHeard = 1; PlayStall("cube_hit", 0.5f); }
        if (_stallHeard == 1 && _opening >= Breaks) { _stallHeard = 2; PlayStall(BreakSound, 0.9f); }
    }

    /// <summary>In the pack the upper half of a picture is its colour, the lower half how opaque it is. Afterwards the upper half has both.</summary>
    static void Join(byte[] rgba)
    {
        int half = rgba.Length / 2;
        for (int i = 0; i < half; i += 4) rgba[i + 3] = rgba[half + i + 1];
    }

    // ---- drawing

    static Fit Whole(IOverlayDraw ui, float width, float height)
    {
        float scale = Math.Min(width / ArtWidth, height / ArtHeight);
        return new(ui, MathF.Round((width - ArtWidth * scale) / 2), MathF.Round((height - ArtHeight * scale) / 2), scale);
    }

    static float Ease(float t) { t = Math.Clamp(t, 0, 1); return 1 - (1 - t) * (1 - t) * (1 - t); }

    Action? DrawStall(IOverlayDraw ui, OverlayCanvasInput mouse, float width, float height)
    {
        if (_stall is not { } stall) return null;
        Fit fit = Whole(ui, width, height);
        float mx = (mouse.MouseX - fit.Left) / fit.Scale, my = (mouse.MouseY - fit.Top) / fit.Scale;
        bool Over(Box b) => mouse.IsHovered && b.Has(mx, my);
        Action? click = null;
        if (_treeShown > 0 || _place == Place.Tree) // the talk goes dark and the tree comes out of it
        {
            if (_treeShown >= 0.5f) click = DrawTree(ui, mouse, width, height); else DrawTalk(ui, fit, _ => false, width, height);
            float dark = 1 - MathF.Abs(2 * _treeShown - 1);
            if (dark > 0.004f) ui.CanvasRect(0, 0, width, height, (uint)(dark * 255) << 24, true);
            return _treeShown >= 1 ? click : null;
        }
        if (_stallShown < 1) click = DrawTalk(ui, fit, Over, width, height);
        return _stallShown > 0 ? DrawShelf(ui, fit, stall, Over, width, height) : click;
    }

    Action? DrawTalk(IOverlayDraw ui, Fit fit, Func<Box, bool> over, float width, float height)
    {
        Action? click = null;
        float dark = Ease(_talkShown);
        if (Picture("stall_shade") is { IsValid: true } shade) ui.CanvasImage(shade, 0, 0, width, height, (uint)(dark * 255) << 24 | 0xFFFFFF, 0, 0, 1, 1);

        // The Reliquary comes out of the dark, with light behind it and ash around it.
        float near = Ease(_talkCube.IsValid ? _talkTime / 0.8f : 0), breath = 0.5f + 0.5f * MathF.Sin(_time * 1.3f), size = 880 * (0.90f + 0.10f * near);
        const float cx = 1400, cy = 510;
        fit.Image(Picture("pact_glow"), cx - 640, cy - 600, 1280, 1200, (0.13f + 0.05f * breath) * near, 0x3C7CC8);
        Motes(fit, new(860, 60, 1060, 900), 0, 45, near * 0.8f, 0x5A9ADC);
        if (_talkCube.IsValid) fit.Image(_talkCube, cx - size / 2, cy - size / 2 + 6 * MathF.Sin(_time * 0.9f), size, size, near);
        Motes(fit, new(860, 60, 1060, 900), 45, 60, near, 0x6CB4F0);

        void Bar(Box b, string text, bool letter, float from, Action action)
        {
            float shown = Ease((_talkTime - from) / 0.35f);
            if (shown <= 0) return;
            bool on = shown > 0.7f && over(b);
            if (on) click = action;
            float x = b.X - 40 * (1 - shown), lit = Lit(b, on), mid = x + b.W / 2;
            fit.Image(Picture("stall_bar"), x, b.Y, b.W, b.H, shown);
            fit.Image(Picture("stall_bar_hover"), x, b.Y, b.W, b.H, shown * lit);
            if (shown < 0.7f) return;
            if (letter) fit.Image(Picture("stall_icon"), b.X + 196, b.Y + 8, 50, 50, 1);
            Caps(fit, text, mid, b.Y + 12, lit > 0.5f ? 0xFFFFFFu : Cream, centred: true);
        }
        Bar(BarSeals, "Pact Seals", true, 0.45f, () => { _place = Place.Stall; PlayStall("flip0", 0.7f); });
        Bar(BarUpgrades, "Upgrades", false, 0.51f, OpenTree);
        Bar(BarLeave, "Goodbye", false, 0.57f, Close);
        if (_stallNoteFor > 0 && _place == Place.Talk) Middle(fit, _stallNote, BarLeave.X + BarLeave.W / 2, 708, 21, Red, Math.Min(1, _stallNoteFor * 2));

        // Who speaks, and what.
        float said = Ease((_talkTime - 0.5f) / 0.5f);
        fit.Image(Picture("cube_title"), 330, 800, 520, 70, said);
        fit.Image(Picture("stall_div"), 330, 866, 620, 6, said);
        string words = _saying[..Math.Clamp((int)((_talkTime - 0.9f) * 48), 0, _saying.Length)];
        float y = 884;
        int left = words.Length;
        foreach (string line in Wrap(_saying, 900, 25)) // the lines are those of the whole, so that no word jumps while it is typed
        {
            if (left <= 0) break;
            Write(fit, line[..Math.Min(left, line.Length)], 332, y, Cream, size: 25);
            left -= line.Length + 1; y += 34;
        }
        if (words.Length < _saying.Length && _talkTime > 0.9f) click ??= () => _talkTime = 60;
        return click;
    }

    /// <summary>Some of the shop's drifting motes, inside a part of the picture.</summary>
    void Motes(Fit fit, Box area, int from, int to, float alpha, uint tint)
    {
        for (int i = from; i < to; i++)
        {
            float[] s = _seeds[i];
            float near = s[4] * s[4] * s[4], u = (s[1] + _time * 0.045f * (0.5f + s[3] * 0.9f + near)) % 1;
            float x = area.X + s[0] * area.W + MathF.Sin(_time * (0.5f + s[2]) + s[0] * 20) * 24, y = area.Y + area.H * (1 - u), size = (1.2f + 2.2f * s[2] + 4 * near) * 4;
            fit.Image(Picture("dot"), x - size / 2, y - size / 2, size, size, alpha * 0.6f * MathF.Sin(MathF.PI * u) * (0.55f + 0.45f * MathF.Sin(_time * 2 * (0.6f + s[2]) + s[3] * 9)), tint);
        }
    }

    /// <summary>Where a place of the shelf lies: all in one row in the middle.</summary>
    static Box PlaceAt(int place, int all) => new(ArtWidth / 2 - ((all - 1) * StepW + ShelfW) / 2 + place * StepW, ShelfY, ShelfW, ShelfH);

    Action? DrawShelf(IOverlayDraw ui, Fit fit, ShopState stall, Func<Box, bool> over, float width, float height)
    {
        float shown = _stallShown;
        const float whole = ArtWidth + 2 * ShopMargin;
        fit.Image(_stallBack, -ShopMargin, 0, whole, ArtHeight, shown);
        if (shown < 0.6f) return null;
        Action? click = null;
        bool free = shown >= 1 && _won is null && _place == Place.Stall;

        // The Reliquary above its wares.
        const float cx = ArtWidth / 2, cy = 372, size = 372;
        fit.Image(Picture("dot"), cx - 420, cy - 330, 840, 660, 0.20f + 0.05f * MathF.Sin(_time * 1.3f), 0x3C7CC8);
        Motes(fit, new(-ShopMargin, 95, whole, ArtHeight - 95), 0, 40, 0.5f, 0x5A9ADC);
        if (_talkCube.IsValid) fit.Image(_talkCube, cx - size / 2, cy - size / 2 + 4 * MathF.Sin(_time * 0.9f), size, size, 1);
        Motes(fit, new(cx - 300, cy - 190, 600, 380), 45, 70, 0.8f, 0x6CB4F0);

        bool back = free && over(StallLeave);
        if (back) click = StallBack;
        fit.Image(Picture("stall_leave"), StallLeave.X, StallLeave.Y, StallLeave.W, StallLeave.H, 1);
        fit.Image(Picture("stall_leave_hover"), StallLeave.X, StallLeave.Y, StallLeave.W, StallLeave.H, Lit(StallLeave, back));

        // The purse.
        for (int i = 0; i < 2; i++)
        {
            float x = 1880 - 156 - 168 * (1 - i);
            fit.Image(Picture("stall_purse"), x, 108, 156, 48, 1);
            if (_orbs[i].IsValid) fit.Image(_orbs[i], x + 16, 108, 48, 48, 1);
            string has = Short(i == 0 ? stall.Chaos : stall.Divine);
            Write(fit, has, x + 144 - WidthOf(has, 24), 116, 0xFFFFFF, size: 24);
        }

        for (int place = 0; place < stall.Shelf.Length; place++)
        {
            int tier = stall.Shelf[place], chosen = place;
            Box b = PlaceAt(place, stall.Shelf.Length);
            bool sold = IsSold(stall, place), at = free && !sold && _stallWait == 0 && over(b);
            if (at) click = () => BuyAt(chosen);
            float lit = Lit(b, at), asked = _sure == place ? 1 : 0, mid = b.X + ShelfW / 2, letter = LetterSizeInCell * (1 + 0.06f * lit);
            float come = Ease(_refill * 1.9f - place * 0.13f); // a new shelf is laid out from the left
            fit.Image(Picture("stall_cell"), b.X, b.Y, ShelfW, ShelfH, 1, sold ? 0x8C8C8Cu : 0xFFFFFFu);
            if (!sold)
            {
                float pulse = tier == 2 ? 0.24f + 0.09f * MathF.Sin(_time * 1.6f + place) : 0.12f, shake = _wanted == place ? 2.5f * MathF.Sin(_time * 55) : 0;
                fit.Image(Picture("dot"), mid - 130, b.Y + LetterY - 130, 260, 260, (pulse + 0.18f * lit) * come, TierLight[tier]);
                fit.Image(Picture("stall_letter" + tier), mid - letter / 2 + shake, b.Y + LetterY - letter / 2 - 6 * lit + 26 * (1 - come), letter, letter, come);
            }
            else if (_wanted != place || _won is null) fit.Image(Picture("stall_letter" + tier), mid - letter / 2, b.Y + LetterY - letter / 2, letter, letter, 0.5f, 0x3A3A3A);
            Caps(fit, TierNames[tier], mid, b.Y + 206, sold ? 0x5A6A72 : TierColour[tier], size: 23, most: ShelfW - 32, centred: true);
            if (sold)
            {
                fit.Image(Picture("stall_band"), b.X + 21, b.Y + LetterY - 27, ShelfW - 42, 54, 1);
                Caps(fit, "Out of Stock", mid, b.Y + LetterY - 19, 0xA9BECB, size: 23, centred: true);
            }
            if (asked > 0) { const string again = "Click again to buy"; Write(fit, again, mid - WidthOf(again, 19) / 2, b.Y + 257, 0xFFFFFF, size: 19); }
            else Cost(mid, b.Y + 251, stall.Costs[tier], tier == 2 ? 1 : 0, sold);
            fit.Image(Picture("stall_on"), b.X, b.Y, ShelfW, ShelfH, Math.Max(lit, asked));
        }

        // A full shelf again. Not under the words of an opening.
        if (_won is null)
        {
            bool can = stall.Sold != 0, press = free && can && _stallWait == 0 && over(StallAgain);
            if (press) click = RefreshShelf;
            float warm = Lit(StallAgain, press), middle = StallAgain.X + StallAgain.W / 2;
            fit.Image(Picture("stall_again"), StallAgain.X, StallAgain.Y, StallAgain.W, StallAgain.H, 1, can ? 0xFFFFFFu : 0x707070u);
            fit.Image(Picture("stall_again_hover"), StallAgain.X, StallAgain.Y, StallAgain.W, StallAgain.H, warm);
            uint words = !can ? 0x5A6A72 : warm > 0.5f ? 0xFFFFFFu : 0x9DCFE8;
            if (_sure == RefreshPlace) Caps(fit, "Click again to refresh", middle, StallAgain.Y + 14, 0xFFFFFF, size: 24, centred: true);
            else { Caps(fit, "Refresh", middle - 38, StallAgain.Y + 14, words, size: 25, centred: true); Cost(middle + 62, StallAgain.Y + 13, stall.Refresh, 1, !can); }

            string under = _stallNoteFor > 0 ? _stallNote : "Each Seal is sold once. What is inside is decided when you pay.";
            Write(fit, under, ArtWidth / 2 - WidthOf(under, 21) / 2, 986, _stallNoteFor > 0 ? Red : Pale, _stallNoteFor > 0 ? Math.Min(1, _stallNoteFor * 2) : 1, size: 21);
        }
        if (_won is { } won) { DrawOpening(ui, fit, won, stall.Shelf.Length, width, height); return shown >= 1 ? SkipOpening : null; }
        return click;

        // An orb and how many of it, in the middle of x; red when the character has fewer.
        void Cost(float x, float y, int cost, int orb, bool dull)
        {
            string text = cost.ToString();
            float left = x - (38 + WidthOf(text, 25)) / 2;
            if (_orbs[orb].IsValid) fit.Image(_orbs[orb], left - 3, y - 2, 38, 38, dull ? 0.4f : 1);
            Write(fit, text, left + 38, y + 1, dull ? 0x5A6A72 : (orb == 1 ? stall.Divine : stall.Chaos) >= cost ? 0xFFFFFFu : Red, size: 25);
        }
    }

    static string Short(int n) => n < 100_000 ? n.ToString() : n < 10_000_000 ? $"{n / 1000}k" : $"{n / 1_000_000}m";

    /// <summary>The letter comes from its shelf, trembles, its wax breaks and the halves part; the Seal rises between them.</summary>
    void DrawOpening(IOverlayDraw ui, Fit fit, SealItem won, int all, float width, float height)
    {
        float t = _opening, come = Ease(t / Comes), rise = Ease((t - Breaks) / (Risen - Breaks)), part = Ease((t - Breaks) / 0.9f);
        uint light = TierLight[_wonTier];
        if (Picture("stall_shade") is { IsValid: true } shade) for (int i = 0; i < 2; i++) ui.CanvasImage(shade, 0, 0, width, height, (uint)(come * 235) << 24 | 0xFFFFFF, 0, 0, 1, 1);

        // It moves aside once the text of the Seal comes.
        const float cy = 500;
        Box from = PlaceAt(Math.Max(0, _wanted), all);
        float cx = 960 - 210 * Ease((t - Breaks - 0.35f) / 0.5f);
        float x = from.X + ShelfW / 2, y = from.Y + LetterY, size = LetterSizeInCell + (430 - LetterSizeInCell) * come;
        x += (cx - x) * come; y += (cy - y) * come;
        float strain = Math.Clamp((t - Comes) / (Breaks - Comes), 0, 1), shake = t < Breaks ? strain * strain * 7 : 0, dx = shake * MathF.Sin(t * 71), dy = shake * MathF.Sin(t * 89 + 1);
        fit.Image(Picture("dot"), x - size * 1.2f, y - size * 1.2f, size * 2.4f, size * 2.4f, 0.12f * come + 0.45f * strain * (1 - rise) + 0.26f * rise + 0.04f * MathF.Sin(_time * 1.9f), light);
        if (t < Breaks) { fit.Image(Picture("stall_packet" + _wonTier), x - size / 2 + dx, y - size / 2 + dy, size, size, 1); return; }

        // The halves of the letter, up and down.
        float fade = 1 - part;
        OverlayTextureHandle letter = Picture("stall_packet" + _wonTier);
        fit.Image(letter, x - size / 2, y - size / 2 - 150 * part, size, size / 2, fade, 0xFFFFFF, 0, 0, 1, 0.5f);
        fit.Image(letter, x - size / 2, y + 170 * part, size, size / 2, fade, 0xFFFFFF, 0, 0.5f, 1, 1);
        // A short flare, as of a candle that catches: warm in the middle, the tier's colour around it.
        float flare = Math.Clamp((t - Breaks) / 0.55f, 0, 1), out1 = 520 + 620 * MathF.Sqrt(flare), dim = (1 - flare) * (1 - flare);
        fit.Image(Picture("dot"), x - out1 / 2, y - out1 / 2, out1, out1, 0.55f * dim, light);
        fit.Image(Picture("dot"), x - out1 * 0.28f, y - out1 * 0.28f, out1 * 0.56f, out1 * 0.56f, 0.75f * dim, 0xBCE4FF);
        for (int i = 0; i < 70; i++) // crumbs of wax and sparks
        {
            float[] s = _seeds[i];
            float life = 0.6f + s[2] * 0.7f, k = (t - Breaks) / life;
            if (k >= 1) continue;
            float a = s[0] * MathF.Tau, far = (90 + 300 * s[1]) * Ease(k), px = x + MathF.Cos(a) * far, py = y + MathF.Sin(a) * far * 0.8f + 190 * k * k, crumb = (2 + 4 * s[3] * s[3]) * 3;
            fit.Image(Picture("dot"), px - crumb / 2, py - crumb / 2, crumb, crumb, 1 - k * k, i % 3 == 0 ? 0xA8D8FF : light);
        }

        float seal = 380 * (0.55f + 0.45f * rise);
        fit.Image(Picture("stall_seal" + WaxOf(won)), x - seal / 2, y - seal / 2 + 40 * (1 - rise) + 4 * MathF.Sin(_time * 1.2f), seal, seal, Math.Min(1, rise * 1.6f));
        Motes(fit, new(x - 330, y - 330, 660, 660), 50, 90, rise, light);
        if (t < Risen) return;
        DrawSealTip(fit, won, x + 230, x + 230, cy, "", "");
        const string where = "It is in your inventory.", next = "Click to continue";
        Write(fit, where, 960 - WidthOf(where, 22) / 2, 930, Cream, Math.Min(1, (t - Risen) * 3), size: 22);
        Write(fit, next, 960 - WidthOf(next, 19) / 2, 962, Pale, Math.Min(1, (t - Risen) * 3), size: 19);
    }
}
