using System;
using System.Collections.Generic;
using UnityEngine;

// Scene-owned binding. Transforms can move or rotate without changing adjacency.
public sealed class BoardView
{
    public readonly BoardEngine Model;
    readonly List<GameObject> squares;
    readonly ball[] views;
    readonly List<int> group = new();
    readonly HashSet<int> adjacentCovers = new();
    readonly SpecialEngine effects;
    public readonly StageRules Stage;
    public event Action<Vector3> GhostFreed;

    void NotifyRescue(int tile,int cell)
    {
        if (GhostFreed != null && CoverRules.Kind(tile) == CoverKind.Web)
            GhostFreed(squares[cell].transform.position);
    }
    public int Fallen { get; private set; }
    public int Matched { get; private set; }
    public bool HasRemainingColors
    {
        get
        {
            for (int i = 0; i < Model.Count; i++)
                if (Model[i] != 0 && Model[i] != BoardEngine.Center && Model[i] != BoardEngine.Stone) return true;
            return false;
        }
    }

    public BoardView(List<GameObject> squares)
    {
        this.squares = squares;
        Model = new BoardEngine(squares.Count / BoardEngine.Width);
        views = new ball[Model.Count];
        Stage = ChallengeRun.Active ? ChallengeRun.Open() : SpecialDisplay.ReadStage(mainscript.Instance.currentLevel);
        foreach (int id in Stage.Covers.Keys)
            if (id >= Model.Count || LevelData.map[id] is < 1 or > 6)
                throw new FormatException($"Cover must reference an opening color at cell {id}");
        effects = new SpecialEngine(Model, Stage.Portals);
    }

    public void Bind(int cell, ball bubble, int tile)
    {
        if (Stage.Covers.TryGetValue(cell, out var cover))
        {
            tile = CoverRules.Encode(cover, tile);
            Stage.Covers.Remove(cell);
        }
        RestoreTile(cell, bubble, tile);
    }

    public void RestoreTile(int cell, ball bubble, int tile)
    {
        var square = squares[cell].GetComponent<Grid>();
        if (bubble.Cell >= 0 || square.Busy != null || !Model.Place(cell, tile))
            throw new InvalidOperationException($"Invalid occupancy {cell}, tile {tile}");
        views[cell] = bubble;
        bubble.Cell = cell;
        square.Busy = bubble.gameObject;
        if (tile is >= 21 and <= 25) bubble.RemoveWax(1);
        if (tile >= 31) SpecialDisplay.Cover(bubble, tile);
        if (ChallengeRun.Mode == ChallengeMode.Precision && bubble.isTarget)
            SpecialDisplay.MarkTarget(bubble);
    }

    public void Unbind(ball bubble)
    {
        int cell = bubble.Cell;
        if (cell < 0 || views[cell] != bubble) return;
        if (bubble.isTarget && LevelData.mode == ModeGame.Vertical)
        {
            mainscript.Instance.TargetCounter1++;
            bubble.isTarget = false;
            if (!ChallengeRun.Active || ChallengeRun.Mode == ChallengeMode.Precision)
                UnityEngine.Object.Instantiate(Resources.Load("Prefabs/TargetStar"), bubble.transform.position, Quaternion.identity);
        }
        NotifyRescue(Model[cell],cell);
        Stage.Remove(Model[cell]);
        Unlink(cell);
        Model.Remove(cell);
        views[cell] = null;
        squares[cell].GetComponent<Grid>().Busy = null;
        bubble.Cell = -1;
    }

    public int Nearest(Vector2 impact, int hit)
    {
        float best = 1.1f * 1.1f;
        int result = -1;
        void Consider(int i)
        {
            if (Model[i] != 0) return;
            float distance = ((Vector2)squares[i].transform.position - impact).sqrMagnitude;
            if (distance < best || (distance == best && i < result))
            {
                best = distance;
                result = i;
            }
        }
        if (hit >= 0)
        {
            var adjacent = Model.Neighbors(hit);
            for (int n = 0; n < adjacent.Count; n++) Consider(adjacent[n]);
        }
        else if (LevelData.mode == ModeGame.Vertical)
            for (int i = 0; i < BoardEngine.Width; i++) Consider(i);
        return result;
    }

    void Unlink(int cell)
    {
        if (!Stage.Portals.TryGetValue(cell, out int other)) return;
        Stage.Portals.Remove(cell);
        Stage.Portals.Remove(other);
        if (CoverRules.Kind(Model[other]) == CoverKind.Portal)
        {
            Stage.Break(Model[other]);
            Replace(other, Model[other] % 10);
        }
    }

    void Replace(int cell, int tile)
    {
        Model.Remove(cell);
        if (!Model.Place(cell, tile)) throw new InvalidOperationException("Invalid cover transition");
        SpecialDisplay.Cover(views[cell], tile);
    }

    void Damage(int cell, bool inferno, int key, bool adjacent)
    {
        int tile = Model[cell];
        if (tile == 0 || tile == BoardEngine.Center) return;
        if (tile <= 5) { if (!adjacent) views[cell].Pop(); return; }
        int next = CoverRules.Damage(tile, inferno, key, adjacent, LevelData.AttemptSeed, cell);
        if (next == tile) return;
        if (next == 0) { views[cell].Pop(); return; }
        if (CoverRules.Kind(tile) == CoverKind.Wax)
        {
            views[cell].RemoveWax(inferno ? 2 : 1);
            return;
        }
        if (next <= 5)
        {
            NotifyRescue(tile,cell);
            Stage.Break(tile);
        }
        Unlink(cell);
        Replace(cell, next);
    }

    public void Activate(int cell, int axis, SpecialKind first, SpecialKind second)
    {
        var targets = effects.Targets(cell, axis, first, second);
        int before = Stage.Removed;
        SpecialDisplay.Cast(squares, cell, targets, axis, first, second);
        foreach (int id in targets)
            Damage(id, first == SpecialKind.Inferno || second == SpecialKind.Inferno, 0, false);
        int count = Stage.Removed - before;
        if (count > 0)
            mainscript.Instance.PopupScore(GameSession.PopScore(count), squares[cell].transform.position);
        mainscript.Instance.ComboCount = 0;
    }

    public void BeginTurn() => Matched = 0;

    public void BossResponse(int sequence)
    {
        int target = ChallengeRules.ShieldTarget(Model, sequence, ChallengeRun.ShieldPeriod);
        if (target >= 0) Replace(target, CoverRules.Encode(CoverKind.Shield, Model[target]));
    }

    public void Match(ball shot)
    {
        Model.Match(shot.Cell, group);
        var game = mainscript.Instance;
        game.countOfPreparedToDestroy = group.Count;
        if (group.Count < 3)
        {
            game.ComboCount = 0;
            return;
        }
        game.ComboCount++;
        Matched = group.Count;
        adjacentCovers.Clear();
        foreach (int cell in group)
        {
            var adjacent = Model.Neighbors(cell);
            for (int n = 0; n < adjacent.Count; n++)
            {
                int tile = Model[adjacent[n]];
                if (CoverRules.Kind(tile) != CoverKind.None) adjacentCovers.Add(adjacent[n]);
            }
        }
        foreach (int id in adjacentCovers) Damage(id, false, Model[shot.Cell], true);
        game.PopupScore(GameSession.PopScore(group.Count), shot.transform.position);
        if (group.Count > 10) game.perfect.SetActive(true);
        foreach (int cell in group) views[cell].Pop();
    }

    public void Fall()
    {
        Model.Detached(LevelData.mode == ModeGame.Rounded, group);
        Fallen = group.Count;
        int bonus = 0;
        var game = mainscript.Instance;
        foreach (int cell in group)
        {
            bonus += GameSession.DropScore(cell,game.ComboCount);
            views[cell].StartFall();
        }
        if (bonus > 0) game.PopupScore(bonus,squares[group[0]].transform.position);
        // Snapshot before moving so one barrier cannot move twice during the same tick.
        group.Clear();
        for (int id = 0; id < Model.Count; id++)
            if (CoverRules.Kind(Model[id]) == CoverKind.Barrier) group.Add(id);
        foreach (int id in group)
        {
            var neighbors = Model.Neighbors(id);
            for (int n = 0; n < neighbors.Count; n++)
            {
                int next = neighbors[(n + mainscript.Instance.Session.Sequence) % neighbors.Count];
                if (Model[next] < 1 || Model[next] > 5) continue;
                Replace(next, CoverRules.Encode(CoverKind.Barrier, Model[next]));
                Replace(id, Model[id] % 10);
                break;
            }
        }
    }
}
