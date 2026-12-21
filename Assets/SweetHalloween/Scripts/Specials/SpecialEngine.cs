using System;
using System.Collections.Generic;
using static SpecialKind;

// Resolve against a frozen board. The caller applies this union once, then checks connectivity.
// Axes rotate clockwise in board coordinates: east, southeast, southwest, west, northwest, northeast.
public sealed class SpecialEngine
{
    // Same fixed step only. Prefer an occupied cell to the ceiling, then stable cell ID.
    // Duplicate trigger/collision callbacks and their delivery order carry no priority.
    public static int Contact(int current, int candidate) =>
        current < 0 ? candidate : candidate < 0 ? current : Math.Min(current, candidate);

    readonly BoardEngine board;
    readonly SortedSet<int> hits = new();
    readonly List<int> group = new();
    readonly HashSet<int> jumped = new();
    readonly Dictionary<int, int> portals;
    bool piercing;

    public SpecialEngine(BoardEngine board, Dictionary<int, int> portals = null)
    {
        this.board = board;
        this.portals = portals;
    }

    static int Row(int cell) => cell / BoardEngine.Width;
    static int Q(int cell) => cell % BoardEngine.Width - Row(cell) / 2;
    static int Distance(int a, int b)
    {
        int x = Q(a) - Q(b), z = Row(a) - Row(b);
        return Math.Max(Math.Abs(x + z), Math.Max(Math.Abs(x), Math.Abs(z)));
    }

    int Step(int cell, int direction)
    {
        int r = Row(cell), q = Q(cell);
        switch (direction % 6)
        {
            case 0: q++; break;
            case 1: r++; break;
            case 2: q--; r++; break;
            case 3: q--; break;
            case 4: r--; break;
            case 5: q++; r--; break;
        }
        int c = q + r / 2;
        return (uint)c < BoardEngine.Width && (uint)r < board.Count / BoardEngine.Width
            ? r * BoardEngine.Width + c : -1;
    }

    bool Color(int cell) => board[cell] is >= 1 and <= 5;

    void Hit(int cell)
    {
        if (board[cell] != 0 && board[cell] != BoardEngine.Center &&
            (piercing || board[cell] != BoardEngine.Stone)) hits.Add(cell);
    }

    void Blast(int cell, int radius)
    {
        int width = BoardEngine.Width;
        for (int i = Math.Max(0, (Row(cell) - radius) * width);
             i < Math.Min(board.Count, (Row(cell) + radius + 1) * width); i++)
            if (Distance(i, cell) <= radius) Hit(i);
    }

    int Nearest(int cell, bool colorsOnly)
    {
        int best = -1, distance = int.MaxValue;
        for (int i = 0; i < board.Count; i++)
        {
            if (jumped.Contains(i) || board[i] == 0 || board[i] == BoardEngine.Center ||
                board[i] == BoardEngine.Stone || (colorsOnly && !Color(i))) continue;
            int d = Distance(i, cell);
            if (d >= distance) continue;
            best = i;
            distance = d;
        }
        return best;
    }

    void Chain(int cell, int count, bool blast = false, bool phase = false)
    {
        for (int n = 0; n < count; n++)
        {
            int next = -1;
            if (n == 0 && !jumped.Contains(cell) && board[cell] != 0 &&
                board[cell] != BoardEngine.Center && board[cell] != BoardEngine.Stone) next = cell;
            else if (phase) next = Nearest(cell, false);
            else
                foreach (int id in board.Neighbors(cell))
                    if (!jumped.Contains(id) && board[id] != 0 && board[id] != BoardEngine.Center &&
                        board[id] != BoardEngine.Stone && (next < 0 || id < next)) next = id;
            if (next < 0) break;
            jumped.Add(next);
            if (blast) Blast(next, 1);
            else Hit(next);
            cell = next;
        }
    }

    int Ray(int source, int direction, int budget = int.MaxValue, Action<int> each = null)
    {
        int end = source;
        var visited = new HashSet<int>();
        for (int cell = source; cell >= 0 && budget > 0 && visited.Add(cell); cell = Step(cell, direction))
        {
            if (portals != null && portals.TryGetValue(cell, out int exit))
            {
                if ((uint)exit >= board.Count || !visited.Add(exit)) break;
                cell = exit;
                continue;
            }
            if (board[cell] == 0 || board[cell] == BoardEngine.Center) continue;
            if (board[cell] == BoardEngine.Stone && !piercing) break;
            Hit(cell);
            each?.Invoke(cell);
            end = cell;
            budget--;
            if (!piercing && !Color(cell)) break;
        }
        return end;
    }

    void Line(int cell, int axis, bool chain = false)
    {
        int first = Ray(cell, axis);
        int last = Ray(cell, axis + 3);
        if (chain)
        {
            Chain(first, 4);
            Chain(last, 4);
        }
    }

    void Parallel(int cell, int axis, bool fire)
    {
        foreach (int id in new[] { cell, Step(cell, axis + 1), Step(cell, axis + 4) })
        {
            if (id < 0) continue;
            if (fire) Ray(id, axis, 6);
            else Line(id, axis);
        }
    }

    void ColorSweep(int start, int axis, SpecialKind partner)
    {
        int target = Color(start) ? start : Nearest(start, true);
        if (target < 0) return;
        int color = board[target], second = 0;
        if (partner == Rainbow)
            for (int i = start; i >= 0; i = Step(i, axis))
                if (Color(i) && board[i] != color) { second = board[i]; break; }
        for (int i = 0; i < board.Count; i++)
            if (board[i] == color || (second != 0 && board[i] == second))
            {
                if (partner == Pumpkin) Blast(i, 1);
                else if (partner == Rocket) Line(i, 0);
                else if (partner == Thunder) { Hit(i); Chain(i, 4); }
                else Hit(i);
            }
    }

    int Behind(int start, int direction)
    {
        // Phase through a front cover or group. At the rear edge fall back to the contact color.
        for (int i = Step(start, direction); i >= 0; i = Step(i, direction))
            if (Color(i) && !hits.Contains(i)) return i;
        return start;
    }

    void Group(int cell)
    {
        board.Match(cell, group);
        foreach (int i in group) Hit(i);
    }

    public IReadOnlyCollection<int> Targets(int cell, int direction, SpecialKind first, SpecialKind second = None)
    {
        hits.Clear();
        jumped.Clear();
        if ((uint)cell >= board.Count || direction < 0 || direction > 5 || first == None) return hits;
        if (second != None && (int)first > (int)second) (first, second) = (second, first);
        piercing = first == Inferno || second == Inferno;
        if (first == Ghost || second == Ghost) cell = Behind(cell, direction);
        switch (first, second)
        {
            case (Pumpkin, None): Blast(cell, 1); break;
            case (Pumpkin, Pumpkin): Blast(cell, 3); break;
            case (Pumpkin, Rocket): Parallel(cell, direction, false); break;
            case (Pumpkin, Thunder): Chain(cell, 4, blast: true); break;
            case (Pumpkin, Rainbow): ColorSweep(cell, direction, Pumpkin); break;
            case (Pumpkin, Ghost): Blast(cell, 2); break;
            case (Pumpkin, Inferno): Ray(cell, direction, 6, i => Blast(i, 1)); break;
            case (Rocket, None):
            case (Rocket, Ghost): Line(cell, direction); break;
            case (Rocket, Rocket):
                for (int i = 0; i < 3; i++) Line(cell, i);
                break;
            case (Rocket, Thunder): Line(cell, direction, chain: true); break;
            case (Rocket, Rainbow): ColorSweep(cell, direction, Rocket); break;
            case (Rocket, Inferno): Parallel(cell, direction, true); break;
            case (Thunder, None): Chain(cell, 4); break;
            case (Thunder, Thunder): Chain(cell, 8); break;
            case (Thunder, Rainbow): ColorSweep(cell, direction, Thunder); break;
            case (Thunder, Ghost): Chain(cell, 4, phase: true); break;
            case (Thunder, Inferno): Ray(cell, direction, 6, i => Chain(i, 2)); break;
            case (Rainbow, None):
            case (Rainbow, Ghost):
            case (Rainbow, Rainbow): ColorSweep(cell, direction, second); break;
            case (Rainbow, Inferno): ColorSweep(cell, direction, None); Ray(cell, direction, 6); break;
            case (Ghost, None): Group(cell); break;
            case (Ghost, Ghost): Group(cell); Group(Behind(cell, direction)); break;
            case (Ghost, Inferno):
            case (Inferno, None): Ray(cell, direction, 6); break;
            case (Inferno, Inferno):
                for (int i = 0; i < 6; i++) Ray(cell, i, 6);
                break;
            default: throw new ArgumentOutOfRangeException(nameof(first));
        }
        return hits;
    }
}
