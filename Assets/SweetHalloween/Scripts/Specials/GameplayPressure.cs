using System;

public enum BoardRune { None, Clock, Bomb, Line, Prism, Chain, Curse }

// 20 Hz active-play clock. Motion waits for the accepted shot to settle.
// Shifted is persisted separately so pre-migration half drops keep their geometry.
[Serializable]
public sealed class GameplayPressure
{
    public const int Hz = 20;
    public int tick, deadline, rows, pending, tier, seed, nextDrop, drops, frozen, extension, misses;
    public bool assisted, hammer, shifted, spellAid;
    public bool UseSurvivalAid(int choice,int shots)
    {
        if (nextDrop==0 || assisted || shots<3 || pending!=0 || choice<0 || choice>2) return false;
        if (choice==0) nextDrop+=5*Hz;
        if (choice==1)
        {
            // Only an unpaired descent can be reversed without deleting cells.
            if (drops!=1 || rows<1) return false;
            drops=0;
            rows--;
        }
        if (choice==2) hammer=true;
        assisted=true;
        return true;
    }
    public double fraction;
    public int[] runes;
    public int Seconds => Math.Max(0, deadline - tick + Hz-1)/Hz;
    public int UntilDrop => Math.Max(0,nextDrop-tick+Hz-1)/Hz;
    public bool Expired => deadline > 0 && tick >= deadline;
    public int Period => Math.Max(60,180-tier*10);
    public int Wave => 1+rows/2;

    public GameplayPressure(int seconds, bool survival, int seed)
    {
        deadline = seconds*Hz;
        this.seed = seed;
        nextDrop = survival ? Period : 0;
    }

    public void Advance(double elapsed)
    {
        if (elapsed <= 0 || Expired) return;
        fraction += elapsed*Hz;
        int count = (int)(fraction+1e-7);
        fraction -= count;
        for (int i=0;i<count && !Expired;i++)
        {
            tick++;
            if (nextDrop==0) continue;
            if (frozen>0) { frozen--; nextDrop++; continue; }
            if (tick<nextDrop) continue;
            pending++;
            tier = Math.Min(12, (rows+pending)/4);
            nextDrop += Period;
        }
    }

    public void Clock()
    {
        if (deadline==0) { frozen = Math.Min(frozen+2*Hz,4*Hz); return; }
        int extra = Math.Min(4*Hz,12*Hz-extension);
        extension += extra;
        deadline += extra;
    }

    // A match alone does not cut a support. Two dry shots add a full hex pair.
    // Queue behind timed descent so a half-fed board keeps its row parity.
    public bool ClearedLast { get; private set; }
    public bool SurvivalShot(int fallen, bool cleared = false)
    {
        ClearedLast = cleared;
        // A clean sweep is a success even if every bubble popped directly.
        // Rebuild to the next complete pair, without also charging a dry hit.
        if (cleared)
        {
            misses = 0;
            pending = Math.Max(pending, 2 - drops);
            ScheduleFlood();
            return false;
        }
        if (fallen>0) { misses=0; return false; }
        if (++misses<2) return false;
        misses=0;
        pending+=2;
        return true;
    }

    // Count a simultaneous timed step toward the announced pair. Leave at least
    // two seconds to aim after a flood, without shortening a clock bonus.
    public void ScheduleFlood()
    {
        pending = Math.Min(pending,2);
        tier = Math.Min(12,(rows+pending)/4);
        ProtectFeed();
    }

    // A queued flood can spend several ticks waiting for an impact. Start the
    // full aiming interval at insertion as well, including restored queues.
    public void ProtectFeed()
    {
        if (pending>0 && nextDrop>0) nextDrop = Math.Max(nextDrop,tick+2*Hz);
    }

    public void Settle(bool miss, int every)
    {
        if (every>0 && miss && ++misses>=every) { pending++; misses=0; }
    }

    public int Color(int row,int column, int template)
    {
        uint value = unchecked((uint)seed ^ (uint)row*2654435761u);
        value ^= value>>16;
        return 1+(int)((value%3+template+column/3)%3);
    }
}
