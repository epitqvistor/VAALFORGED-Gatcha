using LocalExile.Client.Sdk.Engine;

namespace Vaalytics.Mods.PetShopTest.Client;

/// <summary>
/// The Pact Page: the three battle pets in the middle and a path of passives from each. Every passive costs a Pact Point and needs the one
/// before it, and there are points for all three paths; the last and largest is the pet's main buff, which grows with the pet's level. Points last until the game closes and give no
/// bonus yet. The picture behind, the lit lines and the texts come from src/pact.html of the mockup, which has the same numbers.
/// </summary>
public sealed partial class PetShopTestClientMod
{
    const int PactPoints = Companions.PactPoints, Arms = Companions.BattleSlots;
    const float PactX = 1005, PactY = 540, PetAway = 96, PanelX = 30, PanelY = 116, SideX = 1512;

    enum Size { Small, Main }
    static bool Named(int node) => node % 3 == 2; // every third passive has a name and two bonuses

    // Each passive: degrees from the start of its arm, distance from the middle, size; and the height and lines of its text.
    static readonly (float Angle, float Away, Size Size, float TipH)[] Nodes =
        [(16, 290, Size.Small, 162), (33.6f, 290, Size.Small, 162), (51.2f, 290, Size.Small, 189), (68.8f, 290, Size.Small, 162), (86.4f, 290, Size.Small, 162), (104, 290, Size.Small, 189),
         (90, 430, Size.Small, 162), (75, 430, Size.Small, 162), (60, 430, Size.Small, 189), (32, 430, Size.Main, 315)];
    static readonly float[] ArmAt = [150, -90, 30]; // the first battle slot is on the left, the second on top, the third on the right
    static float FrameOf(int node) => Nodes[node].Size == Size.Main ? 126 : Named(node) ? 74 : 51;
    static float IconOf(int node) => Nodes[node].Size == Size.Main ? 81 : Named(node) ? 50 : 39;
    static readonly Box[] Lines =
        [new(702, 567, 240, 129), new(693, 501, 51, 132), new(693, 414, 63, 129), new(714, 336, 87, 120), new(756, 276, 111, 105),
         new(822, 240, 126, 81), new(768, 114, 180, 168), new(678, 147, 132, 111), new(612, 213, 111, 132), new(555, 303, 99, 243),
         new(984, 231, 123, 234), new(1062, 240, 126, 81), new(1143, 276, 111, 105), new(1209, 336, 87, 120), new(1254, 414, 63, 129),
         new(1266, 501, 51, 132), new(1266, 519, 192, 141), new(1398, 408, 60, 153), new(1356, 303, 87, 147), new(1212, 153, 186, 195),
         new(1068, 567, 198, 204), new(1113, 726, 114, 96), new(1029, 777, 126, 72), new(939, 804, 132, 48), new(855, 777, 126, 72),
         new(783, 726, 114, 96), new(696, 726, 129, 207), new(768, 891, 147, 87), new(873, 933, 153, 60), new(984, 897, 243, 96)];

    static readonly Box Emblem = new(LeftX + 401, LeftY - 9, 84, 84), EmblemWord = new(LeftX + 252, LeftY + 14, 150, 36), EmblemArea = new(LeftX + 290, LeftY + 2, 190, 68);
    static readonly Box AutoButton = new(SideX, PanelY + 222, 186, 60), ResetButton = new(SideX + 192, PanelY + 222, 186, 60);

    // The board can be dragged, and glides on when let go; the two groups of windows at the sides can be folded away.
    const float BoardW = 2760, BoardH = 1620, FoldW = 35, FoldH = 97, FoldY = PanelY + 56, LeftEnd = PanelX + 384;
    (float X, float Y) _pan, _glide, _panBefore, _panMost = (420, 270);
    (float X, float Y)? _grab;                         // the point of the board that is held, once the mouse went down on an empty place
    bool _dragging, _centring;
    readonly bool[] _folded = new bool[2];             // left, right; stays as it is until the game closes
    readonly float[] _fold = new float[2];

    int _panelArm; // the path whose passives the panel lists: the last one the mouse was on
    readonly int[] _pact = [.. Pets.Select((_, p) => p == Companions.WitheringDrake ? Companions.PathLength : 0)]; // passives allocated along each pet's path; this test starts with the drake's whole path
    readonly float[] _reach = new float[Arms];          // how far the light has come along each arm, in passives
    readonly float[,] _burst = new float[Arms, Nodes.Length]; // seconds since a passive lit up

    int PetOf(int arm) => _slots[DropSlots + arm];
    int PointsLeft => PactPoints - Enumerable.Range(0, Arms).Sum(a => PetOf(a) is >= 0 and int pet ? _pact[pet] : 0);

    static (float X, float Y) At(int arm, float angle, float away)
    {
        (float sin, float cos) = MathF.SinCos((ArmAt[arm] + angle) * MathF.PI / 180);
        return (PactX + away * cos, PactY + away * sin);
    }

    /// <summary>A point of the line to a passive, <paramref name="t"/> from 0 at the one before to 1.</summary>
    static (float X, float Y) Along(int arm, int node, float t)
    {
        (float a0, float r0) = node == 0 ? (0, PetAway) : (Nodes[node - 1].Angle, Nodes[node - 1].Away);
        (float a1, float r1) = (Nodes[node].Angle, Nodes[node].Away);
        float up = MathF.Abs(r1 - r0), round = MathF.Abs(a1 - a0) * MathF.PI / 180 * r1, s = t * (up + round);
        return s < up ? At(arm, a0, r0 + s) : At(arm, a0 + (a1 - a0) * (s - up) / round, r1);
    }

    void OpenPact()
    {
        if (!_art.Ready)
        {
            _context!.Game.Toasts.Show("Pact Page", _art.Problem is null ? "The page is still being prepared. Try again in a moment." : "The page's pictures could not be read from the game. The client's log says why.", ToastSeverity.Warning);
            return;
        }
        StopMovie();
        _place = Place.Pact; _word = false;
        _pan = _glide = _panBefore = (0, 0); _grab = null; _dragging = _centring = false;
        for (int a = 0; a < Arms; a++) _reach[a] = PetOf(a) is >= 0 and int pet ? _pact[pet] : 0;
        for (int a = 0; a < Arms; a++) for (int k = 0; k < Nodes.Length; k++) _burst[a, k] = 9;
        _sealPlace = -1;
        Array.Clear(_crowned); _crownQuiet = true;
        AskSeals();
        PactSound("open", 0.5f);
    }

    void ClosePact()
    {
        if (_sealPlace >= 0) { _sealPlace = -1; return; }
        if (_word) { _word = false; return; }
        _place = Place.Pets;
        ShowAgain();
    }

    /// <summary>To the list of battle pets, for an empty place in the middle.</summary>
    void ChooseBattlePet(int slot)
    {
        _place = Place.Pets;
        _shown = -2; _word = false;
        ChooseSlot(slot);
    }

    void PactSound(string name, float volume = 0.7f) => PlayPage("pact_" + name, volume);

    /// <summary>The page's sounds are those of the game's own passive tree, played from the game; the one of the Mythic Seals and all others are files of the mod.</summary>
    int PlayPage(string name, float volume)
    {
        const string ui = "event:/Sound Effects/UI/", tree = ui + "PassiveTree/";
        string? game = name switch
        {
            "pact_open" => ui + "TreeExpand/ExpandLarge.ogg", "pact_small" => ui + "Allocate_passive.ogg", "pact_notable" => tree + "MasteryAllocate/PassiveTreeMasteryAllocateChaos.ogg",
            "pact_main" => tree + "PassiveTreeKeystone.ogg", "pact_back" => tree + "PassiveRespecApply.ogg", _ => null,
        };
        return game is null ? _context!.Game.Audio.PlaySoundFile($"{Sounds}{name}.ogg", volume) : _context!.Game.Audio.PlayEvent(game, volume);
    }

    /// <summary>A click takes every passive up to this one, as far as the points go; on a taken passive it gives this one and those after it back.</summary>
    void ClickPassive(int pet, int node)
    {
        int have = _pact[pet], want = node < have ? node : Math.Min(node + 1, have + PointsLeft);
        if (want < have) PactSound("back", 0.5f);
        _pact[pet] = want; _tell = true;
    }

    void AutoAllocate()
    {
        for (int a = 0; a < Arms; a++) if (PetOf(a) is >= 0 and int pet) _pact[pet] = Math.Min(Nodes.Length, _pact[pet] + PointsLeft);
        _tell = true;
    }

    void ResetPact()
    {
        if (PointsLeft == PactPoints) return;
        for (int a = 0; a < Arms; a++) if (PetOf(a) is >= 0 and int pet) _pact[pet] = 0;
        _tell = true;
        PactSound("back", 0.5f);
    }

    /// <summary>The light runs along the lines and each passive lights up, with the game's own sound of its size, when it arrives.</summary>
    void StepPact(float seconds)
    {
        MoveBoard(seconds);
        for (int a = 0; a < Arms; a++)
        {
            int have = PetOf(a) is >= 0 and int pet ? _pact[pet] : 0, before = (int)_reach[a];
            for (int k = 0; k < Nodes.Length; k++) _burst[a, k] += seconds;
            if (_reach[a] >= have) { _reach[a] = Math.Max(have, _reach[a] - seconds * 14); continue; }
            _reach[a] = Math.Min(have, _reach[a] + seconds * (before == Nodes.Length - 1 ? 1.8f : 4.5f)); // slower on the way to the main buff
            if ((int)_reach[a] == before) continue;
            _burst[a, before] = 0;
            PactSound(Nodes[before].Size == Size.Main ? "main" : Named(before) ? "notable" : "small");
        }
    }

    /// <summary>Lets the board glide on after a drag, brings it back to the middle after a double click, and slides the windows at the sides.</summary>
    void MoveBoard(float seconds)
    {
        for (int i = 0; i < 2; i++) _fold[i] = Math.Clamp(_fold[i] + (_folded[i] ? seconds : -seconds) / 0.28f, 0, 1);
        if (seconds <= 0) return;
        if (_dragging)
        {
            float k = 1 - MathF.Exp(-seconds * 20);
            _glide = (_glide.X + ((_pan.X - _panBefore.X) / seconds - _glide.X) * k, _glide.Y + ((_pan.Y - _panBefore.Y) / seconds - _glide.Y) * k);
        }
        else if (_centring)
        {
            float k = MathF.Exp(-seconds * 9);
            _pan = (_pan.X * k, _pan.Y * k);
            if (MathF.Abs(_pan.X) + MathF.Abs(_pan.Y) < 0.5f) { _pan = (0, 0); _centring = false; }
        }
        else
        {
            float k = MathF.Exp(-seconds * 6);
            PanTo(_pan.X + _glide.X * seconds, _pan.Y + _glide.Y * seconds);
            _glide = MathF.Abs(_glide.X) + MathF.Abs(_glide.Y) < 6 ? (0, 0) : (_glide.X * k, _glide.Y * k);
        }
        _panBefore = _pan;
    }

    void PanTo(float x, float y) => _pan = (Math.Clamp(x, -_panMost.X, _panMost.X), Math.Clamp(y, -_panMost.Y, _panMost.Y));

    void Fold(int side)
    {
        _folded[side] = !_folded[side]; _word = false;
        PactSound("open", 0.25f);
    }

    Action? DrawPact(IOverlayDraw ui, OverlayCanvasInput mouse, float width, float height)
    {
        Fit screen = Cinema(ui, width, height);
        float sx = (mouse.MouseX - screen.Left) / screen.Scale, sy = (mouse.MouseY - screen.Top) / screen.Scale; // the mouse on the screen; mx and my are on the board
        float edge = -screen.Left / screen.Scale, roof = -screen.Top / screen.Scale, across = width / screen.Scale, down = height / screen.Scale; // what of the page the screen shows
        _panMost = (Math.Clamp((BoardW - across) / 2, 0, 420), Math.Clamp((BoardH - down) / 2, 0, 270));
        if (_grab is { } grab)
        {
            if (mouse.IsDragging)
            {
                _dragging = true;
                _centring = false;
                PanTo(sx - grab.X, sy - grab.Y);
                _grab = (sx - _pan.X, sy - _pan.Y); // at the board's end the hand slides over it, so the way back starts at once
            }
            else if (_dragging) { _dragging = false; _grab = null; }
        }
        // Whole pixels, or the thin lines of the board would shimmer while it moves.
        Fit fit = screen with { Left = MathF.Round(screen.Left + _pan.X * screen.Scale), Top = MathF.Round(screen.Top + _pan.Y * screen.Scale) };
        fit.Image(Picture("pact_bg"), (ArtWidth - BoardW) / 2, (ArtHeight - BoardH) / 2, BoardW, BoardH, 1);
        screen.Image(Picture("pact_shade"), edge, roof, across, down, 1);
        float mx = sx - _pan.X, my = sy - _pan.Y;
        Action? click = null;

        // The windows at the sides, how far each is out of the screen, and whether the mouse is on one: then it is not on the board behind.
        int first = Enumerable.Range(0, Arms).FirstOrDefault(a => PetOf(a) >= 0, -1);
        if (PetOf(_panelArm) >= 0) first = _panelArm;
        float Out(int side, float way) { float t = _fold[side]; return way * t * t * (3 - 2 * t); }
        float leftBy = -Out(0, LeftEnd - edge), rightBy = Out(1, edge + across - SideX);
        Box back = new(40, 39, 135, 60), foldLeft = new(LeftEnd + leftBy, FoldY, FoldW, FoldH), foldRight = new(SideX - FoldW + rightBy, FoldY, FoldW, FoldH);
        bool covered = back.Has(sx, sy) || foldLeft.Has(sx, sy) || foldRight.Has(sx, sy)
            || new Box(PanelX + leftBy, PanelY, 384, first >= 0 ? 804 : 186).Has(sx, sy) || new Box(SideX + rightBy, PanelY, 378, 288).Has(sx, sy);
        bool menu = _sealPlace >= 0, onBoard = mouse.IsHovered && !covered && !_dragging && !(menu && _menuBox.Has(sx, sy));
        bool Near((float X, float Y) p, float r) => onBoard && (mx - p.X) * (mx - p.X) + (my - p.Y) * (my - p.Y) <= r * r;
        void Centre(string name, (float X, float Y) p, float size, float alpha, uint rgb = 0xFFFFFF) => fit.Image(Picture(name), p.X - size / 2, p.Y - size / 2, size, size, alpha, rgb);
        void Button(string name, Box b, Action action, float by = 0)
        {
            bool over = mouse.IsHovered && !_dragging && b.Has(sx - by, sy);
            if (over) click = action;
            screen.Image(Picture("pact_" + name), b.X + by, b.Y, b.W, b.H, 1);
            screen.Image(Picture("pact_" + name + "_hover"), b.X + by, b.Y, b.W, b.H, Lit(b, over));
        }
        // The game's own handle of the inventory's side window; at the left side it is turned round.
        void Handle(int side, Box b)
        {
            bool over = mouse.IsHovered && !_dragging && b.Has(sx, sy);
            if (over) click = () => Fold(side);
            string name = _folded[side] ? "pact_unfold" : "pact_fold";
            (float u0, float u1) = side == 0 ? (1f, 0f) : (0f, 1f);
            screen.Image(Picture(name), b.X, b.Y, b.W, b.H, 1, 0xFFFFFF, u0, 0, u1, 1);
            screen.Image(Picture(name + "_hover"), b.X, b.Y, b.W, b.H, Lit(new Box(side, -10, 0, 0), over), 0xFFFFFF, u0, 0, u1, 1);
        }

        Motes(screen);
        DrawCrown(fit);
        int left = PointsLeft;
        (int Arm, int Node) tip = (-1, -1);
        int sealOver = -1; // the place for a Seal under the mouse
        for (int a = 0; a < Arms; a++)
        {
            int arm = a, pet = PetOf(a), have = pet >= 0 ? _pact[pet] : 0;
            float reach = _reach[a];
            // The lines: lit as far as the light has come; the way to the passive under the mouse shows faintly.
            int over = -1;
            for (int k = 0; k < Nodes.Length; k++) if (Near(At(a, Nodes[k].Angle, Nodes[k].Away), FrameOf(k) / 2 + 5)) over = k;
            for (int k = 0; k < Nodes.Length; k++)
            {
                Box b = Lines[a * Nodes.Length + k];
                float hint = Lit(new Box(k, a, -7, 0), pet >= 0 && over >= have && k >= have && k <= over && k < have + left);
                fit.Image(Picture($"pact_l{a}_{k}"), b.X, b.Y, b.W, b.H, Math.Max(Math.Clamp(reach - k, 0, 1), 0.38f * hint));
            }
            // Light that keeps flowing outwards along the lit part, and a brighter head while it is still on its way.
            for (int i = 0; i < 6 && reach > 0.2f; i++)
            {
                float s = (_time * 0.55f + i * Nodes.Length / 6f) % Nodes.Length;
                if (s < reach) Centre("pact_glow", Along(a, (int)s, s % 1), 26, 0.75f * Math.Clamp(Math.Min(s, reach - s) * 3, 0, 1));
            }
            if (reach < have) Centre("pact_glow", Along(a, Math.Min((int)reach, Nodes.Length - 1), reach % 1), 64, 1);

            if (DrawCodicil(fit, a, pet >= 0 && reach >= Nodes.Length, Near) is >= 0 and int slot) { sealOver = slot; click = () => OpenSealMenu(slot); }
            for (int k = 0; k < Nodes.Length; k++)
            {
                int node = k;
                (float angle, float away, Size size, _) = Nodes[k];
                (float X, float Y) p = At(a, angle, away);
                float full = FrameOf(k), on = Math.Clamp((reach - k - 0.92f) / 0.08f, 0, 1), burst = _burst[a, k], hover = Lit(new Box(k, a, -8, 0), over == k);
                bool can = pet >= 0 && k >= have && k < have + left && (k == have || over >= k);
                SealItem? seal = size == Size.Main ? null : _placed[a * SealsState.Passives + k];
                if (over == k)
                {
                    tip = (a, k);
                    if (size != Size.Main) sealOver = a * SealsState.Passives + k;
                    if (pet >= 0) { _panelArm = a; click = () => ClickPassive(pet, node); }
                }
                if (on > 0 && seal is null) Centre("pact_glow", p, full * (size == Size.Main ? 2.3f : 2), on * (size == Size.Main ? 0.55f + 0.14f * MathF.Sin(_time * 1.7f) : 0.34f));
                if (seal is null && pet >= 0)
                {
                    uint grey = (uint)(0x70 + 0x8F * Math.Max(on, 0.45f * hover)); // what is not taken yet stays dark, as in the passive tree
                    Centre(Own(pet, "pact_i" + k), p, IconOf(k), 1, grey << 16 | grey << 8 | grey);
                }
                string frame = size == Size.Main ? "pact_m" : Named(k) ? "pact_g" : "pact_s";
                if (seal is not null) DrawWax(fit, seal, a * SealsState.Passives + k, p, pet >= 0 ? on : 0, hover);
                else
                {
                    Centre(frame + (can ? 1 : 0), p, full, 1, pet >= 0 ? 0xFFFFFF : 0x808080u);
                    Centre(frame + 2, p, full, on);
                }
                if (can && k == have) Centre("pact_glow", p, full * 1.5f, 0.16f + 0.10f * MathF.Sin(_time * 3));
                if (burst < 0.7f) { float t = burst / 0.7f; Centre("pact_burst", p, full * (1.1f + (size == Size.Main ? 1.6f : 0.9f) * MathF.Sqrt(t)), 0.65f * (1 - t) * (1 - t)); }
            }

            (float X, float Y) middle = At(a, 0, PetAway);
            bool here = Near(middle, 56);
            float lit = Lit(new Box(a, -9, 0, 0), here);
            if (pet >= 0) { Centre("pact_glow", middle, 192, 0.20f + 0.06f * MathF.Sin(_time * 1.3f + a) + 0.15f * lit); Centre("pact_face" + pet, middle, 93, 1); }
            else Centre("pact_plus", middle, 60, 0.7f + 0.3f * lit);
            Centre("pact_ring", middle, 120, 1);
            Centre("pact_ring_on", middle, 120, pet >= 0 ? 1 : lit);
            if (pet >= 0) Centre("pets_lv" + LevelOf(pet), (middle.X, middle.Y + 52), 42, 1);
            if (here) { click = () => Try(() => ChooseBattlePet(DropSlots + arm)); if (pet >= 0) _panelArm = a; }
            if (here && pet < 0) fit.Image(Picture("pact_choose"), middle.X - 120, middle.Y + 66, 240, 45, lit);
        }

        screen.Image(Picture("pact_title"), 190, 34, 300, 66, 1);
        Button("return", back, () => Try(ClosePact));

        if (_fold[0] < 1)
        {
            Fit panel = screen with { Left = screen.Left + leftBy * screen.Scale };
            if (first < 0) panel.Image(Picture("pact_empty"), PanelX, PanelY, 378, 186, 1);
            else
            {
                DrawPactPanel(panel, first, PetOf(first), _reach[first]);
                click = DrawWord(panel, mouse, PetOf(first), "word_small", PanelX + 84, PanelY + 604, WordWide(PetOf(first), false), PanelX + 172, PanelY + 392, 1, _reach[first] >= Nodes.Length ? 0xFFFFFF : 0x909090u) ?? click;
            }
        }
        if (_fold[1] < 1)
        {
            Fit side = screen with { Left = screen.Left + rightBy * screen.Scale };
            side.Image(Picture("pact_side"), SideX, PanelY, 378, 210, 1);
            side.Image(Picture("pact_d" + left), SideX + 300, PanelY + 25, 60, 36, 1);
            for (int i = 0; i < 2; i++)
            {
                int count = Enumerable.Range(0, Arms).Sum(a => PetOf(a) is >= 0 and int pet ? Nodes.Take(_pact[pet]).Count(n => (int)n.Size == i) : 0);
                side.Image(Picture("pact_d" + count), SideX + 262, PanelY + 97 + 48 * i, 50, 30, 1);
            }
            Button("auto", AutoButton, AutoAllocate, rightBy);
            Button("reset", ResetButton, ResetPact, rightBy);
            side.Image(Picture("pact_hint"), SideX + 4, PanelY + 298, 330, 108, 1 - Math.Max(_pan.X, 0) / 90); // no box of its own: away before passives come under it
        }
        Handle(0, foldLeft);
        Handle(1, foldRight);

        if (!menu && sealOver >= 0 && (_placed[sealOver] is not null || tip.Arm < 0 || PetOf(tip.Arm) < 0))
        {
            ((float x, float y), float size) = SpotOf(sealOver);
            (float after, float before, float middle) = (x + _pan.X + size / 2 + 12, x + _pan.X - size / 2 - 12, y + _pan.Y);
            if (_placed[sealOver] is { } seal) DrawSealTip(screen, seal, after, before, middle, Idle(sealOver), "Right-click to change it");
            else DrawPlaceTip(screen, sealOver, after, before, middle);
        }
        else if (!menu && tip.Arm >= 0 && PetOf(tip.Arm) >= 0)
        {
            (float x, float y) = At(tip.Arm, Nodes[tip.Node].Angle, Nodes[tip.Node].Away);
            DrawPassiveTip(screen, PetOf(tip.Arm), tip.Node, (x + _pan.X, y + _pan.Y), left);
        }
        if (menu) click = DrawSealMenu(screen, mouse, sx, sy);
        if (mouse.RightClicked && mouse.IsHovered && !_dragging)
        {
            Action? right = sealOver >= 0 ? () => OpenSealMenu(sealOver) : menu && !_menuBox.Has(sx, sy) ? () => _sealPlace = -1 : null;
            if (right is not null) _context!.Scheduler.RunOnGameThread(right);
        }
        // The mouse went down on an empty place: from here on it holds the board. A second click there brings the board back to the middle.
        if (mouse.LeftClicked)
        {
            _dragging = false; _glide = (0, 0);
            _grab = click is null && onBoard ? (sx - _pan.X, sy - _pan.Y) : null;
            _centring = _grab is not null && mouse.DoubleClicked;
        }
        return click;
    }

    /// <summary>All the pet's passives with their bonuses; those the light has reached are lit, and of the main buff the levels the pet has.</summary>
    void DrawPactPanel(Fit fit, int arm, int pet, float reach)
    {
        const float w = 384, h = 804;
        void Strip(string name, float from, float to) => fit.Image(Picture(name), PanelX, PanelY + from, w, to - from, 1, 0xFFFFFF, 0, from / h, 1, to / h);
        float y = 114;
        Strip("pact_p" + pet, 0, y);
        for (int k = 0; k < Nodes.Length; k++)
        {
            float high = Nodes[k].Size == Size.Main ? 31 + 27 * (LevelOf(pet) + (AtLast(pet) ? 1 : 0)) : Named(k) ? 93 : 30;
            if (Nodes[k].Size == Size.Main) Strip("pact_p" + pet, y, h);
            SealItem? seal = Nodes[k].Size == Size.Main ? null : _placed[arm * SealsState.Passives + k];
            if (seal is null)
            {
                if (Nodes[k].Size != Size.Main) Strip("pact_p" + pet, y, y + high);
                if (reach >= k + 1) Strip($"pact_p{pet}_on", y, y + high);
            }
            else
            {
                // The Seal in place of the passive's text, on a piece of the panel without any.
                bool lit = reach >= k + 1;
                fit.Image(Picture("pact_p" + pet), PanelX, PanelY + y, w, high, 1, 0xFFFFFF, 0, 105 / h, 1, 110 / h);
                float wax = Named(k) ? 58 : 30, text = PanelX + 24 + wax + 8;
                fit.Image(Picture("seal_r" + WaxOf(seal)), PanelX + 22, PanelY + y + (Named(k) ? 6 : -1), wax, wax, 1, lit ? 0xFFFFFF : 0x808080u);
                Write(fit, seal.Name, text, PanelY + y + (Named(k) ? 8 : -1), lit ? ColourOf(seal) : 0x5F747D, 1, PanelX + w - 20 - text, 19);
                if (Named(k)) Write(fit, seal.Base, text, PanelY + y + 34, 0x5F747D, 1, PanelX + w - 20 - text, 18);
            }
            y += high;
        }
        fit.Image(Picture("pets_lv" + LevelOf(pet)), PanelX + w - 66, PanelY + 20, 42, 42, 1);
    }

    void DrawPassiveTip(Fit fit, int pet, int node, (float X, float Y) at, int left)
    {
        (_, _, Size size, float h) = Nodes[node];
        float w = size == Size.Main ? 510 : 420, half = FrameOf(node) / 2 + 12, more = size == Size.Main ? 0 : 40;
        float x = Math.Max(20, at.X + half + w > ArtWidth - 20 ? at.X - half - w : at.X + half), y = Math.Clamp(at.Y - h / 2, 20, ArtHeight - 20 - h - more);
        if (size == Size.Main)
        {
            float reached = 85 + 27 * (LevelOf(pet) + (AtLast(pet) ? 1 : 0));
            fit.Image(Picture(Own(pet, "pact_t9")), x, y, w, reached, 1, 0xFFFFFF, 0, 0, 1, reached / h);
            fit.Image(Picture(Own(pet, "pact_t9_off")), x, y + reached, w, h - reached, 1, 0xFFFFFF, 0, reached / h, 1, 1);
            fit.Image(Picture(WordBox(pet)), x + 15, y + h + 206 > ArtHeight ? y - 206 : y + h + 8, 480, 198, 1); // the text follows the mouse, so its word cannot be clicked
        }
        else
        {
            const string help = "Right-click to place a Pact Seal";
            fit.Image(Picture(Own(pet, "pact_t" + node)), x, y, w, h, 1);
            Slice(fit, "seal_tip", new(x, y + h + 4, w, 36));
            Write(fit, help, x + (w - WidthOf(help, 18)) / 2, y + h + 8, Cream, size: 18);
        }
        int state = node < _pact[pet] ? 1 : node < _pact[pet] + left ? 0 : 2;
        fit.Image(Picture("pact_state" + state), x + (w - 420) / 2, y + h - 38, 420, 30, 1);
    }

    /// <summary>Dust in the light of the middle, slow and warm.</summary>
    void Motes(Fit fit)
    {
        for (int i = 0; i < 60; i++)
        {
            float[] s = _seeds[i];
            float u = (s[1] + _time * 0.018f * (0.5f + s[3])) % 1, x = ((s[0] * ArtWidth + _pan.X * 0.5f) % ArtWidth + ArtWidth) % ArtWidth + 40 * MathF.Sin(_time * 0.2f * (0.5f + s[2]) + s[0] * 20), y = ArtHeight * (1 - u) + _pan.Y * 0.5f, size = 5 + 11 * s[4] * s[4];
            fit.Image(Picture("dot"), x - size / 2, y - size / 2, size, size, 0.42f * MathF.Sin(MathF.PI * u) * (0.6f + 0.4f * MathF.Sin(_time * (0.5f + s[2]) + s[3] * 9)), 0x7EB4E8);
        }
    }

    /// <summary>The way in from My Pets, at the right of the battle pets.</summary>
    Action? DrawEmblem(Fit fit, bool hovered, float mx, float my)
    {
        bool over = hovered && EmblemArea.Has(mx, my);
        float lit = Lit(EmblemArea, over), grow = 5 * lit;
        fit.Image(Picture("pact_glow"), Emblem.X - 33, Emblem.Y - 33, 150, 150, 0.22f + 0.10f * MathF.Sin(_time * 1.8f) + 0.55f * lit);
        fit.Image(Picture("pact_emblem"), Emblem.X - grow, Emblem.Y - grow, Emblem.W + 2 * grow, Emblem.H + 2 * grow, 1);
        fit.Image(Picture("pact_word"), EmblemWord.X, EmblemWord.Y, EmblemWord.W, EmblemWord.H, 1 - lit);
        fit.Image(Picture("pact_word_hover"), EmblemWord.X, EmblemWord.Y, EmblemWord.W, EmblemWord.H, lit);
        return over ? () => Try(OpenPact) : null;
    }
}
