using System;
using System.Collections.Generic;
using System.Linq;

namespace GhostBubble
{
    // Four hanging anchors. Each link is colour, ward tier, rune.
    // Runes + and * award a bomb and rocket. B and X require bomb and combo.
    public sealed class SealPuzzle
    {
        public readonly int Stage, Revision, Budget, Swaps, Total, Phases, RageAt;
        public readonly string Id, Difficulty, Ammo;
        public readonly string[] Chains;
        public const int Wall=354, Top=680, Pitch=76, Ball=22, Target=32, Stone=34;
        public static int X(int i) => (i-2)*168+84;
        public static int Y(int depth) => Top-(depth-1)*Pitch;
        public static int PostX(int side) => side*132;
        public const int PostY=292;
        public int Size(int i) => Chains[i].Length/3;
        public char Link(int i,int left,int field=0) => Chains[i][(Size(i)-left)*3+field];
        public bool Boss => Difficulty=="UniqueBoss" || Difficulty=="DualBoss";

        public SealPuzzle(string line)
        {
            var f=line.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
            if(f.Length!=9) throw new FormatException(line);
            Id=f[0]; Stage=int.Parse(f[1]); Revision=int.Parse(f[2]); Difficulty=f[3];
            Ammo=f[4]; Budget=int.Parse(f[5]); Swaps=int.Parse(f[6]); RageAt=int.Parse(f[7]);
            Chains=f[8].Split('/');
            if(Id.Length==0 || Stage<1 || Revision<1 || (Difficulty!="UniquePuzzle" && Difficulty!="DualPuzzle" && !Boss) ||
               Ammo.Length!=Budget+1 || Ammo.Any(c=>c<'1'||c>'5') || Swaps<0 || Swaps>Budget ||
               Chains.Length!=4 || Budget<1 || Budget>24) throw new FormatException(line);
            for(int i=0;i<4;i++)
            {
                if(Chains[i].Length%3!=0 || Size(i)>5 || Size(i)==0) throw new FormatException(line);
                Total+=Size(i);
                int last=1;
                for(int k=Size(i);k>0;k--)
                {
                    int tier=Link(i,k,1)-'0';
                    if(Link(i,k)<'1'||Link(i,k)>'5'||tier<last||tier>3||!".+*BX".Contains(Link(i,k,2)))
                        throw new FormatException(line);
                    Phases=Math.Max(Phases,tier);
                    last=tier;
                }
            }
            if(RageAt<0 || RageAt>=Total) throw new FormatException(line);
        }

        public static Dictionary<int,SealPuzzle> Parse(string source)
        {
            var result=new Dictionary<int,SealPuzzle>();
            foreach(string line in source.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries))
            {
                var p=new SealPuzzle(line);
                result.Add(p.Stage,p);
            }
            return result;
        }

        // The definition is immutable for the lifetime of a run. Unused ammo is
        // the carried colour plus the suffix starting at Turn+1. No RNG state.
        public struct State
        {
            public int Towers, Turn, Trades, Magic;
            public char Current;
            public int Left(int i) => (Towers>>(i*4))&15;
            public int Count => Left(0)+Left(1)+Left(2)+Left(3);
            public string Key => Towers+"."+Turn+"."+Trades+"."+Magic+"."+Current;
        }
        public State Start()
        {
            var s=new State{Current=Ammo[0],Trades=Swaps};
            for(int i=0;i<4;i++) s.Towers|=Size(i)<<(4*i);
            return s;
        }
        public int Phase(State s)
        {
            int tier=Phases;
            for(int i=0;i<4;i++)
                if(s.Left(i)>0) tier=Math.Min(tier,Link(i,s.Left(i),1)-'0');
            return tier;
        }
        public bool Ready(State s,int i) => s.Left(i)>0 && Link(i,s.Left(i),1)-'0'==Phase(s);
        public bool CanSwap(State s) => s.Turn<Budget && s.Trades>0 && s.Current!=Ammo[s.Turn+1];
        public bool Enraged(State s) => RageAt>0 && s.Count<=RageAt && s.Count>0;
        public bool End(State s) => s.Count==0 || s.Turn==Budget;
        public State Fire(State s,int target,bool swap,int cast)
        {
            if(End(s) || target< -1 || target>=4 || (swap && !CanSwap(s)) ||
                cast<0 || (s.Magic&cast)!=cast) throw new InvalidOperationException("Illegal seal action");
            char next=Ammo[s.Turn+1], shot=swap?next:s.Current;
            if(target>=0 && Ready(s,target) && Link(target,s.Left(target))==shot)
            {
                char rune=Link(target,s.Left(target),2);
                if((rune!='B'||(cast&1)!=0) && (rune!='X'||cast==3))
                {
                    s.Towers-=1<<(4*target);
                    s.Magic&=~cast;
                    if(rune=='+') s.Magic|=1;
                    if(rune=='*') s.Magic|=2;
                    target=-2;
                }
            }
            if(target!=-2)
            {
                s.Magic&=~cast;
                if(Enraged(s)) s.Trades=Math.Max(0,s.Trades-1);
            }
            if(swap) s.Trades=Math.Max(0,s.Trades-1);
            else s.Current=next;
            s.Turn++;
            return s;
        }
    }
}
