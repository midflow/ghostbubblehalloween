using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using GhostBubble;
using State=GhostBubble.SealPuzzle.State;

class Design
{
    static Random rng;
    static string Create(int id,int count,int tiers,int swaps,int magic)
    {
        var lengths=new int[4];
        var cols=new List<int>();
        for(int i=0;i<count;i++)
        {
            int col=rng.Next(4);
            if(lengths[col]>=5) {i--;continue;}
            lengths[col]++;
            cols.Add(col);
        }
        if(lengths.Min()<(count>=10?2:1) || (count>=10 && cols.Zip(cols.Skip(1),(a,b)=>a==b).Count(v=>v)>count/4) || Enumerable.Range(0,tiers).Any(t=>cols.Where((x,i)=>i*tiers/count==t).Distinct().Count()<2)) return null;
        var chains=new string[]{"","","",""};
        var turns=Enumerable.Range(0,count).OrderBy(i=>rng.Next()).Take(swaps).ToArray();
        var ammo=new string(Enumerable.Range(0,count+1).Select(_=>(char)('1'+rng.Next(count>11?5:4))).ToArray());
        char carry=ammo[0];
        for(int i=0;i<count;i++)
        {
            bool swap=turns.Contains(i);
            char next=ammo[i+1];
            if(swap && next==carry) return null;
            char rune='.';
            if(magic>=1 && i==1) rune='+';
            if(magic>=1 && i==(magic==1?count-2:count/2-1)) rune='B';
            if(magic==2 && i==count/2) rune='*';
            if(magic==2 && i==count/2+1) rune='+';
            if(magic==2 && i==count-1) rune='X';
            chains[cols[i]]+=(swap?next:carry).ToString()+(1+i*tiers/count)+rune;
            if(!swap) carry=next;
        }
        return "tet27-"+id+" "+id+" 1 Unique"+(id%6==0?"Boss":"Puzzle")+" "+ammo+" "+count+" "+swaps+" "+(id==18?count/2:0)+" "+string.Join("/",chains);
    }
    static int Choices(SealSearch search,string solution)
    {
        var s=search.Board.Start();
        int choices=0;
        foreach(var action in solution.Split(' '))
        {
            if(search.All(s).Where(x=>search.Next(s,x).Count<s.Count).Select(x=>x.Column).Distinct().Count()>1) choices++;
            s=search.Next(s,SealSearch.Decode(action));
        }
        return choices;
    }
    static void Generate(string[] args)
    {
        int id=int.Parse(args[1]),count=int.Parse(args[2]),required=int.Parse(args[6]);
        rng=new Random(int.Parse(args[7]));
        for(int attempt=0;attempt<200000;attempt++)
        {
            var line=Create(id,count,int.Parse(args[3]),int.Parse(args[4]),int.Parse(args[5]));
            if(line==null) continue;
            var board=new SealPuzzle(line);
            var solver=new SealSearch(board);
            var paths=solver.Solve(board.Start());
            if(paths.Count==1 && Choices(solver,paths[0])>=required)
            {
                Console.WriteLine(line);
                return;
            }
        }
        throw new Exception("No candidate. Vary seed or layout.");
    }
    static void Analyze(SealPuzzle b,string dir)
    {
        var q=new SealSearch(b);
        var paths=q.Solve(b.Start());
        Console.WriteLine("{0} {1} nodes={2} edges={3} cut={4} branches={5} {6}",b.Stage,
            paths.Count==0?"UNSOLVABLE":"SEARCH_INCONCLUSIVE",q.Cache.Count,q.Edges,q.Pruned,
            paths.Count==0?0:Choices(q,paths[0]),string.Join(" | ",paths));
        File.WriteAllLines(Path.Combine(dir,b.Stage+".paths"),paths);
        if(paths.Count==0) return;
        using(var w=new StreamWriter(Path.Combine(dir,b.Stage+".csv")))
        {
            w.WriteLine("route,turn,state,action,alternative,next,recoverable_upper_bound,shots_left,targets_left");
            for(int i=0;i<paths.Count;i++)
            {
                State s=b.Start();
                foreach(string a in paths[i].Split(' '))
                {
                    foreach(var x in q.All(s))
                    {
                        if(x.ToString()==a) continue;
                        var t=q.Next(s,x);
                        w.WriteLine(((char)(65+i))+",{0},{1},{2},{3},{4},{5},{6},{7}",s.Turn+1,s.Key,a,x,t.Key,q.Solve(t).Count>0,b.Budget-t.Turn,t.Count);
                    }
                    s=q.Next(s,SealSearch.Decode(a));
                }
            }
        }
    }
    static void Regression()
    {
        var many=new SealPuzzle("branch 1 1 UniquePuzzle 11112 4 0 0 11./11./11./11.");
        var search=new SealSearch(many);
        var paths=search.Solve(many.Start());
        if(paths.Count!=3 || paths[0]==paths[1]) throw new Exception("Third solution missed");
        var none=new SealPuzzle("blocked 2 1 UniquePuzzle 11112 4 0 0 11./11./11./21.");
        if(new SealSearch(none).Solve(none.Start()).Count!=0) throw new Exception("Invalid win");
        var trade=new SealPuzzle("trade 3 1 UniquePuzzle 12345 4 1 0 11./21./31./51.");
        var solver=new SealSearch(trade);
        var start=trade.Start();
        if(solver.Solve(start).Count!=1) throw new Exception("Reserve should unlock exactly one route");
        start.Trades=0;
        if(solver.Solve(start).Count!=0) throw new Exception("State collapsed across resources");
        Console.WriteLine("Seal regressions passed");
    }
    static void Main(string[] args)
    {
        if(args[0]=="test") {Regression();return;}
        if(args[0]=="new") {Generate(args);return;}
        Directory.CreateDirectory(args[1]);
        foreach(var b in SealPuzzle.Parse(File.ReadAllText(args[0])).Values) Analyze(b,args[1]);
    }
}
