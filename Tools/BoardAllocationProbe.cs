// Standalone .NET console probe. Compile alongside BoardEngine.cs outside Unity.
// Measures managed allocation traffic, not residency or Android PSS.
using System;
using System.Collections.Generic;

static class BoardAllocationProbe
{
    static int Exercise(bool stagger)
    {
        var board = new BoardEngine(71);
        if (stagger) board.SetShifted(true);
        for (int i = 0; i < board.Count; i++) board.Place(i, 3);
        var group = new List<int>(board.Count);
        board.Match(0, group);
        if (group.Count != board.Count) throw new Exception("incomplete flood");
        int signature = 0;
        foreach (int cell in group) signature = unchecked(signature * 31 + cell);
        return signature;
    }

    static void Main()
    {
        foreach (bool stagger in new[] { false, true })
        {
            const int loops = 500;
            int expected = Exercise(stagger);
            long start = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < loops; i++)
                if (Exercise(stagger) != expected) throw new Exception("unstable order");
            long bytes = GC.GetAllocatedBytesForCurrentThread() - start;
            Console.WriteLine($"shifted={stagger} loops={loops} order={expected:X8} bytes_per_board={bytes/loops}");
        }
    }
}
