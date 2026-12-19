using System;

// This budget belongs to one process session. Opening the shop or turning
// samples off and on must not reset the impression count or cooldown.
public sealed class AdPolicy
{
    public const int WinsBetweenBreaks=4, SessionLimit=2, IntroStages=2;
    public const int VideoCoins=10, DailyBonus=15;
    public const double CooldownSeconds=120;
    int wins, shown;
    double next;
    public bool CountWin(bool won,bool boss,int stage,bool busy,double now)
    {
        if (!won || boss || stage<=IntroStages || busy) return false;
        wins=Math.Min(wins+1,WinsBetweenBreaks);
        return Eligible(now);
    }
    public bool Eligible(double now) => wins>=WinsBetweenBreaks && shown<SessionLimit && now>=next;
    // Reserve before invoking the native bridge. Failed shows may skip a slot
    // but cannot cause immediate repeat requests on navigation.
    public void Reserve(double now)
    {
        if (!Eligible(now)) throw new InvalidOperationException("Ineligible break");
        wins=0;
        shown++;
        next=now+CooldownSeconds;
    }
}
