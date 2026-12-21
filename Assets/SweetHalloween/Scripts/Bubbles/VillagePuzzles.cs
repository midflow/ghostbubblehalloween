using System;
using System.Collections.Generic;

// Layout v1 replaces whole Classic boards. A checkpoint without a version always uses XML + legacy links.
public static class VillagePuzzles
{
    public static bool Includes(int id) => id is 3 or 4 or 6 or 7 or 8 or 10 or 11 or 14 or 15;

    // Each record is level, 2-star score, 3-star score, then staggered rows in serialized cell order.
    public static int Apply(string text, int id, int[] cells, out int second, out int third)
    {
        string[] record = null;
        var ids = new HashSet<int>();
        foreach (string line in text.Split('\n'))
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            var fields = line.Trim().Split(' ');
            if (fields.Length != 4 || !int.TryParse(fields[0], out int level) ||
                !Includes(level) || !ids.Add(level)) throw new FormatException("Invalid village puzzle");
            if (level == id) record = fields;
        }
        if (record == null || ids.Count != 9 || !int.TryParse(record[1], out second) ||
            !int.TryParse(record[2], out third) || second <= 500 || third <= second)
            throw new FormatException($"Invalid village scores or missing board {id}");

        var rows = record[3].Split('/');
        if (rows.Length * 11 > cells.Length || rows[0].Contains("."))
            throw new FormatException($"Invalid village dimensions {id}");
        Array.Clear(cells, 0, cells.Length);
        var palette = new HashSet<int>();
        int index = 0;
        foreach (string row in rows)
        {
            if (row.Length != 11) throw new FormatException($"Invalid village row {id}");
            foreach (char tile in row)
            {
                if (tile == '.') { index++; continue; }
                if (tile < '1' || tile > '5') throw new FormatException($"Invalid village color {id}");
                int color = tile - '0';
                palette.Add(color);
                cells[index++] = color;
            }
        }
        return palette.Count;
    }
}
