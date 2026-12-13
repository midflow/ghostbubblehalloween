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
    readonly HashSet<ball> wax = new();

    public BoardView(List<GameObject> squares)
    {
        this.squares = squares;
        Model = new BoardEngine(squares.Count / BoardEngine.Width);
        views = new ball[Model.Count];
    }

    public void Bind(int cell, ball bubble, int tile)
    {
        var square = squares[cell].GetComponent<Grid>();
        if (bubble.Cell >= 0 || square.Busy != null || !Model.Place(cell, tile))
            throw new InvalidOperationException($"Invalid occupancy {cell}, tile {tile}");
        views[cell] = bubble;
        bubble.Cell = cell;
        square.Busy = bubble.gameObject;
    }

    public void Unbind(ball bubble)
    {
        int cell = bubble.Cell;
        if (cell < 0 || views[cell] != bubble) return;
        if (bubble.isTarget && LevelData.mode == ModeGame.Vertical)
        {
            mainscript.Instance.TargetCounter1++;
            bubble.isTarget = false;
            UnityEngine.Object.Instantiate(Resources.Load("Prefabs/TargetStar"), bubble.transform.position, Quaternion.identity);
        }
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
        wax.Clear();
        foreach (int cell in group)
        {
            var adjacent = Model.Neighbors(cell);
            for (int n = 0; n < adjacent.Count; n++)
            {
                int tile = Model[adjacent[n]];
                if (LevelData.IsWaxTile(tile) || tile is >= 21 and <= 25) wax.Add(views[adjacent[n]]);
            }
        }
        foreach (var cover in wax) cover.RemoveWax(1);
        game.PopupScore(GameSession.PopScore(group.Count), shot.transform.position);
        if (group.Count > 10) game.perfect.SetActive(true);
        foreach (int cell in group) views[cell].Pop();
    }

    public void Fall()
    {
        Model.Detached(LevelData.mode == ModeGame.Rounded, group);
        foreach (int cell in group) views[cell].StartFall();
    }
}
