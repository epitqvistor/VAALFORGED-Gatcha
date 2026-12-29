using System.Globalization;
using System.Text.RegularExpressions;

namespace Vaalytics.Mods.PetShopTest.Client;

/// <summary>Which part of the tree of upgrades is seen, and how large. Its screen is the 1920 x 1080 picture; the middle of the tree lies at (960, 590) at first.</summary>
sealed class UpgradesView
{
    internal const float Least = 0.42f, Most = 1.5f, Whole = 0.462f, MiddleX = 960, MiddleY = 590, SmallFrom = 0.36f;
    const float FarX = 2000, FarY = 950;
    static readonly int Sealed = Upgrades.Find("beneath-0");

    internal float X, Y, Zoom = Whole;
    internal int Reborn;
    /// <summary>What of the picture the screen shows; a wide screen shows more than 1920.</summary>
    internal (float Left, float Top, float Right, float Bottom) Screen = (0, 0, 1920, 1080);
    (float X, float Y, float Zoom, float Speed)? _aim;

    void Clamp() => (X, Y, Zoom) = (Math.Clamp(X, -FarX, FarX), Math.Clamp(Y, -FarY, FarY), Math.Clamp(Zoom, Least, Most));

    internal void Drag(float dx, float dy) { _aim = null; X -= dx / Zoom; Y -= dy / Zoom; Clamp(); }

    /// <summary>Zooms at once; what lies under the mouse stays there.</summary>
    internal void Wheel(float ticks, float mx, float my)
    {
        float zoom = Math.Clamp(Zoom * MathF.Exp(ticks * 0.14f), Least, Most), x = X + (mx - MiddleX) / Zoom, y = Y + (my - MiddleY) / Zoom;
        (X, Y, Zoom) = (x - (mx - MiddleX) / zoom, y - (my - MiddleY) / zoom, zoom);
        Clamp();
    }

    /// <summary>The same, but the view glides there.</summary>
    internal void Roll(float ticks, float mx, float my)
    {
        UpgradesView aim = new() { X = _aim?.X ?? X, Y = _aim?.Y ?? Y, Zoom = _aim?.Zoom ?? Zoom };
        aim.Wheel(ticks, mx, my);
        _aim = (aim.X, aim.Y, aim.Zoom, 14);
    }

    internal void Home(float speed = 5) => _aim = (0, 0, Whole, speed);

    internal void Stop() => _aim = null;

    internal void Step(float seconds)
    {
        if (_aim is not { } aim) return;
        float near = 1 - MathF.Exp(-seconds * aim.Speed);
        Zoom *= MathF.Pow(aim.Zoom / Zoom, near); X += (aim.X - X) * near; Y += (aim.Y - Y) * near;
        if (MathF.Abs(aim.Zoom / Zoom - 1) < 0.001f && MathF.Abs(aim.X - X) + MathF.Abs(aim.Y - Y) < 0.8f) { (X, Y, Zoom) = (aim.X, aim.Y, aim.Zoom); _aim = null; }
    }

    internal (float X, float Y) ToScreen(float x, float y) => (MiddleX + (x - X) * Zoom, MiddleY + (y - Y) * Zoom);

    internal bool Sees(float x, float y, float r)
    {
        (float a, float b) = ToScreen(x, y);
        r *= Zoom;
        return a + r > Screen.Left && a - r < Screen.Right && b + r > Screen.Top && b - r < Screen.Bottom;
    }

    /// <summary>How wide a node is in the tree. A small one is drawn larger when the whole tree is seen, so that its picture can be read.</summary>
    internal float SizeOf(int node) => Upgrades.All[node].Kind switch { 'K' => 204, 'N' => 116, _ => 70 * Math.Max(1, SmallFrom / Zoom) };

    /// <summary>Whether a node is shown: those beneath only after the first rebirth.</summary>
    internal bool Shows(int node) => Reborn > 0 || !Upgrades.All[node].Beneath;

    /// <summary>The node at a place of the screen, or -1.</summary>
    internal int Pick(float mx, float my)
    {
        int found = -1;
        float best = float.MaxValue;
        for (int i = 0; i < Upgrades.All.Length; i++)
        {
            if (!Shows(i) && i != Sealed) continue;
            (float x, float y) = ToScreen(Upgrades.All[i].X, Upgrades.All[i].Y);
            float far = MathF.Sqrt((x - mx) * (x - mx) + (y - my) * (y - my));
            if (far < best && far < Math.Max(11, SizeOf(i) / 2 * Zoom)) (found, best) = (i, far);
        }
        return found;
    }
}

/// <summary>What the player plans on the tree before it is applied.</summary>
sealed class UpgradesPlan(UpgradesState state)
{
    internal UpgradesState State { get; } = state;
    internal HashSet<int> Taken { get; } = Upgrades.Mend(state.Taken.Where(id => id is not null), Upgrades.Points(state.Total), state.Reborn);
    internal HashSet<int> Wished { get; private set; } = Upgrades.Mend(state.Taken.Where(id => id is not null), Upgrades.Points(state.Total), state.Reborn);

    internal int Above => Wished.Count(i => !Upgrades.All[i].Beneath);
    internal int Left => Upgrades.Points(State.Total) - Above;
    internal int HollowLeft => State.Reborn - (Wished.Count - Above);
    internal bool Changed => !Wished.SetEquals(Taken);

    internal bool IsSealed(int node) => State.Reborn == 0 && Upgrades.All[node].Beneath;
    internal int LeftFor(int node) => Upgrades.All[node].Beneath ? HollowLeft : Left;

    /// <summary>What a click on this node would take, itself last; empty when it would take nothing.</summary>
    internal int[] WayOf(int node)
    {
        int[] way = IsSealed(node) ? [] : Upgrades.WayTo(Wished, node);
        return way.Length <= LeftFor(node) ? way : [];
    }

    /// <summary>Plans a node with the way to it, or takes it back when no other needs it.</summary>
    internal void Click(int node)
    {
        if (!Wished.Contains(node)) Wished.UnionWith(WayOf(node));
        else if (Upgrades.MayRemove(Wished, node)) Wished.Remove(node);
    }

    internal void Cancel() => Wished = [.. Taken];
    internal void RefundAll() => Wished = [];

    /// <summary>What a rebirth asks for, how much of it there is, and whether that is enough.</summary>
    internal (string Text, bool Met)[] Needs
    {
        get
        {
            static (string, bool) Need(int have, int need, string what) => (string.Create(CultureInfo.InvariantCulture, $"{Math.Min(have, need):N0} / {need:N0} {what}"), have >= need);
            return [Need(Taken.Count(i => !Upgrades.All[i].Beneath), Upgrades.RebirthNeeds, "points allocated"), Need(State.Gathered, Upgrades.RebirthShards, "shards gathered"), Need(State.Stones, Upgrades.RebirthStones, "Voidstones socketed")];
        }
    }

    /// <summary>Why there can be no rebirth now, or nothing.</summary>
    internal string NoRebirth => State.Reborn >= Upgrades.MostReborn ? "Reborn six times, nothing more lies beneath"
        : Needs.Any(n => !n.Met) ? "Not yet"
        : Changed ? "Apply or cancel your changes first" : "";
}

/// <summary>The words of the window about nodes.</summary>
static partial class UpgradesText
{
    internal sealed record Tip(string Title, string Sub, string[] Lines, string Note, string Message, bool Bad);

    internal static Tip Of(UpgradesPlan plan, int node)
    {
        UpgradeNode n = Upgrades.All[node];
        if (plan.IsSealed(node)) return new("Something Sealed", "", ["It lies under the Reliquary and does not answer"], "", "Rebirth to see what it is", true);
        string sub = $"{n.Arm}, {n.Kind switch { 'K' => "keystone", 'N' => "notable upgrade", _ => "upgrade" }}";
        if (!Upgrades.Open(node)) return new(n.Name, sub, n.Lines, "", "Not built yet", true);
        string note = Upgrades.IsBuilt(node) ? "" : "Not built yet: gives nothing";
        if (plan.Wished.Contains(node))
            return Upgrades.MayRemove(plan.Wished, node) ? new(n.Name, sub, n.Lines, note, "Click to refund this point", false) : new(n.Name, sub, n.Lines, note, "Other upgrades depend on this one", true);
        int need = Upgrades.WayTo(plan.Wished, node).Length, have = plan.LeftFor(node);
        string points = (n.Beneath ? "Hollow Point" : "point") + (need == 1 ? "" : "s");
        return need > have ? new(n.Name, sub, n.Lines, note, $"Needs {need} {points}, you have {have}", true)
            : new(n.Name, sub, n.Lines, note, need > 1 ? $"Click to allocate the path ({need} {points})" : "Click to allocate", false);
    }

    /// <summary>What the wished nodes give: keystones with their lines, then the other lines, equal ones added up. Kind: 2 the name of a keystone, 1 its line, 0 another line.
    /// Nodes that do nothing yet are not named.</summary>
    internal static List<(string Text, int Kind)> Stats(UpgradesPlan plan)
    {
        List<(string Text, int Kind)> found = [];
        List<(string Before, decimal Sum, string After)> rest = [];
        foreach (int node in plan.Wished.Order().Where(Upgrades.IsBuilt))
        {
            UpgradeNode n = Upgrades.All[node];
            if (n.Kind == 'K') { found.Add((n.Name, 2)); found.AddRange(n.Lines.Select(l => (l, 1))); continue; }
            Match number = n.Lines.Length == 1 ? Number().Match(n.Lines[0]) : Match.Empty;
            if (!number.Success) { rest.Add((string.Join(' ', n.Lines), 0, "")); continue; }
            (string before, string after) = (number.Groups[1].Value, number.Groups[3].Value);
            decimal value = decimal.Parse(number.Groups[2].Value, CultureInfo.InvariantCulture);
            int same = rest.FindIndex(r => r.Before == before && r.After == after && r.After.Length > 0);
            if (same < 0) rest.Add((before, value, after)); else rest[same] = (before, rest[same].Sum + value, after);
        }
        found.AddRange(rest.Select(r => (r.After.Length == 0 && r.Sum == 0 ? r.Before : r.Before + r.Sum.ToString("0.#", CultureInfo.InvariantCulture) + r.After, 0)));
        return found;
    }

    [GeneratedRegex(@"^(\D*?)(\d+(?:\.\d+)?)(.*)$")]
    private static partial Regex Number();
}
