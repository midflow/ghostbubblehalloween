using System;
using System.Collections.Generic;

// Stable odd-row offset coordinates. Zero is empty, values above five are non-matchable.
public sealed class BoardEngine
{
    public const int Width = 11;
    public const int Center = 7;
    public const int Stone = 20;
    readonly int[] tiles;
    Adjacency neighbors;
    readonly Adjacency standard;
    Adjacency reversed;
    public bool Shifted => neighbors != standard;

    // Inserting one row changes which rows face right. Keep column IDs fixed.
    public void SetShifted(bool value)
    {
        neighbors=value ? (reversed ??= Grid(true)) : standard;
    }
    readonly bool[] visited;
    readonly Queue<int> pending = new();
    public int Count => tiles.Length;
    public int this[int cell] => tiles[cell];
    public readonly struct NeighborList : IReadOnlyList<int>
    {
        readonly ArraySegment<int> values;
        internal NeighborList(ArraySegment<int> values) => this.values=values;
        public int Count => values.Count;
        public int this[int index] => values[index];
        public ArraySegment<int>.Enumerator GetEnumerator() => values.GetEnumerator();
        IEnumerator<int> IEnumerable<int>.GetEnumerator() => GetEnumerator();
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }
    public NeighborList Neighbors(int cell) => new(neighbors.At(cell));

    // Only cache the shipping geometry. Solvers may construct arbitrary sizes.
    const int GameSize=71*Width;
    static readonly Lazy<Adjacency> Normal=new(()=>BuildNeighbors(GameSize,false));
    static readonly Lazy<Adjacency> Shift=new(()=>BuildNeighbors(GameSize,true));
    Adjacency Grid(bool shifted) => Count==GameSize ? (shifted ? Shift : Normal).Value : BuildNeighbors(Count,shifted);

    public BoardEngine(int rows)
    {
        if (rows < 1) throw new ArgumentOutOfRangeException(nameof(rows));
        tiles = new int[checked(rows * Width)];
        visited = new bool[Count];
        neighbors = standard = Grid(false);
    }

    // Fixed six-slot ranges avoid a List, backing array and copy per cell.
    // Keep order stable for the solver, tie-breaking and chain reactions.
    sealed class Adjacency
    {
        readonly int[] cells;
        readonly byte[] lengths;
        public Adjacency(int count)
        {
            cells = new int[checked(count * 6)];
            lengths = new byte[count];
        }
        public void Add(int cell, int next) => cells[cell * 6 + lengths[cell]++] = next;
        public ArraySegment<int> At(int cell) => new(cells, cell * 6, lengths[cell]);
    }

    static Adjacency BuildNeighbors(int count,bool shifted)
    {
        int rows=count/Width;
        var result = new Adjacency(count);
        for (int i = 0; i < count; i++)
        {
            int r = i / Width, c = i % Width, shift = 2 * ((r + (shifted ? 1 : 0)) & 1) - 1;
            void Add(int row, int col)
            {
                if ((uint)row < rows && (uint)col < Width) result.Add(i, row * Width + col);
            }
            Add(r, c - 1);
            Add(r, c + 1);
            Add(r - 1, c);
            Add(r - 1, c + shift);
            Add(r + 1, c);
            Add(r + 1, c + shift);
        }
        return result;
    }

    public bool Place(int cell, int tile)
    {
        if ((uint)cell >= Count || tiles[cell] != 0 ||
            !(tile is >= 1 and <= 5 or Center or Stone or >= 11 and <= 15 or >= 21 and <= 25 ||
              tile >= 31 && tile <= 105 && tile % 10 is >= 1 and <= 5)) return false;
        tiles[cell] = tile;
        return true;
    }

    public void Remove(int cell) => tiles[cell] = 0;

    void Visit(int cell)
    {
        visited[cell] = true;
        pending.Enqueue(cell);
    }

    // Mark on enqueue so cyclic groups cannot increase score or wax damage.
    void Flood(int color, List<int> group)
    {
        while (pending.Count > 0)
        {
            int cell = pending.Dequeue();
            group?.Add(cell);
            foreach (int next in Neighbors(cell))
                if (!visited[next] && tiles[next] != 0 && (color == 0 || tiles[next] == color))
                    Visit(next);
        }
    }

    public void Match(int cell, List<int> group)
    {
        group.Clear();
        if ((uint)cell >= Count || tiles[cell] < 1 || tiles[cell] > 5) return;
        Array.Clear(visited, 0, Count);
        Visit(cell);
        Flood(tiles[cell], group);
    }

    public void Detached(bool rounded, List<int> result)
    {
        result.Clear();
        Array.Clear(visited, 0, Count);
        for (int i = 0; i < Count; i++)
            if (tiles[i] != 0 && (rounded ? tiles[i] == Center : i < Width)) Visit(i);
        Flood(0, null);
        for (int i = 0; i < Count; i++)
            if (tiles[i] != 0 && !visited[i]) result.Add(i);
    }

    public bool GhostFree()
    {
        bool center = false;
        foreach (int tile in tiles)
            if (tile == Center) center = true;
            else if (tile != 0 && tile != Stone) return false;
        return center;
    }

    public uint Fingerprint()
    {
        uint hash = 2166136261;
        foreach (int tile in tiles) hash = unchecked((hash ^ (uint)tile) * 16777619);
        return hash;
    }
}

public enum ShotPhase { Ready, Aiming, Shooting, Attach, ResolveMatch, ResolveFalling, EvaluateObjectives, Win, Lose }

public sealed class GameSession
{
    public ShotPhase Phase { get; private set; }
    public int Sequence { get; private set; }
    public void RestoreSequence(int sequence)
    {
        if (sequence < 0 || sequence == int.MaxValue || Sequence != 0 || Phase != ShotPhase.Ready)
            throw new InvalidOperationException("Invalid checkpoint sequence");
        Sequence = sequence;
    }
    public bool Aim()
    {
        if (Phase != ShotPhase.Ready) return false;
        Phase = ShotPhase.Aiming;
        return true;
    }
    public void CancelAim()
    {
        if (Phase == ShotPhase.Aiming) Phase = ShotPhase.Ready;
    }
    public bool Launch(int shots)
    {
        if (shots <= 0 || Phase != ShotPhase.Aiming) return false;
        Sequence++;
        Phase = ShotPhase.Shooting;
        return true;
    }
    public bool Attach()
    {
        if (Phase != ShotPhase.Shooting) return false;
        Phase = ShotPhase.Attach;
        return true;
    }
    public void Resolve(Action match, Action fall, Func<bool> objective, int remaining)
    {
        if (Phase != ShotPhase.Attach) throw new InvalidOperationException("No pending shot");
        Phase = ShotPhase.ResolveMatch;
        match();
        Phase = ShotPhase.ResolveFalling;
        fall();
        Phase = ShotPhase.EvaluateObjectives;
        Phase = objective() ? ShotPhase.Win : remaining <= 0 ? ShotPhase.Lose : ShotPhase.Ready;
    }
    public void Fail()
    {
        if (Phase is ShotPhase.Ready or ShotPhase.Aiming) Phase = ShotPhase.Lose;
    }
    public void Rescue()
    {
        if (Phase == ShotPhase.Lose) Phase = ShotPhase.Ready;
    }
    // Resolve logical lanes before detaching views. Physics is presentation only.
    public static int CupLane(int cell)
    {
        if (cell<0) throw new ArgumentOutOfRangeException(nameof(cell));
        return (cell%BoardEngine.Width) switch { <2 => 0, <4 => 1, <7 => 2, <9 => 3, _ => 4 };
    }

    public static int DropScore(int cell, int combo)
    {
        if (cell < 0 || combo < 0) throw new ArgumentOutOfRangeException();
        int cup = CupLane(cell) switch { 0 or 4 => 100, 2 => 1000, _ => 500 };
        int creature = 25 * Math.Min(combo, 3);
        return cup * (combo >= 6 ? 2 : 1) + creature;
    }

    public const int SpareValue = 650;
    public static int SpareScore(int remaining) => remaining < 0
        ? throw new ArgumentOutOfRangeException(nameof(remaining)) : checked(SpareValue * remaining);

    public static int PopScore(int count) => checked(5 * count * (count + 1));
}
