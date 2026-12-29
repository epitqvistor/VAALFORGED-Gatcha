using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace Vaalytics.Mods.PetShopTest.Client;

/// <summary>
/// The plans of the drop pets: twelve named sets of three, chosen under the slots of My Pets, and the settings that switch them by themselves.
/// The server half sees the triggers and saves the plans; this half shows them and changes the pets. The battle pets belong to no plan.
/// </summary>
public sealed partial class PetShopTestClientMod
{
    internal const string Alphabet = " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~ąćęłńóśżźĄĆĘŁŃÓŚŻŹö";
    /// <summary>How far each letter of plan_text.png moves the next one, at the 22 units it is drawn in.</summary>
    static readonly float[] LetterWidths =
    [
        6.81f, 5.80f, 8.62f, 15.48f, 10.07f, 17.55f, 16.69f, 5.10f, 7.25f, 7.25f, 8.84f, 10.36f, 4.54f, 6.64f, 4.54f, 6.39f, 12.51f, 7.08f, 9.85f, 9.68f,
        11.00f, 9.74f, 11.87f, 9.14f, 11.26f, 12.05f, 5.67f, 5.67f, 8.11f, 10.56f, 8.11f, 9.12f, 19.84f, 12.98f, 12.22f, 13.40f, 14.89f, 11.00f, 10.44f, 14.21f,
        16.61f, 7.01f, 6.91f, 12.77f, 10.36f, 19.80f, 16.63f, 14.95f, 12.16f, 15.02f, 13.08f, 10.56f, 11.89f, 15.52f, 13.75f, 20.41f, 11.59f, 11.43f, 12.45f,
        5.45f, 7.83f, 5.47f, 13.72f, 9.89f, 7.43f, 10.95f, 12.16f, 10.38f, 12.22f, 10.82f, 7.21f, 11.53f, 12.85f, 6.16f, 6.07f, 11.83f, 6.16f, 19.57f, 12.91f,
        12.16f, 12.41f, 12.12f, 8.91f, 9.14f, 8.29f, 12.93f, 11.04f, 18.29f, 10.42f, 10.95f, 10.25f, 7.32f, 1.75f, 7.32f, 11.59f, 10.95f, 10.38f, 10.82f, 6.16f,
        12.91f, 12.16f, 9.14f, 10.25f, 10.25f, 12.98f, 13.40f, 11.00f, 10.36f, 16.63f, 14.95f, 10.56f, 12.45f, 12.45f, 12.16f
    ];
    const float LetterSize = 22, LetterCellW = 36, LetterCellH = 34, LettersW = 576, LettersH = 272;
    const int LettersInRow = 16, Enter = 0x0D;
    const uint Cream = 0xC0E2F0, Gold = 0x5CB7E8, Grey = 0x69818D, Rim = 0x36627D; // blue, green, red, as LECE's tints are

    // In the coordinates of the left panel, and of the windows in the middle.
    static readonly Box PlanBar = new(LeftX + 24, LeftY + 600, 353, 48), PlanEdit = new(LeftX + 385, LeftY + 600, 42, 48), PlanAuto = new(LeftX + 435, LeftY + 600, 42, 48),
        PlanList = new(LeftX + 24, LeftY + 600 - 526, 353, 520);
    static readonly Box NameWindow = new(680, 402, 560, 276), NameField = new(NameWindow.X + 24, NameWindow.Y + 86, 512, 54),
        NameCancel = new(NameWindow.X + 158, NameWindow.Y + 188, 186, 60), NameConfirm = new(NameWindow.X + 350, NameWindow.Y + 188, 186, 60);
    static readonly Box AutoWindow = new(550, 60, 820, 960), AutoClose = new(AutoWindow.X + 754, AutoWindow.Y + 16, 42, 42),
        AutoDisplay = new(AutoWindow.X + 734, AutoWindow.Y + 80, 54, 54);
    const float PlanRow = 42, ChoiceRow = 40, ChoiceH = 536;
    static Box AutoField(int trigger) => new(AutoWindow.X + 460, AutoWindow.Y + 209 + 53 * trigger, 330, 42);

    PetsPlans _plans = PetsPlans.New();
    bool _planList, _naming, _auto, _savePlans;
    int _autoRow = -1;                 // the trigger whose list of plans is open
    string _name = "";
    int _focusName; bool _cutName;     // pictures for which the text field still asks for the keyboard; the typed text was cut
    OverlayFontHandle _font;
    bool _ask = true;                  // the server has yet to be asked for this character's plans
    float _answer;                     // seconds left to wait for its answer
    float _planGlow, _hudFade, _hudWait;
    bool _hudHidden, _knownPlans;

    // ---- what the server says

    void OnPlans(PetsPlans plans)
    {
        if (plans is not { Names.Length: Companions.Plans, Drops.Length: Companions.Plans, Auto.Length: Companions.Triggers, Active: >= 0 and < Companions.Plans }
            || plans.Drops.Any(d => d is not { Length: DropSlots } || d.Any(p => p < -1 || p >= Pets.Length || IsBattle(p))) || plans.Names.Any(n => string.IsNullOrEmpty(n))
            || plans.Auto.Any(p => p is < -1 or >= Companions.Plans)) { _context?.Logger.Warn($"[{Id}] the server's plans are not sound."); return; }
        _plans = plans; _answer = 0; _knownPlans = true; _savePlans = false;
        WearPlan();
        _context?.Logger.Info($"[{Id}] plans loaded, in use: {plans.Names[plans.Active]}.");
    }

    void OnTrigger(PetsTrigger seen)
    {
        if (seen.Kind is < 0 or >= Companions.Triggers) return;
        int plan = _plans.Auto[seen.Kind];
        _context?.Logger.Info($"[{Id}] trigger {(Trigger)seen.Kind}: {(plan < 0 ? "no plan chosen" : plan == _plans.Active ? $"{_plans.Names[plan]} is in use already" : "switches to " + _plans.Names[plan])}.");
        if (plan >= 0 && plan != _plans.Active) UsePlan(plan);
    }

    /// <summary>Asks for the plans on entering an area and holds the worn pets back until the answer, so that no other pets show up before them.</summary>
    bool WaitsForPlans(IClientContext context, float seconds)
    {
        if (_ask)
        {
            if (!context.Net.IsHandshakeComplete || context.Game.Lifecycle.CurrentAreaId is null) return true;
            _ask = false; _answer = 3;
            Send(context, new PetsAsk());
            return true;
        }
        if (_answer > 0)
        {
            if ((_answer -= seconds) > 0) return true;
            _tell = true; // an older server half never answers
        }
        if (_savePlans && context.Net.IsHandshakeComplete) { _savePlans = false; Send(context, _plans); }
        return false;
    }

    static void Send<T>(IClientContext context, T message) where T : class
    {
        try { context.Net.Send(message); }
        catch (Exception e) { context.Logger.Warn($"[{Id}] {typeof(T).Name} was not sent: {e.Message}"); }
    }

    // ---- changing plans

    void UsePlan(int plan)
    {
        _plans = _plans with { Active = plan };
        _savePlans = true; _planGlow = 1;
        WearPlan();
    }

    void WearPlan()
    {
        _plans.Drops[_plans.Active].CopyTo(_slots, 0);
        _tell = true;
        // The pet in the middle follows its slot; while a list of pets is open the player is looking at something else.
        if (_place == Place.Pets && !_list && _slot < DropSlots) Try(() => ShowPet(_slots[_slot]));
    }

    /// <summary>The plan in use remembers the drop pets as they are now.</summary>
    void KeepPlan()
    {
        if (_plans.Drops[_plans.Active].AsSpan().SequenceEqual(_slots.AsSpan(0, DropSlots))) return;
        int[][] drops = [.. _plans.Drops];
        drops[_plans.Active] = _slots[..DropSlots];
        _plans = _plans with { Drops = drops };
        _savePlans = true;
    }

    void SetAuto(int trigger, int plan)
    {
        int[] auto = [.. _plans.Auto];
        auto[trigger] = plan;
        _plans = _plans with { Auto = auto };
        _savePlans = true; _autoRow = -1;
    }

    void StartNaming()
    {
        _planList = false; _naming = true; _focusName = 4; _cutName = true;
        _name = _plans.Names[_plans.Active];
        if (!_font.IsValid && _context is { } context) _font = context.Game.Overlay.LoadFontFromFile("Art/2DArt/Fonts/Fontin-Regular.ttf", 26); // the game's own file; without it LECE's font shows
    }

    void ConfirmName()
    {
        if (!_naming) return;
        _naming = false;
        string name = _name.Trim();
        if (name.Length == 0) name = "Plan " + (_plans.Active + 1);
        if (name == _plans.Names[_plans.Active]) return;
        string[] names = [.. _plans.Names];
        names[_plans.Active] = name;
        _plans = _plans with { Names = names };
        _savePlans = true;
    }

    /// <summary>One step back inside the plans' own windows; false when none is open.</summary>
    bool PlansBack()
    {
        if (_autoRow >= 0) _autoRow = -1; else if (_auto) _auto = false; else if (_naming) _naming = false; else if (_planList) _planList = false; else return false;
        return true;
    }

    void ClosePlanWindows() { _planList = _naming = _auto = false; _autoRow = -1; }

    // ---- drawing

    /// <summary>A plan's name in the game's font, from a picture of its letters; a long one is drawn smaller so that it fits.</summary>
    void Write(Fit fit, string text, float x, float y, uint rgb, float alpha = 1, float most = float.MaxValue, float size = LetterSize)
    {
        float width = 0;
        foreach (char c in text) width += WidthOf(c);
        float k = Math.Min(size / LetterSize, most / Math.Max(1, width));
        y += (size / LetterSize - k) * LetterCellH / 2;
        OverlayTextureHandle letters = Picture("plan_text");
        foreach (char c in text)
        {
            int i = Math.Max(0, Alphabet.IndexOf(c)), column = i % LettersInRow, row = i / LettersInRow;
            if (i > 0)
                fit.Image(letters, x - 4 * k, y, LetterCellW * k, LetterCellH * k, alpha, rgb, column * LetterCellW / LettersW, row * LetterCellH / LettersH,
                    (column + 1) * LetterCellW / LettersW, (row + 1) * LetterCellH / LettersH);
            x += WidthOf(c) * k;
        }
        static float WidthOf(char c) => LetterWidths[Math.Max(0, Alphabet.IndexOf(c))];
    }

    /// <summary>The three drop pets of a plan as small pictures.</summary>
    void Portraits(Fit fit, int plan, float x, float y, float size, float step, float alpha = 1)
    {
        for (int i = 0; i < DropSlots; i++, x += step)
        {
            int pet = _plans.Drops[plan][i];
            fit.Image(Picture("pets_veil"), x - 1, y - 1, size + 2, size + 2, (pet < 0 ? 0.45f : 1) * alpha, Rim);
            fit.Image(Picture("pets_veil"), x, y, size, size, alpha, 0x080A0C);
            if (pet >= 0) fit.Image(Picture("pets_art" + pet), x, y, size, size, alpha, 0xFFFFFF, 12 / 137f, 12 / 149f, 125 / 137f, 125 / 149f);
        }
    }

    void Rows(Fit fit, Box box, int count, float high, bool empty, int chosen, bool hovered, float mx, float my, Action<int> choose, ref Action? click)
    {
        for (int i = 0; i < count; i++)
        {
            int plan = empty ? i - 1 : i;
            Box row = new(box.X + 6, box.Y + 8 + high * i, box.W - 12, high);
            bool over = hovered && row.Has(mx, my);
            if (over) click = () => choose(plan);
            if (plan == chosen) fit.Image(Picture("plan_mark"), row.X, row.Y, row.W, row.H, 1);
            fit.Image(Picture("pets_veil"), row.X, row.Y, row.W, row.H, 0.10f * Lit(row, over));
            Write(fit, plan < 0 ? "Empty" : _plans.Names[plan], row.X + 14, row.Y + (high - LetterCellH) / 2, plan < 0 ? Grey : plan == chosen ? 0xAEE7FFu : Cream, 1, row.W - 28 - 116);
            if (plan >= 0) Portraits(fit, plan, row.X + row.W - 114, row.Y + (high - 32) / 2, 32, 37);
        }
    }

    /// <summary>The row under the drop slots: the plan in use, its name, and the settings.</summary>
    Action? DrawPlanBar(Fit fit, bool hovered, float mx, float my)
    {
        Action? click = null;
        void Button(string name, Box b, Action action)
        {
            bool over = hovered && b.Has(mx, my);
            if (over) click = action;
            fit.Image(Picture(name), b.X, b.Y, b.W, b.H, 1);
            fit.Image(Picture(name + "_hover"), b.X, b.Y, b.W, b.H, Lit(b, over || _planList && name == "plan_bar"));
        }
        Button("plan_bar", PlanBar, () => _planList = !_planList);
        Write(fit, _plans.Names[_plans.Active], PlanBar.X + 16, PlanBar.Y + 7, _planGlow > 0 ? Mix(Cream, 0xFFFFFF, _planGlow) : Cream, 1, PlanBar.W - 76, 24);
        Button("plan_edit", PlanEdit, StartNaming);
        Button("plan_auto", PlanAuto, () => { _planList = false; _auto = true; });
        return click;
    }

    /// <summary>The open list lies over the slots; a click beside it only closes it.</summary>
    Action DrawPlanList(Fit fit, bool hovered, float mx, float my)
    {
        Action? click = () => _planList = false;
        if (hovered && PlanList.Has(mx, my)) click = static () => { };
        fit.Image(Picture("plan_list"), PlanList.X, PlanList.Y, PlanList.W, PlanList.H, 1);
        Rows(fit, PlanList, Companions.Plans, PlanRow, false, _plans.Active, hovered, mx, my, plan =>
        {
            _planList = false;
            if (plan == _plans.Active) return;
            PactSound("small", 0.4f);
            UsePlan(plan);
        }, ref click);
        return click!;
    }

    /// <summary>The windows in the middle, over everything else.</summary>
    Action? DrawPlanWindow(IOverlayDraw ui, OverlayCanvasInput mouse, float width, float height)
    {
        Fit whole = Cinema(ui, width, height), fit = Shrink(whole, ArtWidth / 2, ArtHeight / 2);
        whole.Image(Picture("pets_veil"), -ArtWidth, -ArtHeight, 3 * ArtWidth, 3 * ArtHeight, 0.55f, 0);
        float mx = (mouse.MouseX - fit.Left) / fit.Scale, my = (mouse.MouseY - fit.Top) / fit.Scale;
        Action? click = null;
        bool free = mouse.IsHovered && _autoRow < 0; // an open list keeps the mouse for itself
        bool Button(string name, Box b, Action action, bool lit = false)
        {
            bool over = free && b.Has(mx, my);
            if (over) click = action;
            fit.Image(Picture(name), b.X, b.Y, b.W, b.H, 1);
            fit.Image(Picture(name + "_hover"), b.X, b.Y, b.W, b.H, Lit(b, over || lit));
            return over;
        }
        if (_naming)
        {
            fit.Image(Picture("plan_name"), NameWindow.X, NameWindow.Y, NameWindow.W, NameWindow.H, 1);
            Write(fit, $"{_name.Length}/{Companions.NameLength}", NameWindow.X + 28, NameWindow.Y + 146, Grey, 1, size: 19);
            Button("plan_cancel", NameCancel, () => _naming = false);
            Button("plan_confirm", NameConfirm, ConfirmName);
            return click;
        }
        fit.Image(Picture("plan_window"), AutoWindow.X, AutoWindow.Y, AutoWindow.W, AutoWindow.H, 1);
        Button("plan_close", AutoClose, () => _auto = false);
        bool overDisplay = free && new Box(AutoWindow.X + 30, AutoWindow.Y + 76, 760, 62).Has(mx, my);
        if (overDisplay) click = () => { _plans = _plans with { Display = !_plans.Display }; _savePlans = true; };
        fit.Image(Picture(_plans.Display ? "plan_check_on" : "plan_check"), AutoDisplay.X, AutoDisplay.Y, AutoDisplay.W, AutoDisplay.H, 1, Mix(0xE0E0E0, 0xFFFFFF, Lit(AutoDisplay, overDisplay)));
        for (int i = 0; i < Companions.Triggers; i++)
        {
            int trigger = i, plan = _plans.Auto[i];
            Box b = AutoField(i);
            if (_autoRow == trigger) fit.Image(Picture("plan_mark"), AutoWindow.X + 30, AutoWindow.Y + 205 + 53 * i, 424, 51, 0.4f);
            Button("plan_field", b, () => _autoRow = trigger, _autoRow == trigger);
            Write(fit, plan < 0 ? "Empty" : _plans.Names[plan], b.X + 14, b.Y + 4, plan < 0 ? Grey : Cream, 1, plan < 0 ? 200 : 158);
            if (plan >= 0) Portraits(fit, plan, b.X + 182, b.Y + 7, 28, 32);
        }
        if (_autoRow < 0) return click;
        Box field = AutoField(_autoRow), list = new(field.X, Math.Min(field.Y + field.H + 4, AutoWindow.Y + AutoWindow.H - 12 - ChoiceH), field.W, ChoiceH);
        click = () => _autoRow = -1;
        if (list.Has(mx, my)) click = static () => { };
        fit.Image(Picture("plan_choose"), list.X, list.Y, list.W, list.H, 1);
        int row = _autoRow;
        Rows(fit, list, Companions.Plans + 1, ChoiceRow, true, _plans.Auto[row], mouse.IsHovered, mx, my, plan => SetAuto(row, plan), ref click);
        return click;
    }

    /// <summary>The text field itself is LECE's own, laid over the drawn one: only it gets the typed letters.</summary>
    void DrawNameField(IOverlayDraw ui, float width, float height)
    {
        if (TypeIn(ui, Shrink(Cinema(ui, width, height), ArtWidth / 2, ArtHeight / 2), NameField, "pet-plan-name", 26, Companions.NameLength, ref _name, ref _focusName, ref _cutName)) _context!.Scheduler.RunOnGameThread(ConfirmName);
    }

    /// <summary>LECE's text field in a drawn one. Letters the window cannot draw, and those past <paramref name="most"/>, are taken out again. Whether Enter was pressed.</summary>
    bool TypeIn(IOverlayDraw ui, Fit fit, Box field, string id, float size, int most, ref string text, ref int focus, ref bool cut)
    {
        float w = (field.W - 28) * fit.Scale, h = (field.H - 8) * fit.Scale, letters = size * fit.Scale;
        ui.SetCursorPosX(fit.Left + (field.X + 14) * fit.Scale);
        ui.SetCursorPosY(fit.Top + (field.Y + 4) * fit.Scale);
        OverlayStyleColor[] clear = [OverlayStyleColor.ChildBg, OverlayStyleColor.FrameBg, OverlayStyleColor.FrameBgHovered, OverlayStyleColor.FrameBgActive, OverlayStyleColor.Border];
        foreach (OverlayStyleColor color in clear) ui.PushStyleColor(color, 0);
        ui.PushStyleColor(OverlayStyleColor.Text, 0xFF000000 | Cream);
        ui.PushStyleColor(OverlayStyleColor.InputTextCursor, 0xFF000000 | Gold);
        ui.PushStyleVar(OverlayStyleVar.FrameBorderSize, 0);
        ui.PushStyleVar(OverlayStyleVar.FramePadding, 0, Math.Max(0, (h - letters) / 2));
        ui.BeginChild(id, w, h, OverlayChildFlags.None, OverlayWindowFlags.NoScrollbar | OverlayWindowFlags.NoScrollWithMouse | OverlayWindowFlags.NoSavedSettings);
        ui.PushFont(_font, letters);
        ui.SetNextItemWidth(w);
        if (focus > 0) { focus--; ui.SetKeyboardFocusHere(); }
        string typed = text;
        OverlayInputTextResult result = ui.InputText("##" + id, ref typed, null, 64, OverlayInputTextFlags.EnterReturnsTrue, cut);
        ui.PopFont();
        ui.EndChild();
        ui.PopStyleVar(2);
        ui.PopStyleColor(clear.Length + 2);
        cut = false;
        if (result.Changed || result.Submitted)
        {
            string kept = new([.. typed.Where(c => Alphabet.Contains(c)).Take(most)]);
            cut = kept != typed;
            text = kept;
        }
        return result.Submitted;
    }

    static uint Mix(uint a, uint b, float t)
    {
        uint mixed = 0;
        for (int shift = 0; shift < 24; shift += 8) mixed |= (uint)Math.Clamp((a >> shift & 255) + ((int)(b >> shift & 255) - (int)(a >> shift & 255)) * t, 0, 255) << shift;
        return mixed;
    }

    // ---- the plan on the game screen

    // Under the game's two rows of buffs, on a screen 1440 high; and the panels that lie over that place.
    const float HudLeft = 13, HudTop = 236, HudScale = 0.72f;
    const GamePanel OverHud = OverBuffs | GamePanel.LeftSide | GamePanel.CharacterSheet | GamePanel.MapStash | GamePanel.BlightStash | GamePanel.Cosmetics;

    void StepPlans(IClientContext context, float seconds)
    {
        _planGlow = Math.Max(0, _planGlow - seconds / 2.5f);
        if ((_hudWait -= seconds) <= 0) { _hudWait = 0.25f; _hudHidden = _plans.Display && _knownPlans && (OpenPanels(context) & OverHud) != 0; } // not before the server spoke: only then the area is there
        bool shown = _plans.Display && _knownPlans && !_hudHidden && context.Game.Lifecycle.CurrentAreaId is not null;
        _hudFade = Math.Clamp(_hudFade + (shown ? seconds : -seconds) / 0.2f, 0, 1);
    }

    void DrawHud(IOverlayDraw ui)
    {
        float height = ui.State.DisplayHeight;
        if (_place != Place.Closed || _hudFade <= 0 || height < 1) return;
        float s = height / ArtHeight * HudScale, left = MathF.Round(HudLeft * height / BuffScreen), top = MathF.Round(HudTop * height / BuffScreen);
        if (Covered(left, top, 340 * s, 46 * s, height)) return;
        OverlayWindow(ui, "plan", left, top, 340 * s, 46 * s, OverlayWindowFlags.NoInputs, _ =>
        {
            Fit fit = new(ui, 0, 0, s);
            fit.Image(Picture("plan_hud"), 0, 0, 340, 46, _hudFade);
            fit.Image(Picture("plan_mark"), 0, 0, 341, 46, _hudFade * _planGlow);
            Portraits(fit, _plans.Active, 12, 8, 30, 35, _hudFade);
            Write(fit, _plans.Names[_plans.Active], 126, 6, Mix(Cream, 0xFFFFFF, _planGlow), _hudFade, 196);
        });
    }
}
