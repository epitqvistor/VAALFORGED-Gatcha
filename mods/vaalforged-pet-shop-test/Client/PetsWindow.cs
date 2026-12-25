using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace Vaalytics.Mods.PetShopTest.Client;

/// <summary>
/// The My Pets window: three battle slots and three drop slots on the left, the chosen pet alive in the middle, its level
/// bonuses on the right. Change swaps the slots for a list of the pets of that kind. The drop pets are kept
/// in plans (PetPlans.cs), the rest of the choice lasts until the game closes; the pets that have a walking model walk beside the character, and the Withering Drake's bonuses work (server half); no other pet gives one yet.
/// </summary>
public sealed partial class PetShopTestClientMod
{
    const int DropSlots = 3, Slots = Companions.Slots;
    const float LeftX = 40, LeftY = 124, CellW = 141, CellH = 195, RightX = 1246, RightY = 88, RowY = 234, RowH = 42;
    static readonly int[] CopiesForLevel = [1, 2, 4, 7, 11, 16];

    static readonly Box PetsClose = new(40, 36, 134, 66), PetsShop = new(355, 39, 186, 60), EffectsButton = new(LeftX + 130, LeftY + 664, 240, 60);
    static Box Slot(int i) => new(LeftX + 24 + 156 * (i % 3), LeftY + (i < DropSlots ? 387 : 75), CellW, CellH);
    static Box Cell(int i, int columns) => new(LeftX + 24 + 156 * (i % columns), LeftY + 75 + 201 * (i / columns), CellW, CellH);

    readonly int[] _slots = [2, 3, 0, 12, 13, 14], _copies = [.. Pets.Select(_ => 1)]; // this test starts with one copy of every pet
    int _slot, _shown = -1;            // the chosen slot, and the pet in the middle (-1: none)
    bool _list, _effects, _fromShop;
    int _wordPet = -1;                 // in the list of all effects: whose word is open
    bool _word;                        // the window that explains the pet's main buff is open
    float _petTime, _shift, _shiftBefore; // the previews have their pet left of the middle, so here they are drawn further right
    Task<FramePack>? _petPack;

    int LevelOf(int pet) => CopiesForLevel.Count(n => _copies[pet] >= n);
    static (int Pet, string Name, int Loop) PreviewOf(int pet) => Previews.First(p => p.Pet == pet);
    static bool HasPreview(int pet) => Array.Exists(Previews, p => p.Pet == pet);
    static bool InList(int slot, int pet) => IsBattle(pet) == slot >= DropSlots;

    void OpenPets(bool fromShop)
    {
        if (_context is not { } context || (_place != Place.Closed && !fromShop) || !CanDraw(context)) return;
        Try(() =>
        {
            _failed = false; _fromShop = fromShop;
            ClosePlanWindows();
            _place = Place.Pets; _list = _effects = false;
            _slot = Math.Max(0, Array.FindIndex(_slots, p => p >= 0));
            _shown = -2;
            ChooseSlot(_slot);
        });
    }

    void ChooseSlot(int slot)
    {
        _slot = slot; _effects = false;
        _list = _slots[slot] < 0;
        ShowPet(_slots[slot]);
    }

    /// <summary>Puts a pet in the middle: a legendary one with its entrance and sound, another one as its card on the table.</summary>
    void ShowPet(int pet)
    {
        if (pet == _shown) return;
        _word = false;
        bool wasTable = !HasPreview(_shown) && _shown != -2;
        _shown = pet; _petTime = 0;
        if (!HasPreview(pet)) { if (!wasTable) PlayPet(Pack("table"), 0, 0); return; }
        (_, string name, int loop) = PreviewOf(pet);
        if (_packs.TryGetValue(name, out FramePack? ready)) PlayPet(ready, loop, 200);
        else LoadPreview(name);
    }

    /// <summary>Reads a preview of 100 to 300 MB away from the game's thread; <see cref="FinishPetPack"/> then shows what is wanted by that time.</summary>
    void LoadPreview(string name)
    {
        if (_petPack is not null) return;
        string path = FileOf(name + ".bin");
        _petPack = Task.Run(() => new FramePack(path));
        _petPackName = name;
    }

    string _petPackName = "";

    void FinishPetPack()
    {
        if (_petPack is not { IsCompleted: true } task) return;
        _petPack = null;
        if (task.Exception is { } error) { Fail(error.GetBaseException().Message); return; }
        foreach ((_, string name, _) in Previews) _packs.Remove(name); // one at a time; a running movie keeps its own until it ends
        _packs[_petPackName] = task.Result;
        if (_place == Place.Preview && _playing < 0) { ShowPreview(); return; }
        if (_place == Place.Pets && HasPreview(_shown)) ShowAgain(); // the player may have chosen another pet meanwhile
    }

    void ShowAgain()
    {
        int pet = _shown; _shown = -2;
        ShowPet(pet);
    }

    void PlayPet(FramePack pack, int loop, float shift)
    {
        Play(new Movie([pack], true, _buffers, loop, FpsOf(_shown)));
        (_shiftBefore, _shift) = (_shift, shift);
        _playing = HasPreview(_shown) ? _shown : -1;
        _slowest = 0; _upload = 0; _uploads = 0;
    }

    /// <summary>Only in this test: a click on the ring of a battle pet goes to its next level, and from the last back to the first, to try every bonus.</summary>
    void NextLevel(int pet)
    {
        _copies[pet] = CopiesForLevel[LevelOf(pet) % CopiesForLevel.Length];
        _tell = true; _word = false;
        PactSound("small", 0.5f);
    }

    void Equip(int pet)
    {
        int worn = Array.IndexOf(_slots, pet);
        if (worn >= 0) _slots[worn] = -1; else _slots[_slot] = pet;
        _tell = true;
        KeepPlan();
        if (worn < 0 && Companions.TypeOf(pet) is null)
            _context?.Game.Toasts.Show(Pets[pet], "This pet does not walk beside you yet.", ToastSeverity.Info);
        _list = worn >= 0; // after taking a pet off, the list stays open to choose another
        if (worn >= 0) _slot = worn;
    }

    bool _tell; // the server has yet to hear which pets are equipped, or of a new level or passive

    /// <summary>Tells the server half the equipped pets, their levels and passives: once per area, and after every change.</summary>
    void TellWorn(IClientContext context, float seconds)
    {
        if (WaitsForPlans(context, seconds)) return;
        if (!_tell || !context.Net.IsHandshakeComplete || context.Game.Lifecycle.CurrentAreaId is null) return;
        _tell = false;
        Send(context, new PetsWorn([.. _slots], [.. _slots.Select(p => p < 0 ? 1 : LevelOf(p))], [.. _slots.Select(p => IsBattle(p) ? _pact[p] : 0)]));
    }

    void OnAreaEntered(AreaEventArgs _) { _ask = true; _tell = false; } // the answer, or the end of the wait for it, sets _tell

    void PetsBack()
    {
        if (PlansBack()) return;
        if (_word) { _word = false; return; }
        if (_effects) { _effects = false; return; }
        if (_list && _slots.Any(p => p >= 0))
        {
            _list = false;
            if (_slots[_slot] < 0) _slot = Array.FindIndex(_slots, p => p >= 0);
            ShowPet(_slots[_slot]);
            return;
        }
        if (!_fromShop) { Close(); return; }
        BackToShop();
    }

    void PetsToShop()
    {
        StopMovie();
        if (_shop.IsValid) { BackToShop(); return; }
        _place = Place.Closed;
        Open();
    }

    Action? DrawPets(IOverlayDraw ui, OverlayCanvasInput mouse, float width, float height)
    {
        if (!_naming && !_auto) return DrawPetPanels(ui, mouse, width, height);
        DrawPetPanels(ui, mouse with { IsHovered = false }, width, height);
        return DrawPlanWindow(ui, mouse, width, height);
    }

    Action? DrawPetPanels(IOverlayDraw ui, OverlayCanvasInput mouse, float width, float height)
    {
        Fit fit = Cinema(ui, width, height);
        fit.Image(_before, _shiftBefore, 0, ArtWidth, ArtHeight, 1 - _fade * 2);
        fit.Image(_picture, _shift, 0, ArtWidth, ArtHeight, _before.IsValid ? _fade * 2 - 1 : _fade);
        if (_shown >= 0 && !HasPreview(_shown))
        {
            float t = Math.Clamp((_petTime - 0.1f) / 0.45f, 0, 1), ease = 1 - MathF.Pow(1 - t, 3), sway = 5 * MathF.Sin(_petTime * 1.1f);
            fit.Image(Picture("pets_card" + _shown), 893 - 248, 540 - 378 + 40 * (1 - ease) + sway, 495, 755, ease * _fade);
        }
        fit.Image(Picture("pets_shade"), 0, 0, 600, ArtHeight, 1); // hides the left edge of the shifted preview

        Fit whole = fit;
        float mx = 0, my = 0;
        // From here on everything is drawn, and the mouse is read, in the shrunk coordinates of one side of the window.
        void Side(float x, float y)
        {
            fit = Shrink(whole, x, y);
            mx = (mouse.MouseX - fit.Left) / fit.Scale; my = (mouse.MouseY - fit.Top) / fit.Scale;
        }
        Side(PanelsLeft, PanelsTop);
        bool Over(Box b) => mouse.IsHovered && b.Has(mx, my);
        Action? click = null;
        void Button(string name, Box b, Action action, string prefix = "pets_")
        {
            bool over = Over(b);
            if (over) click = action;
            fit.Image(Picture(prefix + name), b.X, b.Y, b.W, b.H, 1);
            fit.Image(Picture(prefix + name + "_hover"), b.X, b.Y, b.W, b.H, Lit(b, over));
        }
        void PetCell(int pet, Box b, bool chosen, bool worn, Action action)
        {
            bool over = Over(b);
            if (over) click = action;
            fit.Image(Picture("pets_cell" + pet), b.X, b.Y, b.W, b.H, 1);
            fit.Image(Picture("pets_veil"), b.X, b.Y, b.W, b.H, 0.10f * Lit(b, over && !chosen));
            if (worn) fit.Image(Picture("pets_worn"), b.X + 2, b.Y + 6, 96, 27, 1);
            fit.Image(Picture("pets_lv" + LevelOf(pet)), b.X + b.W - 46, b.Y + b.H - 86, 42, 42, 1);
            if (chosen) fit.Image(Picture("pets_sel"), b.X - 9, b.Y - 9, 159, 213, 1);
        }

        Button("close", PetsClose, () => { if (_fromShop) BackToShop(); else Close(); }, "");
        fit.Image(Picture("pets_title"), 190, 34, 300, 66, 1);
        Button("shop", PetsShop, PetsToShop);
        if (_list)
        {
            int columns = _slot < DropSlots ? 4 : 3; // four rows fit: sixteen drop pets
            fit.Image(Picture(_slot < DropSlots ? "pets_list" : "pets_list_battle"), LeftX, LeftY, columns == 4 ? 657 : 501, 891, 1);
            int at = 0;
            for (int i = 0; i < Pets.Length; i++)
            {
                int pet = i;
                if (InList(_slot, pet)) PetCell(pet, Cell(at++, columns), pet == _shown, _slots.Contains(pet), () => Try(() => ShowPet(pet)));
            }
        }
        else
        {
            fit.Image(Picture("pets_slots"), LeftX, LeftY, 501, 746, 1);
            for (int i = 0; i < Slots; i++)
            {
                int slot = i; Box b = Slot(i);
                void Choose() => Try(() => ChooseSlot(slot));
                if (_slots[i] >= 0) { PetCell(_slots[i], b, i == _slot, false, Choose); continue; }
                bool over = Over(b);
                if (over) click = Choose;
                fit.Image(Picture("pets_veil"), b.X, b.Y, b.W, b.H, 0.10f * Lit(b, over));
            }
            click = DrawEmblem(fit, mouse.IsHovered, mx, my) ?? click;
            Button("effects", EffectsButton, () => _effects = !_effects);
            click = DrawPlanBar(fit, mouse.IsHovered, mx, my) ?? click;
            fit.Image(Picture("pets_note"), LeftX + 4, LeftY + 760, 480, 60, 1);
            if (_planList)
            {
                Action chosen = DrawPlanList(fit, mouse.IsHovered, mx, my);
                mouse = mouse with { IsHovered = false }; // the list keeps the mouse until it closes
                DrawRight();
                return chosen;
            }
        }

        return DrawRight();

        Action? DrawRight()
        {
            Side(PanelsRight, RightTop);
            if (_effects) { click = DrawEffects(fit, mouse) ?? click; Button("back2", new(RightX + 441, RightY + 903, 186, 60), PetsBack); return click; }
            if (_shown < 0) return click;
            int level = LevelOf(_shown);
            click = DrawPetText(fit, mouse, _shown, level) ?? click;
            float right = RightX + 627, y = RightY + HighOf(_shown) + 12;
            int shown = _shown;
            Box ring = new(RightX + 30, RightY + 24, 96, 96);
            if (IsBattle(shown))
            {
                bool over = mouse.IsHovered && ring.Has((mouse.MouseX - fit.Left) / fit.Scale, (mouse.MouseY - fit.Top) / fit.Scale);
                fit.Image(Picture("dot"), ring.X - 14, ring.Y - 14, ring.W + 28, ring.H + 28, 0.3f * Lit(ring, over), 0x6FD8FF);
                if (over) click = () => NextLevel(shown);
            }
            if (_list)
            {
                Button(_slots.Contains(shown) ? "unequip" : "equip", new(right - 186, y, 186, 60), () => Equip(shown));
                if (_slots.Any(p => p >= 0)) Button("back2", new(right - 384, y, 186, 60), PetsBack);
            }
            else
            {
                Button("change", new(right - 186, y, 186, 60), () => _list = true);
                Button("unequip", new(right - 384, y, 186, 60), () => Equip(shown));
            }
            return click;
            }
        }

        const float TextHigh = 621, SecondLine = 30;

        /// <summary>A battle pet at the last level, whose reward takes two lines: the second is the skill it grants.</summary>
        bool AtLast(int pet) => IsBattle(pet) && LevelOf(pet) == CopiesForLevel.Length;
        static float HighOf(int pet) => TextHigh + (IsBattle(pet) ? SecondLine : 0) + MoreLines(pet);

    /// <summary>The Thornbound Bride's effect takes five lines instead of one.</summary>
    static float MoreLines(int pet) => pet == Companions.ThornboundBride ? 4 * SecondLine : 0;
        float RewardRows(int pet) => RowH * LevelOf(pet) + (AtLast(pet) ? SecondLine : 0) + MoreLines(pet);

        /// <summary>A pet's text, in My Pets and in the shop's preview: its level in the ring, the effect and the reached rewards lit, the rest dim.</summary>
        Action? DrawPetText(Fit fit, OverlayCanvasInput mouse, int pet, int level, float alpha = 1)
        {
            float high = HighOf(pet), lit = level == CopiesForLevel.Length ? high : 384 + MoreLines(pet) + RowH * (level - 1);
            Slice(fit, "pets_p" + pet + "_on", RightX, RightY, 1, 0, lit, high, alpha);
            Slice(fit, "pets_p" + pet, RightX, RightY + lit, 1, lit, high - lit, high, alpha);
            fit.Image(Picture("pets_seal" + level), RightX + 30, RightY + 24, 96, 96, alpha);
            return IsBattle(pet) ? DrawWord(fit, mouse, pet, "word_big", RightX + 80, RightY + 283, WordWide(pet, true), RightX - 490, RightY + 198, alpha: alpha) : null;
        }

        /// <summary>A strip of a pet's panel, from <paramref name="from"/> down, drawn at a scale.</summary>
        void Slice(Fit fit, string name, float x, float y, float scale, float from, float h, float all = 522, float alpha = 1) =>
            fit.Image(Picture(name), x, y, 627 * scale, h * scale, alpha, 0xFFFFFF, 0, from / all, 1, (from + h) / all);

        /// <summary>The window's text: levels that change the buff have their own.</summary>
        string WordBox(int pet)
        {
            int level = LevelOf(pet);
            return Own(pet, level == 6 || level == 5 && pet != Companions.WitheringDrake ? "word_box" + level : "word_box");
        }

        /// <summary>A picture that every battle pet has its own of; those of a pet other than the drake end with its number.</summary>
        static string Own(int pet, string name) => pet == Companions.WitheringDrake || !IsBattle(pet) ? name : $"{name}_{pet}";

        /// <summary>How wide the pet's buff word is, in the pet's text or in the smaller panel of the Pact Page.</summary>
        static float WordWide(int pet, bool big) => pet switch { Companions.BladeforgedLion => big ? 140 : 111, Companions.BulwarkTortoise => big ? 141 : 112, _ => big ? 89 : 71 };

        /// <summary>
        /// The name of the pet's main buff in a text: it lights up under the mouse, and a click opens or closes the window that says what the buff does.
        /// A click anywhere else closes it too.
        /// </summary>
        Action? DrawWord(Fit fit, OverlayCanvasInput mouse, int pet, string word, float x, float y, float w, float boxX, float boxY, float scale = 1, uint rgb = 0xFFFFFF, float alpha = 1)
        {
            Box b = new(x - 4, y - 3, w * scale + 8, 34 * scale);
            bool over = mouse.IsHovered && b.Has((mouse.MouseX - fit.Left) / fit.Scale, (mouse.MouseY - fit.Top) / fit.Scale);
            bool big = word == "word_big";
            float lit = _word ? 1 : Lit(b, over), wide = (pet == Companions.WitheringDrake ? big ? 150 : 120 : big ? 200 : 160) * scale, high = (big ? 36 : 30) * scale;
            fit.Image(Picture(Own(pet, word)), x, y, wide, high, (1 - lit) * alpha, rgb);
            fit.Image(Picture(Own(pet, word + "_hover")), x, y, wide, high, lit * alpha);
            if (_word) fit.Image(Picture(WordBox(pet)), boxX, boxY, 480, 198, 1);
            if (over) return () => _word = !_word;
            if (mouse.LeftClicked) _word = false;
            return null;
        }

        /// <summary>Every bonus the equipped pets give together.</summary>
        Action? DrawEffects(Fit fit, OverlayCanvasInput mouse)
        {
            List<(int Pet, float X, float Y, float Scale)> words = [];
            fit.Image(Picture("pets_all"), RightX, RightY, 627, 891, 1);
            float y = RightY + 78, full = _slots.Where(p => p >= 0).Sum(p => 66 + 0.8f * RewardRows(p)), k = Math.Min(1, 800 / full); // six pets at a high level need smaller rows
            if (_slots.All(p => p < 0)) { fit.Image(Picture("pets_none"), RightX + 30, y, 570, 60, 1); return null; }
            foreach (int pet in _slots.Where(p => p >= 0))
            {
                int level = LevelOf(pet);
                Slice(fit, "pets_t" + pet, RightX + 6, y, 0.8f * k, 18, 57, 522 + MoreLines(pet));
                fit.Image(Picture("pets_lv" + level), RightX + 627 - 72, y + 4 * k, 36 * k, 36 * k, 1);
                Slice(fit, "pets_t" + pet, RightX + 6, y + 48 * k, 0.8f * k, RowY, RewardRows(pet), 522 + MoreLines(pet));
                if (IsBattle(pet)) words.Add((pet, RightX + 6 + 0.8f * k * 153.7f, y + (48 + 0.8f * 7.2f) * k, 0.8f * k * 21 / 22));
                y += (66 + 0.8f * RewardRows(pet)) * k;
            }
            Action? click = null;
            int open = _word ? _wordPet : -1; // two battle pets have two words, but only the clicked one is open
            foreach (var w in words.OrderBy(w => w.Pet == open)) // the open one last, so that its window lies on top
            {
                _word = open == w.Pet;
                Action? toggle = DrawWord(fit, mouse, w.Pet, "word_big", w.X, w.Y, WordWide(w.Pet, true), RightX + 100, w.Y + 34, w.Scale);
                if (toggle is not null) click = () => { _word = open != w.Pet; _wordPet = w.Pet; };
                if (open == w.Pet && !_word) open = -1; // a click elsewhere closed it
            }
            _word = open >= 0;
            return click;
    }
}
