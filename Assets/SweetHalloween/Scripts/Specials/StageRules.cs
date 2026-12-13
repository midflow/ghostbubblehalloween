using System;
using System.Collections.Generic;

public enum CoverKind { None, Wax, Stone, Frozen, Web, Lock, Curse, Mystery, Shield, Portal, Barrier }
public enum GoalKind
{
    ClearBubbles, CollectColors, RescueGhosts, CollectStars, BreakObstacles,
    ReachScore, CreateSpecials, ActivateCombos, DefeatBoss, PrecisionClear
}

// Cover codes 31–105 store the hidden color in the ones digit. The 11–25
// range is reserved for older campaign wax, damaged wax and stone.
public static class CoverRules
{
    public static CoverKind Kind(int tile) => tile switch
    {
        20 => CoverKind.Stone,
        >= 11 and <= 15 or >= 21 and <= 25 => CoverKind.Wax,
        >= 31 and <= 105 when tile % 10 is >= 1 and <= 5 => (CoverKind)(tile / 10),
        _ => CoverKind.None
    };

    public static int Encode(CoverKind kind, int color)
    {
        if (kind < CoverKind.Frozen || kind > CoverKind.Barrier || color < 1 || color > 5)
            throw new ArgumentException("Invalid cover/color");
        return (int)kind * 10 + color;
    }

    // Guaranteed minimum progress from a matching key or nearby normal match.
    // In particular, no stage requires a paid resource or an earned special.
    public static int Damage(int tile, bool inferno, int key, bool adjacentMatch, int seed, int cell)
    {
        int color = tile % 10;
        switch (Kind(tile))
        {
            case CoverKind.Wax: return inferno || tile >= 21 ? color : tile + 10;
            case CoverKind.Stone: return inferno ? 0 : tile;
            // Ice never converts to a Web. Only an actual Web can release a prisoner.
            case CoverKind.Frozen:
            case CoverKind.Web:
            case CoverKind.Curse: return color;
            case CoverKind.Lock: return key == color ? color : tile;
            case CoverKind.Mystery: return 1 + (int)(unchecked((uint)(seed ^ cell * 2654435761u)) % 5);
            case CoverKind.Shield: return Encode(CoverKind.Frozen, color);
            case CoverKind.Barrier:
            case CoverKind.Portal: return adjacentMatch ? color : tile;
            default: return tile;
        }
    }
}

public sealed class StageGoal
{
    public readonly GoalKind Kind;
    public readonly int Amount;
    public readonly int Color;
    public int Progress { get; internal set; }
    public bool Completed => Progress >= Amount;

    public StageGoal(string specification)
    {
        string[] parts = specification.Split(':');
        if (parts.Length < 2 || !Enum.TryParse(parts[0], out Kind) || Enum.GetName(typeof(GoalKind), Kind) != parts[0] ||
            !int.TryParse(parts[1], out Amount) || Amount <= 0)
            throw new FormatException("Invalid objective " + specification);
        if (Kind == GoalKind.CollectColors)
        {
            if (parts.Length != 3 || !int.TryParse(parts[2], out Color) || Color < 1 || Color > 5)
                throw new FormatException("Missing objective color");
        }
        else if (parts.Length != 2) throw new FormatException("Unexpected objective parameter");
    }
}

// Counters are accumulated once per actual removal. Per-shot credit is sequenced
// separately, after all simultaneous hits and all detached groups have committed.
public sealed class StageRules
{
    public readonly Dictionary<int, int> Portals = new();
    public readonly Dictionary<int, CoverKind> Covers = new();
    public readonly List<StageGoal> Goals = new();
    readonly int[] colors = new int[6];
    int total, breaks, rescues, created, combos, lastSequence;
    public int Removed => total;
    public int Broken => breaks;
    public int[] Save() => new[] {total, breaks, rescues, created, combos, lastSequence,
        colors[1], colors[2], colors[3], colors[4], colors[5]};

    public static bool ValidCounters(int[] data) =>
        data != null && data.Length == 11 && !Array.Exists(data, value => value < 0) &&
        data[2] <= data[1] && (long)data[3] + data[4] <= data[5] &&
        (long)data[6] + data[7] + data[8] + data[9] + data[10] <= data[0];

    public void Restore(int[] data)
    {
        if (!ValidCounters(data)) throw new ArgumentException("Invalid stage counters");
        total = data[0];
        breaks = data[1];
        rescues = data[2];
        created = data[3];
        combos = data[4];
        lastSequence = data[5];
        Array.Copy(data, 6, colors, 1, 5);
    }

    public StageRules(string covers = "", string goals = "")
    {
        int entrance = -1;
        foreach (var point in covers.Split(new[]{','}, StringSplitOptions.RemoveEmptyEntries))
        {
            string[] parts = point.Split(':');
            if (parts.Length != 2 || !int.TryParse(parts[0], out int cell) || cell < 0 || cell >= 770 ||
                !Enum.TryParse(parts[1], out CoverKind kind) || kind < CoverKind.Frozen || kind > CoverKind.Barrier ||
                Enum.GetName(typeof(CoverKind), kind) != parts[1])
                throw new FormatException("Invalid obstacle " + point);
            Covers.Add(cell, kind);
            if (kind != CoverKind.Portal) continue;
            if (entrance < 0) entrance = cell;
            else
            {
                Portals.Add(cell, entrance);
                Portals.Add(entrance, cell);
                entrance = -1;
            }
        }
        if (entrance >= 0) throw new FormatException("Portals must be paired");
        foreach (var spec in goals.Split(new[]{','}, StringSplitOptions.RemoveEmptyEntries))
        {
            var goal = new StageGoal(spec);
            if (Goals.Exists(entry => entry.Kind == goal.Kind && entry.Color == goal.Color))
                throw new FormatException("Duplicate objective " + spec);
            Goals.Add(goal);
        }
    }

    public void Remove(int tile)
    {
        if (tile == 0 || tile == BoardEngine.Center) return;
        total++;
        if (tile >= 1 && tile <= 5) colors[tile]++;
        else Break(tile);
    }

    public void Break(int tile)
    {
        breaks++;
        if (CoverRules.Kind(tile) == CoverKind.Web) rescues++;
    }

    public bool Evaluate(int sequence, int score, int stars, bool cleared, bool released,
                         bool earned, bool pair)
    {
        if (sequence <= lastSequence) throw new InvalidOperationException("Duplicate objective credit");
        lastSequence = sequence;
        if (earned) created++;
        if (pair) combos++;
        bool complete = true;
        foreach (var goal in Goals)
        {
            goal.Progress = goal.Kind switch
            {
                GoalKind.ClearBubbles => total,
                GoalKind.CollectColors => colors[goal.Color],
                GoalKind.RescueGhosts => rescues + (released ? 1 : 0),
                GoalKind.CollectStars => stars,
                GoalKind.BreakObstacles => breaks,
                GoalKind.ReachScore => score,
                GoalKind.CreateSpecials => created,
                GoalKind.ActivateCombos => combos,
                GoalKind.DefeatBoss => total + 3 * breaks + 10 * combos,
                GoalKind.PrecisionClear => cleared && sequence <= goal.Amount ? goal.Amount : 0,
                _ => throw new InvalidOperationException()
            };
            complete &= goal.Completed;
        }
        return complete;
    }
}
