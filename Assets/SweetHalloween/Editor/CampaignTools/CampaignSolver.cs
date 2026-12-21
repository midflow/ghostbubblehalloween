using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace GhostBubble.Campaign
{
    // A draft never overwrites shipped levels. Export a copy and promote it after review.
    [Serializable]
    internal sealed class Draft
    {
        public int[] tiles = new int[770];
        public int mode, colors = 3, moves = 25, star1 = 500, star2 = 7000, star3 = 15000;
        public string opening = "", difficulty = "Standard", covers = "", goals = "";
        public bool Extended => !string.IsNullOrEmpty(covers) || !string.IsNullOrEmpty(goals);
        public static readonly string[] CoverTypes = {"Frozen","Web","Lock","Curse","Mystery","Shield","Portal","Barrier"};
        public static readonly string[] GoalTypes = {"ClearBubbles","CollectColors","RescueGhosts","CollectStars","BreakObstacles",
            "ReachScore","CreateSpecials","ActivateCombos","DefeatBoss","PrecisionClear"};
        public bool Orbit => mode == 1;
        public int[] Shots => string.IsNullOrEmpty(opening) ? Array.Empty<int>() :
            opening.Split(',').Select(x => int.Parse(x, CultureInfo.InvariantCulture)).ToArray();

        public static Draft Parse(string xml)
        {
            var root = XElement.Parse(xml);
            if (root.Name != "map" || (int)root.Attribute("width") != 11 || (int)root.Attribute("height") != 70)
                throw new InvalidDataException("Expected an 11 × 70 map.");
            var props = root.Element("properties").Elements("property")
                .ToDictionary(x => (string)x.Attribute("name"), x => (string)x.Attribute("value"));
            int Read(string key) => int.Parse(props[key], CultureInfo.InvariantCulture);
            var d = new Draft
            {
                mode = Read("GM"), moves = Read("LMT"), colors = Read("COLORS"),
                star1 = Read("STAR1"), star2 = Read("STAR2"), star3 = Read("STAR3"),
                tiles = root.Elements("layer").Single().Element("data").Elements("tile")
                    .Select(t => (int)t.Attribute("gid")).ToArray()
            };
            if (props.TryGetValue("OPENING_SHOTS", out var shots)) d.opening = shots;
            if (props.TryGetValue("DIFFICULTY", out var difficulty)) d.difficulty = difficulty;
            if (props.TryGetValue("COVERS", out var covers)) d.covers = covers;
            if (props.TryGetValue("GOALS", out var goals)) d.goals = goals;
            if (d.tiles.Length != 770) throw new InvalidDataException("Expected 770 tiles.");
            return d;
        }

        public string Export()
        {
            Validate();
            XElement Field(string key, object value) => new("property", new XAttribute("name", key), new XAttribute("value", value));
            return new XElement("map", new XAttribute("orientation", "staggered"), new XAttribute("staggeraxis", "y"),
                new XAttribute("staggerindex", "odd"), new XAttribute("width", 11), new XAttribute("height", 70),
                new XElement("properties", Field("GM", mode), Field("LMT", moves), Field("COLORS", colors),
                    Field("STAR1", star1), Field("STAR2", star2), Field("STAR3", star3), Field("DIFFICULTY", difficulty),
                    covers.Length == 0 ? null : Field("COVERS", covers),
                    goals.Length == 0 ? null : Field("GOALS", goals),
                    opening.Length == 0 ? null : Field("OPENING_SHOTS", opening)),
                new XElement("layer", new XAttribute("width", 11), new XAttribute("height", 70),
                    new XElement("data", tiles.Select(t => new XElement("tile", new XAttribute("gid", t)))))).ToString();
        }

        public void Validate(bool connected = true)
        {
            if (mode < 0 || mode > 1 || colors < 2 || colors > 5 || moves < 1 || moves > 500 ||
                star1 <= 0 || star1 >= star2 || star2 >= star3)
                throw new InvalidDataException("Invalid mode, budget, color count or star thresholds.");
            if (tiles.Length != 770 || tiles.Any(x => !(x is >= 0 and <= 7 or >= 11 and <= 15 or 20)))
                throw new InvalidDataException("Only legacy campaign tiles are supported.");
            if (tiles.Count(x => x == 7) != mode || !tiles.Any(x => x >= 1 && x <= 6) ||
                (!Orbit && tiles.Take(11).Count(x => x >= 1 && x <= 6) < 6))
                throw new InvalidDataException("Check center anchor, colors and top row targets.");
            int[] shots = Shots;
            if (shots.Length == 1 || shots.Any(x => x < 1 || x > 5 || !tiles.Contains(x)))
                throw new InvalidDataException("Supply at least two present colors or leave the opening empty.");
            var unique = new HashSet<int>();
            int portals = 0;
            foreach (string cover in covers.Split(new[]{','}, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] f = cover.Split(':');
                if (f.Length != 2 || !int.TryParse(f[0], out int i) || i < 0 || i >= tiles.Length ||
                    tiles[i] < 1 || tiles[i] > 5 || !CoverTypes.Contains(f[1]) || !unique.Add(i))
                    throw new InvalidDataException("Cover needs one exposed color and a valid type.");
                if (f[1] == "Portal") portals++;
            }
            if (portals % 2 != 0) throw new InvalidDataException("Portals need paired endpoints.");
            var conditions = new HashSet<string>();
            foreach (string condition in goals.Split(new[]{','}, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] f = condition.Split(':');
                if (!GoalTypes.Contains(f[0]) || f.Length != (f[0] == "CollectColors" ? 3 : 2) ||
                    !int.TryParse(f[1], out int amount) || amount < 1 ||
                    (f.Length == 3 && (!int.TryParse(f[2], out int color) || color < 1 || color > 5)) ||
                    !conditions.Add(f[0] + (f.Length == 3 ? f[2] : "")))
                    throw new InvalidDataException("Check goal kind, positive amount, color and duplicates.");
            }
            if (connected && Detached() != 0) throw new InvalidDataException("Disconnected board.");
        }

        public int Detached()
        {
            var model = new BoardEngine(70);
            for (int i = 0; i < tiles.Length; i++)
                if (tiles[i] != 0 && !model.Place(i, tiles[i] == 6 ? 1 : tiles[i]))
                    throw new InvalidDataException($"Invalid tile at {i}.");
            var group = new List<int>();
            model.Detached(Orbit, group);
            return group.Count;
        }

        public int Link(int level, string path)
        {
            foreach (string line in File.ReadLines(path))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                int[] values = line.Split(' ').Select(int.Parse).ToArray();
                if (values[0] != level) continue;
                if (Detached() != values[1]) throw new InvalidDataException($"Unexpected original connectivity at {level}.");
                foreach (int i in values.Skip(2))
                {
                    if (i < 11 || i >= tiles.Length || tiles[i] != 0) throw new InvalidDataException($"Invalid link {level}/{i}.");
                    tiles[i] = 6;
                }
                return values.Length - 2;
            }
            return 0;
        }
    }

    // Deterministic no-inventory search. Geometry is a settled 11-column reference viewport.
    // Device raycasts, active rotation, pot payouts and animated bugs are outside this model.
    internal sealed class CampaignSolver
    {
        readonly Draft draft;
        readonly Random shots, search;
        readonly double noise;
        readonly int[] opening;
        readonly List<int> palette = new(), live = new(), match = new(), fallen = new();
        readonly HashSet<int> wax = new();
        readonly List<(int id, int tile)> undo = new();
        readonly bool[] target = new bool[11];
        readonly double[] xs = new double[781], ys = new double[781];
        readonly Dictionary<int, int> angles = new();
        readonly GameSession session = new();
        public readonly BoardEngine Board = new(71);
        public readonly List<string> Trace = new();
        int openingIndex, reserve, current;
        double rotation, pivot;
        public int Moves => session.Sequence;
        public int Score { get; private set; }
        public bool Won => session.Phase == ShotPhase.Win;
        public int Stars => Score >= draft.star3 ? 3 : Score >= draft.star2 ? 2 : Score >= draft.star1 ? 1 : 0;
        public int Banks { get; private set; }
        public int Swaps { get; private set; }
        public int Drops { get; private set; }
        public int Credits { get; private set; }
        public string Status => Won ? "MODEL_WIN" : session.Phase == ShotPhase.Lose ? "BUDGET" : "NO_PATH";
        const double Wall = 3.33, Radius = .51, Top = 9.1, Rad = Math.PI / 180;

        public CampaignSolver(Draft level, int seed, bool connected = true, int strategy = 0)
        {
            level.Validate(connected);
            if (level.Extended) throw new NotSupportedException("Additional covers and goals require runtime playtest.");
            search = new Random(strategy);
            noise = strategy == 0 ? 0 : strategy % 4 + .5;
            draft = level;
            opening = level.Shots;
            var boardRandom = new Random(seed);
            shots = new Random(seed ^ 0x5EED);
            foreach (int v in level.tiles)
            {
                int c = v is >= 11 and <= 15 ? v - 10 : v;
                if (c >= 1 && c <= 5 && !palette.Contains(c)) palette.Add(c);
            }
            if (palette.Count == 0)
            {
                palette.AddRange(new[] {5,3});
                var options = new List<int> {1,2,4};
                while (palette.Count < level.colors)
                {
                    int index = boardRandom.Next(options.Count);
                    palette.Add(options[index]);
                    options.RemoveAt(index);
                }
            }
            for (int i = 0; i < level.tiles.Length; i++)
            {
                int v = level.tiles[i];
                if (v == 6) v = palette[boardRandom.Next(palette.Count)];
                if (v != 0 && !Board.Place(i, v)) throw new InvalidDataException($"Cannot place {i}.");
                if (!level.Orbit && i < 11)
                {
                    target[i] = v != 0;
                    if (v == 0) Credits++;
                }
            }
            RefreshPalette();
            current = Draw();
            reserve = Draw();
            if (level.Orbit)
            {
                int center = Array.IndexOf(level.tiles, 7);
                pivot = Top - .6 - live.Max(i => Math.Sqrt(Sq(X(i) - X(center)) + Sq(Y(i) - Y(center))));
            }
        }

        void RefreshPalette()
        {
            live.Clear();
            palette.Clear();
            for (int i = 0; i < Board.Count; i++)
            {
                if (Board[i] == 0) continue;
                live.Add(i);
                if (Board[i] <= 5 && !palette.Contains(Board[i])) palette.Add(Board[i]);
            }
        }

        int Draw()
        {
            if (openingIndex < opening.Length)
            {
                int c = opening[openingIndex++];
                if (palette.Contains(c)) return c;
            }
            return palette.Count == 0 ? 0 : palette[shots.Next(palette.Count)];
        }

        static double X(int i) => .67 * (i % 11) + .33 * (i / 11 % 2) - 3.17;
        static double Y(int i) => -.58 * (i / 11);
        static double Sq(double x) => x * x;

        // Reference portrait measurements from -compareTrace. In the first turn MoveLevelUp
        // uses the board offset. Later turns use the launcher offset and a lower clearance.
        internal static double VerticalHeight(int bottom, int moves)
        {
            double depth = -Y(bottom);
            return moves == 0 && depth > Top - (5.3685 - 2.5)
                ? depth + 5.3685 : Math.Max(Top, depth + 3.43);
        }

        // Follow the first intersection along each segment, reflecting once per wall.
        int Cast(int degrees, out int banks)
        {
            double x = draft.Orbit ? 0 : .03, y = 0, dx = Math.Sin(degrees * Rad), dy = Math.Cos(degrees * Rad);
            for (banks = 0; banks <= 2; banks++)
            {
                // The moving circle sweeps against 0.5-wide settled boxes. Reserve shots
                // use the smaller radius once the initial launcher animation has settled.
                double radius = draft.Orbit ? Radius : Moves == 0 ? .52 : .40;
                double wall = draft.Orbit ? Wall : 3.605 - (radius - .25);
                double side = dx == 0 ? double.PositiveInfinity : (Math.Sign(dx) * wall - x) / dx;
                double cap = dy > 0 ? (ys[0] - y) / dy : -y / dy;
                if (draft.Orbit && dy > 0) cap = (Top - y) / dy;
                double travel = Math.Min(side, cap);
                int hit = -1;
                foreach (int i in live)
                {
                    double u = xs[i] - x, v = ys[i] - y;
                    double chord = Sq(radius) - Sq(u * dy - v * dx);
                    if (chord < 0) continue;
                    double distance = u * dx + v * dy - Math.Sqrt(chord);
                    if (distance < 0 || distance >= travel) continue;
                    hit = i;
                    travel = distance;
                }
                x += dx * travel;
                y += dy * travel;
                if (hit < 0 && side < cap) { dx = -dx; continue; }
                if (hit < 0 && dy < 0) return -1;
                if (hit < 0 && draft.Orbit) { dy = -dy; continue; }

                int cell = -1;
                double min = 1.21;
                void Try(int id)
                {
                    if (Board[id] != 0 || Math.Abs(xs[id]) > 3.6 || ys[id] <= .5) return;
                    double d = Sq(xs[id] - x) + Sq(ys[id] - y);
                    if (d < min || (d == min && id < cell)) { cell = id; min = d; }
                }
                if (hit < 0) for (int i = 0; i < 11; i++) Try(i);
                else foreach (int i in Board.Neighbors(hit)) Try(i);
                return cell;
            }
            return -1;
        }

        void Candidates()
        {
            int center = Array.IndexOf(draft.tiles, 7);
            double height = VerticalHeight(live[live.Count - 1],Moves);
            double cos = Math.Cos(rotation), sin = Math.Sin(rotation);
            for (int i = 0; i < Board.Count; i++)
            {
                if (!draft.Orbit) { xs[i] = X(i) - .33; ys[i] = height + Y(i); }
                else
                {
                    double u = X(i) - X(center), v = Y(i) - Y(center);
                    xs[i] = u * cos - v * sin;
                    ys[i] = pivot + u * sin + v * cos;
                }
            }
            angles.Clear();
            for (int a = 0; a <= 58; a++)
            {
                int cell = Cast(a, out _);
                if (cell >= 0 && !angles.ContainsKey(cell)) angles.Add(cell, a);
                cell = Cast(-a, out _);
                if (cell >= 0 && !angles.ContainsKey(cell)) angles.Add(cell, -a);
            }
        }

        void Change(int i, int tile)
        {
            undo.Add((i, Board[i]));
            Board.Remove(i);
            if (tile != 0 && !Board.Place(i, tile)) throw new InvalidOperationException("Invalid simulated tile.");
        }

        void Pop(int i, int color)
        {
            Change(i, color);
            Board.Match(i, match);
            wax.Clear();
            if (match.Count < 3) return;
            foreach (int id in match)
            {
                foreach (int n in Board.Neighbors(id))
                    if (Board[n] is >= 11 and <= 15 or >= 21 and <= 25) wax.Add(n);
                Change(id, 0);
            }
            foreach (int w in wax) Change(w, Board[w] >= 21 ? Board[w] - 20 : Board[w] + 10);
        }

        void Fall()
        {
            Board.Detached(draft.Orbit, fallen);
            foreach (int id in fallen) Change(id, 0);
        }

        int Targets()
        {
            int n = 0;
            for (int i = 0; i < target.Length; i++)
                if (target[i] && Board[i] == 0) n++;
            return n;
        }

        bool Objective() => draft.Orbit ? Board.GhostFree() : Credits + Targets() >= 6;

        double Evaluate(int cell, int color)
        {
            Pop(cell, color);
            Fall();
            double value = Objective() ? 100000 : 0;
            value += Targets() * 24 + fallen.Count * 3 + wax.Count * 2;
            value += match.Count >= 3 ? 6 + match.Count * 2 : match.Count;
            value += draft.Orbit ? -Math.Abs(ys[cell] - pivot) * .1 : ys[cell] * .1;
            for (int k = undo.Count - 1; k >= 0; k--)
            {
                var old = undo[k];
                Board.Remove(old.id);
                if (old.tile != 0 && !Board.Place(old.id, old.tile)) throw new InvalidOperationException("Undo failed.");
            }
            undo.Clear();
            return value;
        }

        public int Current => current;
        public int Reserve => reserve;

        public bool Fire(int degrees, bool swap)
        {
            if (Won || Moves >= draft.moves || current == 0 || Math.Abs(degrees) > 58) return false;
            Candidates();
            if (Cast(degrees, out _) < 0) return false;
            Play(degrees, swap);
            return true;
        }

        public bool Step()
        {
            if (Won || Moves >= draft.moves || current == 0) return false;
            Candidates();
            double best = double.NegativeInfinity;
            int angle = 0;
            bool swap = false;
            foreach (var p in angles)
            {
                void Choose(int color, bool spare)
                {
                    double value = Evaluate(p.Key, color) - Math.Abs(p.Value) * .0001 + search.NextDouble() * noise;
                    if (value <= best) return;
                    best = value;
                    angle = p.Value;
                    swap = spare;
                }
                Choose(current, false);
                if (reserve > 0 && reserve != current) Choose(reserve, true);
            }
            if (double.IsNegativeInfinity(best)) return false;
            Play(angle, swap);
            return true;
        }

        void Play(int angle, bool swap)
        {
            int cell = Cast(angle, out int banks);
            PredictTurn(angle,swap,cell,banks);
        }

        public string PredictTurn(int angle,bool swap,int cell,int banks)
        {
            if (cell < 0 || cell >= Board.Count || Board[cell]!=0 || !session.Aim() || !session.Launch(draft.moves - Moves) || !session.Attach())
                throw new InvalidDataException("Illegal replay input.");
            if (swap) { (current, reserve) = (reserve, current); Swaps++; }
            Banks += banks;
            uint before = Board.Fingerprint();
            session.Resolve(() => Pop(cell, current), Fall, Objective, draft.moves - Moves);
            undo.Clear();
            if (match.Count >= 3) Score += GameSession.PopScore(match.Count);
            Drops += fallen.Count;
            Credits += Targets();
            for (int i = 0; i < target.Length; i++) if (Board[i] == 0) target[i] = false;
            Trace.Add($"{angle},{(swap ? 1 : 0)},{current},{cell},{banks},{before:X8},{Board.Fingerprint():X8},{Score},{session.Phase}");
            if (draft.Orbit)
            {
                double x = xs[cell], y = ys[cell];
                double cosine = (-x*x - y*(y-pivot)) / Math.Sqrt((x*x+y*y)*(x*x+Sq(y-pivot)));
                rotation += Math.Sign(x) * Math.Acos(Math.Min(1, Math.Max(-1, cosine))) / 4;
            }
            RefreshPalette();
            current = palette.Contains(reserve) ? reserve : Draw();
            reserve = Draw();
            return Trace[Trace.Count-1];
        }

        public void Verify(IEnumerable<string> trace)
        {
            foreach (string expected in trace)
            {
                Candidates();
                string[] fields = expected.Split(',');
                Play(int.Parse(fields[0], CultureInfo.InvariantCulture), fields[1] == "1");
                if (Trace[Trace.Count - 1] != expected)
                    throw new InvalidDataException($"Divergence at shot {Moves}.");
            }
        }
    }
}
