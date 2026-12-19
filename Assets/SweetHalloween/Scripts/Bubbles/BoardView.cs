using System;
using System.Collections.Generic;
using UnityEngine;

// Scene-owned binding. Transforms can move or rotate without changing adjacency.
public sealed class BoardView
{
    readonly SortedDictionary<int,BoardRune> runes = new();
    readonly Queue<(int cell,BoardRune kind,int color,SpriteRenderer source)> chain = new();
    public int Occupied { get; private set; }
    public float DangerY => mainscript.Instance.boxCatapult.transform.position.y + 1.32f;
    public bool Danger
    {
        get
        {
            for (int i=Model.Count-1;i>=0;i--)
                if (views[i]) return squares[i].transform.position.y-.32f <= DangerY;
            return false;
        }
    }

    readonly HashSet<int> silk = new();
    // HP and armor have separate goals. A shield takes two hits, ice takes one.
    public int ArmorLayers { get; private set; }
    static int Layers(int tile) => CoverRules.Kind(tile) switch
    {
        CoverKind.Shield => 2, CoverKind.Frozen => 1, _ => 0
    };
    public int Armor { get; private set; }
    public void InstallTactics(ModeTactics tactics)
    {
        for (int i=0;i<Model.Count;i++)
        {
            var kind=CoverRules.Kind(Model[i]);
            if (kind==CoverKind.Web && tactics.Layers>0 && silk.Count<tactics.Layers)
            {
                silk.Add(i);
                var label=views[i].transform.Find("StageCover").GetComponent<TextMesh>();
                label.text="II";
                label.transform.localPosition+=Vector3.up*.1f;
                label.GetComponent<MeshRenderer>().sortingOrder+=4;
            }
            if (kind is CoverKind.Shield or CoverKind.Frozen) Armor++;
        }
        tactics.Armor=Armor;
    }

    void Mark(int cell,BoardRune kind)
    {
        if (!views[cell] || runes.ContainsKey(cell)) return;
        runes.Add(cell,kind);
        SpecialDisplay.Rune(views[cell],kind);
    }

    public void InstallRunes(string spec)
    {
        if (string.IsNullOrEmpty(spec)) return;
        var ids = new List<int>();
        for (int i=0;i<Model.Count;i++) if (views[i]) ids.Add(i);
        var items = spec.Split(',');
        for (int n=0;n<items.Length;n++)
        {
            int id = ids[ids.Count-1-(n+1)*ids.Count/(items.Length+1)];
            if (items[n]=="FrozenGate")
            {
                if (!runes.ContainsKey(id)) Replace(id,CoverRules.Encode(CoverKind.Frozen, Model[id]));
                continue;
            }
            BoardRune kind = (BoardRune)Enum.Parse(typeof(BoardRune),items[n]);
            if (kind is BoardRune.Chain or BoardRune.Curse)
                Replace(id, CoverRules.Encode(kind==BoardRune.Chain ? CoverKind.Lock : CoverKind.Curse, Model[id]));
            else Mark(id,kind);
        }
    }

    public int[] SaveRunes()
    {
        var data = new List<int>();
        foreach (var item in runes) data.Add(item.Key*10+(int)item.Value);
        return data.ToArray();
    }

    public void RestoreRunes(int[] data)
    {
        foreach (int value in data) Mark(value/10,(BoardRune)(value%10));
    }

    void ResolveRunes()
    {
        // Only actually popped cells enqueue. Removing the marker first bounds cascades by initial count.
        int before = Stage.Removed;
        while (chain.Count>0)
        {
            var (cell,kind,color,source) = chain.Dequeue();
            if (kind==BoardRune.Clock) ChallengeRun.Pressure.Clock();
            else
            {
                var hits = new List<int>();
                if (kind==BoardRune.Bomb) hits.AddRange(Model.Neighbors(cell));
                else for (int i=0;i<Model.Count;i++)
                    if (views[i] && (kind==BoardRune.Line ? i/11==cell/11 : Model[i]==color)) hits.Add(i);
                SpecialDisplay.Cast(squares,cell,hits,0,kind==BoardRune.Line ? SpecialKind.Rocket :
                    kind==BoardRune.Prism ? SpecialKind.Rainbow : SpecialKind.Pumpkin,SpecialKind.None,source);
                foreach (int id in hits) Damage(id,false,color,false);
            }
            Debug.Log($"GB_RUNE kind={kind} cell={cell} tick={ChallengeRun.Pressure.tick}");
        }
        if (Stage.Removed>before)
            mainscript.Instance.PopupScore(GameSession.PopScore(Stage.Removed-before),squares[0].transform.position);
    }

    // Toggle the roof offset without moving the rail or shifting old columns.
    internal void SetStagger(bool shifted)
    {
        if (Model.Shifted==shifted) return;
        Model.SetShifted(shifted);
        for (int i=0;i<squares.Count;i++)
        {
            var slot=squares[i].GetComponent<Grid>();
            float offset=.33f-slot.offset;
            var delta=Vector3.right*(offset-slot.offset);
            slot.transform.localPosition+=delta;
            if (i==0)
                foreach (Transform child in slot.transform) child.localPosition-=delta;
            slot.offset=offset;
        }
    }

    public bool Descend(GameplayPressure pressure,bool feed)
    {
        var game=mainscript.Instance;
        var pivot=game.Balls.parent;
        pressure.rows++;
        if (!feed)
        {
            pressure.drops++;
            pivot.position+=Vector3.down*.58f;
        }
        else
        {
            // Previous versions lowered the pivot on the odd tick, leaving one
            // unfilled row. Push Back does the inverse. Normalize once.
            int lines=1+pressure.drops-(pressure.shifted ? 1 : 0);
            int shift=lines*BoardEngine.Width;
            for (int i=Model.Count-shift;i<Model.Count;i++) if (views[i]) return false;
            pressure.drops=pressure.rows%2;
            pressure.shifted=pressure.drops==1;
            SetStagger(pressure.shifted);
            pivot.position+=Vector3.up*((lines-1)*.58f);
            if (shift>0) InsertRoof(pressure,shift);
        }
        Physics2D.SyncTransforms();
        return !Danger;
    }

    readonly List<SpriteRenderer> entering = new();
    internal void ShowOffset(float offset, int rows)
    {
        // Fade the new roof out above the anchor. Include rune sprites and
        // leave the scale, hit shapes and existing rows untouched.
        for (int i=0;i<views.Length;i++)
        {
            var view=views[i];
            if (!view) continue;
            view.transform.position=squares[i].transform.position+Vector3.up*offset;
            if (i>=rows*BoardEngine.Width) continue;
            float above=offset-.58f*(i/BoardEngine.Width);
            float alpha=1-Mathf.InverseLerp(0,.35f,above);
            view.GetComponentsInChildren(false,entering);
            foreach (var sprite in entering)
            {
                var tint=sprite.color;
                tint.a=alpha;
                sprite.color=tint;
            }
        }
        entering.Clear();
    }

    void InsertRoof(GameplayPressure pressure,int shift)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        int moved=Occupied;
#endif
        for (int i=Model.Count-shift-1;i>=0;i--)
        {
            var view=views[i];
            if (!view) continue;
            int next=i+shift;
            int tile=Model[i];
            Model.Remove(i);
            if (!Model.Place(next,tile)) throw new InvalidOperationException("Pressure collision");
            views[i]=null;
            views[next]=view;
            view.Cell=next;
            var destination=squares[next].transform.position;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            var expected=view.transform.position+Vector3.down*(.58f*(shift/BoardEngine.Width));
            if (((Vector2)(destination-expected)).sqrMagnitude>.00001f ||
                (int)view.GetComponent<ColorBallScript>().mainColor!=tile ||
                view.GetComponent<SpriteRenderer>().sprite!=VillageArt.Bubble((BallColor)tile))
                throw new InvalidOperationException($"Survival movement mismatch {i} -> {next}");
#endif
            view.transform.position=destination;
            squares[i].GetComponent<Grid>().Busy=null;
            squares[next].GetComponent<Grid>().Busy=view.gameObject;
            if (runes.TryGetValue(i,out var kind)) { runes.Remove(i); runes.Add(next,kind); }
        }
        var game=mainscript.Instance;
        for (int i=0;i<shift;i++)
        {
            int row=pressure.rows-1-i/BoardEngine.Width;
            int color=pressure.Color(row,i%11,ChallengeRules.Template(row,i%11));
            var bubble=game.creatorBall.createBall(squares[i].transform.position,(BallColor)color,false,1).GetComponent<ball>();
            Bind(i,bubble,color);
        }
        // Mark the first row of each pair as it enters, never a surviving bubble.
        if (pressure.shifted || shift==22)
        {
            int wave=pressure.rows/2+(pressure.shifted ? 2 : 1);
            Mark(shift-11+wave%11,(BoardRune)(1+wave%4));
        }
        game.GetColorsInGame();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        Model.Detached(false,group);
        if (group.Count!=0 || Occupied!=moved+shift) throw new InvalidOperationException("Detached Survival feed");
        Debug.Log($"GB_ROOF moved={moved} added={shift} shifted={pressure.shifted} detached={group.Count}");
#endif
    }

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
        ArmorLayers+=Layers(tile);
        Occupied++;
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
        if (!ChallengeRun.Expanded && bubble.isTarget && LevelData.mode == ModeGame.Vertical)
        {
            mainscript.Instance.TargetCounter1++;
            bubble.isTarget = false;
            if (!ChallengeRun.Active || ChallengeRun.Mode == ChallengeMode.Precision)
                UnityEngine.Object.Instantiate(Resources.Load("Prefabs/TargetStar"), bubble.transform.position, Quaternion.identity);
        }
        NotifyRescue(Model[cell],cell);
        ArmorLayers-=Layers(Model[cell]);
        Occupied--;
        if (runes.TryGetValue(cell,out var rune))
        {
            runes.Remove(cell);
            if (!detaching) chain.Enqueue((cell,rune,Model[cell]%10,bubble.GetComponent<SpriteRenderer>()));
        }
        silk.Remove(cell);
        if (CoverRules.Kind(Model[cell]) is CoverKind.Shield or CoverKind.Frozen) Armor=Mathf.Max(0,Armor-1);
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
        ArmorLayers+=Layers(tile)-Layers(Model[cell]);
        Model.Remove(cell);
        if (!Model.Place(cell, tile)) throw new InvalidOperationException("Invalid cover transition");
        SpecialDisplay.Cover(views[cell], tile);
    }

    void Damage(int cell, bool inferno, int key, bool adjacent)
    {
        int tile = Model[cell];
        if (tile == 0 || tile == BoardEngine.Center) return;
        if (tile <= 5) { if (!adjacent) views[cell].Pop(); return; }
        if (silk.Remove(cell) && !inferno)
        {
            views[cell].transform.Find("StageCover").GetComponent<TextMesh>().text="";
            ChallengeRun.Tactics.CutSilk();
            return;
        }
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
            if (CoverRules.Kind(tile) is CoverKind.Shield or CoverKind.Frozen) Armor=Mathf.Max(0,Armor-1);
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

    int removedBefore, brokenBefore;
    public bool Damaged => Stage.Removed>removedBefore || Stage.Broken>brokenBefore;
    public void BeginTurn()
    {
        TreatContact=-1;
        Matched=0;
        removedBefore=Stage.Removed;
        brokenBefore=Stage.Broken;
    }

    // A completely cleared roof must leave reachable targets for outstanding lanterns.
    public void Refill()
    {
        var game=mainscript.Instance;
        for (int i=0;i<11;i++)
        {
            int color=1+(i/3+ChallengeRun.Wave)%3;
            var bubble=game.creatorBall.createBall(squares[i].transform.position,(BallColor)color,false,1).GetComponent<ball>();
            Bind(i,bubble,color);
        }
        Physics2D.SyncTransforms();
    }

    public void InstallTreat(int seed,int wave)
    {
        var exposed=new List<int>();
        for (int i=0;i<Model.Count-11;i++)
            if (views[i] && !views[i+11] && Model[i]<=5 && !runes.ContainsKey(i)) exposed.Add(i);
        if (exposed.Count==0) return;
        var rng=new System.Random(unchecked(seed^wave*7919));
        Mark(exposed[rng.Next(exposed.Count)],(BoardRune)rng.Next(2,5));
    }

    public int TreatContact=-1;
    void HitTreat(int id)
    {
        if (ChallengeRun.Mode!=ChallengeMode.Endless || !runes.ContainsKey(id)) return;
        views[id].Pop();
    }

    public void BossResponse(int sequence)
    {
        int target = ChallengeRules.ShieldTarget(Model, sequence, ChallengeRun.ShieldPeriod);
        if (target<0) return;
        var tactics=ChallengeRun.Tactics;
        if (tactics!=null && tactics.Countered) return;
        var kind=tactics!=null && ChallengeRun.Enraged ? CoverKind.Curse : CoverKind.Shield;
        Replace(target, CoverRules.Encode(kind, Model[target]));
        if (kind==CoverKind.Shield) Armor++;
        if (tactics!=null) tactics.Armor=Armor;
    }

    public void Match(ball shot)
    {
        if (ChallengeRun.Expanded)
        {
            var neighbors = Model.Neighbors(shot.Cell);
            foreach (int id in neighbors)
                if (CoverRules.Kind(Model[id])==CoverKind.Lock && Model[id]%10==Model[shot.Cell])
                    Damage(id,false,Model[shot.Cell],true);
        }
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

    bool detaching;
    public void Fall()
    {
        if (ChallengeRun.Survival && ChallengeRun.Pressure.hammer)
        {
            ChallengeRun.Pressure.hammer=false;
            int hits=0;
            for(int cell=Model.Count-1;cell>=0 && hits<3;cell--)
                if (views[cell]) { Damage(cell,true,0,false); hits++; }
        }
        HitTreat(TreatContact);
        if (chain.Count>0) ResolveRunes();
        detaching = true;
        Model.Detached(LevelData.mode == ModeGame.Rounded, group);
        Fallen = group.Count;
        int bonus = 0;
        var game = mainscript.Instance;
        foreach (int cell in group)
        {
            int points=GameSession.DropScore(cell,game.ComboCount);
            bonus+=points;
            var pots=game.scorePots;
            views[cell].DropTo(pots?.Length==5 ? pots[GameSession.CupLane(cell)] : null,points);
        }
        detaching = false;
        if (bonus>0) mainscript.Score=checked(mainscript.Score+bonus); // catches are visual only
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
