using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace Vaalytics.Mods.PetShopTest.Client;

/// <summary>
/// The My Pets window: three battle slots and three drop slots on the left, the chosen pet alive in the middle, its level
/// bonuses on the right. Change swaps the slots for a list of the pets of that kind. The choice lasts until the game closes; the pets
/// that have a walking model walk beside the character, and no pet gives a bonus yet.
/// </summary>
public sealed partial class PetShopTestClientMod
{
    const int DropSlots = 3, Slots = Companions.Slots;
    const float LeftX = 40, LeftY = 124, CellW = 141, CellH = 195, RightX = 1246, RightY = 88, RowY = 234, RowH = 42;
    static readonly int[] CopiesForLevel = [1, 2, 4, 7, 11, 16];

    static readonly Box PetsClose = new(40, 36, 134, 66), PetsShop = new(355, 39, 186, 60), EffectsButton = new(LeftX + 130, LeftY + 624, 240, 60);
    static Box Slot(int i) => new(LeftX + 24 + 156 * (i % 3), LeftY + (i < DropSlots ? 387 : 75), CellW, CellH);
    static Box Cell(int i) => new(LeftX + 24 + 156 * (i % 3), LeftY + 75 + 201 * (i / 3), CellW, CellH);

    readonly int[] _slots = [2, 3, 0, 12, -1, -1], _copies = [.. Pets.Select(_ => 1)]; // this test starts with one copy of every pet
    int _slot, _shown = -1;            // the chosen slot, and the pet in the middle (-1: none)
    bool _list, _effects, _fromShop;
    float _petTime, _shift, _shiftBefore; // the previews have their pet left of the middle, so here they are drawn further right
    Task<FramePack>? _petPack;

    int LevelOf(int pet) => CopiesForLevel.Count(n => _copies[pet] >= n);
    static (int Pet, string Name, int Loop) PreviewOf(int pet) => Previews.First(p => p.Pet == pet);
    static bool HasPreview(int pet) => pet is >= 0 and < 4 || IsBattle(pet);
    static bool InList(int slot, int pet) => IsBattle(pet) == slot >= DropSlots;

    void OpenPets(bool fromShop)
    {
        if (_context is not { } context || (_place != Place.Closed && !fromShop) || !CanDraw(context)) return;
        Try(() =>
        {
            _failed = false; _fromShop = fromShop;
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
        if (_place != Place.Pets || !HasPreview(_shown)) return;
        int pet = _shown; _shown = -2; // the player may have chosen another pet meanwhile
        ShowPet(pet);
    }

    void PlayPet(FramePack pack, int loop, float shift)
    {
        Play(new Movie([pack], true, _buffers, loop, FpsOf(_shown)));
        (_shiftBefore, _shift) = (_shift, shift);
        _playing = HasPreview(_shown) ? _shown : -1;
        _slowest = 0; _upload = 0; _uploads = 0;
    }

    void Equip(int pet)
    {
        int worn = Array.IndexOf(_slots, pet);
        if (worn >= 0) _slots[worn] = -1; else _slots[_slot] = pet;
        _tell = true;
        if (worn < 0 && Companions.TypeOf(pet) is null)
            _context?.Game.Toasts.Show(Pets[pet], "This pet does not walk beside you yet.", ToastSeverity.Info);
        _list = worn >= 0; // after taking a pet off, the list stays open to choose another
        if (worn >= 0) _slot = worn;
    }

    bool _tell = true; // the server has yet to hear which pets are equipped

    /// <summary>Tells the server half which pets walk beside the character: once per area, and after every change.</summary>
    void TellWorn(IClientContext context)
    {
        if (!_tell || !context.Net.IsHandshakeComplete || context.Game.Lifecycle.CurrentAreaId is null) return;
        _tell = false;
        try { context.Net.Send(new PetsWorn([.. _slots])); }
        catch (Exception e) { context.Logger.Warn($"[{Id}] the server was not told of the pets: {e.Message}"); }
    }

    void OnAreaEntered(AreaEventArgs _) => _tell = true;

    void PetsBack()
    {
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
        Fit fit = Cinema(ui, width, height);
        fit.Image(_before, _shiftBefore, 0, ArtWidth, ArtHeight, 1 - _fade * 2);
        fit.Image(_picture, _shift, 0, ArtWidth, ArtHeight, _before.IsValid ? _fade * 2 - 1 : _fade);
        if (_shown >= 0 && !HasPreview(_shown))
        {
            float t = Math.Clamp((_petTime - 0.1f) / 0.45f, 0, 1), ease = 1 - MathF.Pow(1 - t, 3), sway = 5 * MathF.Sin(_petTime * 1.1f);
            fit.Image(Picture("pets_card" + _shown), 893 - 248, 540 - 378 + 40 * (1 - ease) + sway, 495, 755, ease * _fade);
        }
        fit.Image(Picture("pets_shade"), 0, 0, 600, ArtHeight, 1);

        float mx = (mouse.MouseX - fit.Left) / fit.Scale, my = (mouse.MouseY - fit.Top) / fit.Scale;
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
            fit.Image(Picture(_slot < DropSlots ? "pets_list" : "pets_list_battle"), LeftX, LeftY, 501, 891, 1);
            int at = 0;
            for (int i = 0; i < Pets.Length; i++)
            {
                int pet = i;
                if (InList(_slot, pet)) PetCell(pet, Cell(at++), pet == _shown, _slots.Contains(pet), () => Try(() => ShowPet(pet)));
            }
        }
        else
        {
            fit.Image(Picture("pets_slots"), LeftX, LeftY, 501, 711, 1);
            for (int i = 0; i < Slots; i++)
            {
                int slot = i; Box b = Slot(i);
                void Choose() => Try(() => ChooseSlot(slot));
                if (_slots[i] >= 0) { PetCell(_slots[i], b, i == _slot, false, Choose); continue; }
                bool over = Over(b);
                if (over) click = Choose;
                fit.Image(Picture("pets_veil"), b.X, b.Y, b.W, b.H, 0.10f * Lit(b, over));
            }
            Button("effects", EffectsButton, () => _effects = !_effects);
            fit.Image(Picture("pets_note"), LeftX + 4, LeftY + 725, 480, 60, 1);
        }

        if (_effects) { DrawEffects(fit); Button("back2", new(RightX + 441, RightY + 903, 186, 60), PetsBack); return click; }
        if (_shown < 0) return click;
        int level = LevelOf(_shown);
        float lit = RowY + RowH * level; // the reached levels come from the lit picture, the rest from the dim one
        Slice(fit, "pets_p" + _shown, RightX, RightY, 1, 0, RowY);
        Slice(fit, "pets_p" + _shown + "_on", RightX, RightY + RowY, 1, RowY, lit - RowY);
        Slice(fit, "pets_p" + _shown, RightX, RightY + lit, 1, lit, 522 - lit);
        fit.Image(Picture("pets_lv" + level), RightX + 627 - 72, RightY + 27, 42, 42, 1);
        float right = RightX + 627, y = RightY + 534;
        int shown = _shown;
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

    /// <summary>A strip of a pet's panel, from <paramref name="from"/> down, drawn at a scale.</summary>
    void Slice(Fit fit, string name, float x, float y, float scale, float from, float h) =>
        fit.Image(Picture(name), x, y, 627 * scale, h * scale, 1, 0xFFFFFF, 0, from / 522f, 1, (from + h) / 522f);

    /// <summary>Every bonus the equipped pets give together.</summary>
    void DrawEffects(Fit fit)
    {
        fit.Image(Picture("pets_all"), RightX, RightY, 627, 891, 1);
        float y = RightY + 78, full = _slots.Where(p => p >= 0).Sum(p => 66 + 0.8f * RowH * LevelOf(p)), k = Math.Min(1, 800 / full); // six pets at a high level need smaller rows
        if (_slots.All(p => p < 0)) { fit.Image(Picture("pets_none"), RightX + 30, y, 570, 60, 1); return; }
        foreach (int pet in _slots.Where(p => p >= 0))
        {
            int level = LevelOf(pet);
            Slice(fit, "pets_t" + pet, RightX + 6, y, 0.8f * k, 18, 57);
            fit.Image(Picture("pets_lv" + level), RightX + 627 - 72, y + 4 * k, 36 * k, 36 * k, 1);
            Slice(fit, "pets_t" + pet, RightX + 6, y + 48 * k, 0.8f * k, RowY, RowH * level);
            y += (66 + 0.8f * RowH * level) * k;
        }
    }
}
