using System;

namespace GhostBubble
{
    // Only executed moves are persisted. Rebuild all derived state under the
    // same revision. Never trust externally deserialized turns, rewards or HP.
    public sealed class SealSession
    {
        public readonly SealPuzzle Board;
        public SealPuzzle.State State {get; private set;}
        public bool Swap {get; private set;}
        public int Cast {get; private set;}
        string history="";
        public SealSession(SealPuzzle puzzle)
        {
            Board=puzzle;
            State=puzzle.Start();
        }
        public void Select(bool swap,int cast)
        {
            if((swap && !Board.CanSwap(State)) || cast<0 || (State.Magic&cast)!=cast || Board.End(State))
                throw new InvalidOperationException("Unavailable action");
            Swap=swap;
            Cast=cast;
        }
        public void Shoot(int target)
        {
            State=Board.Fire(State,target,Swap,Cast);
            history+=(target+1).ToString()+(Swap?"1":"0")+Cast;
            Cast=0;
            Swap=false;
        }
        public string Encode() => Board.Id+":"+Board.Revision+":"+history+":"+(Swap?"1":"0")+Cast;
        public static SealSession Restore(SealPuzzle b,string saved)
        {
            if(string.IsNullOrEmpty(saved)) return null;
            var parts=saved.Split(':');
            if(parts.Length!=4 || parts[0]!=b.Id || parts[1]!=b.Revision.ToString() ||
               parts[2].Length%3!=0 || parts[2].Length>=b.Budget*3 || parts[3].Length!=2) return null;
            var result=new SealSession(b);
            try
            {
                for(int i=0;i<parts[2].Length;i+=3)
                {
                    result.Select(parts[2][i+1]=='1',parts[2][i+2]-'0');
                    result.Shoot(parts[2][i]-'1');
                }
                result.Select(parts[3][0]=='1',parts[3][1]-'0');
                return result.Encode()==saved?result:null;
            }
            catch(InvalidOperationException) {return null;}
        }
    }
}
