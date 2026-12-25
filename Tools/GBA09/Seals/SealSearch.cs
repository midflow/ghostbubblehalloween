using System;
using System.Linq;
using System.Collections.Generic;
using GhostBubble;
using State=GhostBubble.SealPuzzle.State;

// A relaxation: any bottom link, even one occluded by another column,
// may be contacted. Every other impact is a miss. Thus uniqueness here
// is an upper bound until the witness is replayed by the real cast.
public sealed class SealSearch
{
    public struct Move
    {
        public int Column,Cast;
        public bool Swap;
        public override string ToString() { return (Column+1)+(Swap?"S":"F")+Cast; }
    }
    public readonly SealPuzzle Board;
    public SealSearch(SealPuzzle board) { Board=board; }
    public readonly Dictionary<State,List<string>> Cache=new Dictionary<State,List<string>>();
    public int Edges,Pruned;
    public IEnumerable<Move> All(State s)
    {
        for(int c=-1;c<4;c++)
        for(int t=0;t<=(Board.CanSwap(s)?1:0);t++)
        for(int m=0;m<=3;m++)
            if((s.Magic&m)==m && (c<0 || s.Left(c)>0))
                yield return new Move{Column=c,Swap=t!=0,Cast=m};
    }
    public State Next(State s,Move a) { return Board.Fire(s,a.Column,a.Swap,a.Cast); }
    public List<string> Solve(State s)
    {
        List<string> paths;
        if(Cache.TryGetValue(s,out paths)) return paths;
        paths=Cache[s]=new List<string>();
        if(s.Count==0) paths.Add("");
        else if(s.Count>Board.Budget-s.Turn) Pruned++; // one hit removes at most one link
        else foreach(var move in All(s))
        {
            Edges++;
            foreach(var tail in Solve(Next(s,move)))
            {
                paths.Add((move+" "+tail).Trim());
                if(paths.Count==3) return paths;
            }
        }
        return paths;
    }
    public static Move Decode(string word)
    {
        return new Move{Column=word[0]-'1',Swap=word[1]=='S',Cast=word[2]-'0'};
    }
}
