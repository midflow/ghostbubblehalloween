using System;

public enum SpecialKind { None, Pumpkin, Rocket, Thunder, Rainbow, Ghost, Inferno }

// Scene-local. Slot selection is a reservation until a shot reaches the board.
// Misses keep both charges. A full pouch never silently replaces a charge.
public sealed class SpecialInventory
{
    readonly SpecialKind[] slots = new SpecialKind[2];
    int selection;
    int lastResolved;
    int pending;
    public SpecialKind this[int slot] => slots[slot];
    public SpecialKind LastFirst { get; private set; }
    public SpecialKind LastSecond { get; private set; }
    public SpecialKind LastEarned { get; private set; }
    public bool Pending => pending != 0;
    public bool Active => pending != 0 && selection != 0;
    public bool Selected(int slot) => (selection & (1 << slot)) != 0;

    public int Save() => (int)slots[0] | ((int)slots[1] << 4) | (selection << 8);

    public void Restore(int data)
    {
        if (pending != 0 || data < 0 || data > 1023 || (data & 15) > 6 || ((data >> 4) & 15) > 6)
            throw new ArgumentException("Invalid special inventory");
        slots[0] = (SpecialKind)(data & 15);
        slots[1] = (SpecialKind)((data >> 4) & 15);
        selection = data >> 8;
        for (int i = 0; i < slots.Length; i++)
            if (slots[i] == SpecialKind.None) selection &= ~(1 << i);
    }

    public bool Grant(SpecialKind kind)
    {
        int free = Array.IndexOf(slots, SpecialKind.None);
        if (free < 0 || Pending || kind <= SpecialKind.None || kind > SpecialKind.Inferno) return false;
        slots[free] = kind;
        selection = 1 << free;
        return true;
    }

    public void Toggle(int slot)
    {
        if (pending == 0 && (uint)slot < slots.Length && slots[slot] != SpecialKind.None)
            selection ^= 1 << slot;
    }

    public void Begin(int sequence, bool inventoryBooster)
    {
        if (sequence <= lastResolved || pending != 0) throw new InvalidOperationException("Shot sequence");
        pending = sequence;
        if (inventoryBooster) selection = 0;
    }

    public void Resolve(int sequence, bool contact, int matched, int detached, int streak, bool bank)
    {
        if (pending != sequence || sequence <= lastResolved) throw new InvalidOperationException("Already resolved");
        LastFirst = LastSecond = LastEarned = SpecialKind.None;
        if (Active && contact)
        {
            LastFirst = slots[Selected(0) ? 0 : 1];
            if (selection == 3) LastSecond = slots[1];
            if (LastSecond != SpecialKind.None && (int)LastFirst > (int)LastSecond)
                (LastFirst, LastSecond) = (LastSecond, LastFirst);
            for (int i = 0; i < slots.Length; i++)
                if (Selected(i)) slots[i] = SpecialKind.None;
            selection = 0;
        }
        else if (!Active && matched >= 3)
        {
            int free = Array.IndexOf(slots, SpecialKind.None);
            if (free >= 0)
                slots[free] = LastEarned = Award(matched, detached, streak, bank);
        }
        lastResolved = sequence;
        pending = 0;
    }

    public static SpecialKind Award(int matched, int detached, int streak, bool bank)
    {
        if (matched < 3) return SpecialKind.None;
        if (detached >= 12) return SpecialKind.Inferno;
        if (bank && detached >= 8) return SpecialKind.Ghost;
        if (matched >= 8) return SpecialKind.Rainbow;
        if (streak >= 3) return SpecialKind.Thunder;
        if (detached >= 6) return SpecialKind.Rocket;
        return matched >= 5 ? SpecialKind.Pumpkin : SpecialKind.None;
    }
}
