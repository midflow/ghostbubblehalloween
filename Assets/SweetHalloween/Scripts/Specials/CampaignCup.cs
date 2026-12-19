// Optional objectives never change the campaign score, unlock condition or shot queue.
public sealed class CampaignCup
{
    public static int Bit(int level) => level is >=5 and <=95 && level%5==0 ? 1<<(level/5-1) : 0;
    public readonly int Target, Deadline;
    public readonly bool Orbit, Bank;
    public int Count { get; private set; }
    public int Side { get; private set; }
    public bool Earned => Count>=Target;

    public CampaignCup(int level,bool orbit,int count=0,int side=0)
    {
        Orbit=orbit;
        Bank=orbit && level is 40 or 65;
        Target=orbit ? level switch { 50 or 75 => 3, 55 => 2, 85 => 3, 90 => 5, _ => 1 } : 2;
        Deadline=level switch
        {
            10 or 60 or 70 => 3, 15 => 6, 20 or 35 => 7, 45 or 95 => 4, 80 => 5,
            50 => 4, 55 => 3, 75 => 5, 85 => 8, 90 => 6, _ => 2
        };
        Count=System.Math.Clamp(count,0,Target);
        Side=System.Math.Sign(side);
    }

    public void Shot(int turn,int direction,int wall,int casts)
    {
        if (Earned || turn>Deadline) return;
        if (!Orbit) Count=System.Math.Min(Target,Count+casts);
        else if (Bank) Count=wall==1 ? 1 : 0;
        else if (direction!=0)
        {
            if (Side==-direction) Count++;
            Side=direction;
        }
    }
}
