using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace GhostBubble.Campaign
{
    internal sealed class CampaignWindow : EditorWindow
    {
        static readonly int[] Codes = {0,1,2,3,4,5,6,7,11,12,13,14,15,20};
        static readonly string[] Labels = {"Erase","Blue","Green","Red","Violet","Gold","Random","Ghost","Wax 1","Wax 2","Wax 3","Wax 4","Wax 5","Stone"};
        static readonly string[] Modes = {"Classic • 6 top stars", "Orbit • rescue center"};
        static readonly Color[] Paint =
        {
            new(.18f,.2f,.22f), new(.07f,.36f,.8f), new(.01f,.55f,.29f), new(.81f,.19f,.18f),
            new(.51f,.21f,.75f), new(.91f,.56f,.02f), new(.26f,.45f,.46f), new(.72f,.57f,.65f)
        };
        [SerializeField] Draft draft = new();
        [SerializeField] int seed = 1729, level = 1, brush = 1, cover, goal, amount = 1, color = 1;
        [SerializeField] bool paintingCover;
        CampaignSolver sim;
        Vector2 scroll, panel;
        string result = "Load a level or paint an empty board.";
        bool swap;
        int degrees;
        readonly Vector3[] corners = new Vector3[6];

        [MenuItem("Tools/Ghost Bubble/Campaign workshop")]
        static void Open() => GetWindow<CampaignWindow>("Campaign");
        void OnEnable()
        {
            minSize = new Vector2(730, 540);
            Undo.undoRedoPerformed += Changed;
        }
        void OnDisable() => Undo.undoRedoPerformed -= Changed;
        void Changed() { sim = null; result = "Draft changed. Validate before export."; Repaint(); }
        void Edit(Action mutation)
        {
            Undo.RecordObject(this, "Edit campaign draft");
            mutation();
            EditorUtility.SetDirty(this);
            Changed();
        }

        void Try(Action action)
        {
            try { action(); }
            catch (Exception ex) { result = ex.Message; }
        }

        void Replace(Draft value)
        {
            Edit(() => draft = value);
            scroll = Vector2.zero;
        }

        void OnGUI()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUILayout.VerticalScope(GUILayout.Width(340)))
                {
                    panel = EditorGUILayout.BeginScrollView(panel);
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        level = EditorGUILayout.IntSlider(level, 1, 150);
                        if (GUILayout.Button(level > 99 ? "Load draft" : "Load linked")) Try(() =>
                        {
                            var d = CampaignAudit.Load(level);
                            if (level <= 99) d.Link(level, CampaignAudit.Resources + "/LegacyLinks.txt");
                            CampaignAudit.ApplyVillage(level, d);
                            Replace(d);
                        });
                    }
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        if (GUILayout.Button("New")) Replace(new Draft());
                        if (GUILayout.Button("Duplicate"))
                        {
                            var window = CreateInstance<CampaignWindow>();
                            window.draft = JsonUtility.FromJson<Draft>(JsonUtility.ToJson(draft));
                            window.titleContent = new GUIContent("Copy");
                            window.Show();
                        }
                        if (GUILayout.Button("Import")) Try(() =>
                        {
                            string path = EditorUtility.OpenFilePanel("Import XML", "Tools/Campaign", "");
                            if (path.Length > 0) Replace(Draft.Parse(File.ReadAllText(path)));
                        });
                        if (GUILayout.Button("Export copy")) Try(Export);
                    }
                    EditorGUI.BeginChangeCheck();
                    int mode = EditorGUILayout.Popup("Win condition", draft.mode, Modes);
                    int moves = EditorGUILayout.IntField("Shots", draft.moves);
                    int palette = EditorGUILayout.IntSlider("Random colors", draft.colors, 2, 5);
                    string opening = EditorGUILayout.TextField("Opening (1,2,…)", draft.opening);
                    string difficulty = EditorGUILayout.TextField("Difficulty", draft.difficulty);
                    int one = EditorGUILayout.IntField("Star 1", draft.star1);
                    int two = EditorGUILayout.IntField("Star 2", draft.star2);
                    int three = EditorGUILayout.IntField("Star 3", draft.star3);
                    string covers = EditorGUILayout.TextField("Covers", draft.covers);
                    string goals = EditorGUILayout.TextField("Additional goals", draft.goals);
                    if (EditorGUI.EndChangeCheck()) Edit(() =>
                    {
                        draft.mode = mode;
                        draft.moves = moves;
                        draft.colors = palette;
                        draft.opening = opening;
                        draft.star1 = one;
                        draft.star2 = two;
                        draft.star3 = three;
                        draft.difficulty = difficulty;
                        draft.covers = covers;
                        draft.goals = goals;
                    });
                    goal = EditorGUILayout.Popup("Goal", goal, Draft.GoalTypes);
                    amount = EditorGUILayout.IntField("Required", amount);
                    if (goal == 1) color = EditorGUILayout.IntSlider("Color ID", color, 1, 5);
                    if (GUILayout.Button("Add goal")) Edit(() =>
                    {
                        string entry = Draft.GoalTypes[goal] + ":" + amount + (goal == 1 ? ":" + color : "");
                        draft.goals = draft.goals.Length > 0 ? draft.goals + "," + entry : entry;
                    });
                    EditorGUILayout.Space();
                    paintingCover = GUILayout.Toggle(paintingCover, "Paint cover on a color • right-click clears");
                    if (paintingCover) cover = EditorGUILayout.Popup(cover, Draft.CoverTypes);
                    else brush = GUILayout.SelectionGrid(brush, Labels, 4);
                    if (GUILayout.Button("Validate draft")) Try(() => { draft.Validate(); result = "Valid structure and connectivity."; });
                    EditorGUILayout.Space();
                    EditorGUILayout.LabelField("Isolated model playtest", EditorStyles.boldLabel);
                    seed = EditorGUILayout.IntField("Seed", seed);
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        if (GUILayout.Button("Start / reset")) Try(() => { sim = new CampaignSolver(draft, seed); result = "Aim from vertical."; });
                        if (GUILayout.Button("Solve")) Try(() =>
                        {
                            sim = new CampaignSolver(draft, seed);
                            while (sim.Step()) { }
                            new CampaignSolver(draft, seed).Verify(sim.Trace);
                            result = $"{sim.Status} • replay verified";
                        });
                        if (GUILayout.Button("Edit")) Changed();
                    }
                    if (sim != null)
                    {
                        EditorGUILayout.LabelField($"Shot {sim.Moves}/{draft.moves} • {sim.Score} pop points");
                        swap = GUILayout.Toggle(swap, $"Swap {sim.Current} with {sim.Reserve}");
                        degrees = EditorGUILayout.IntSlider("Angle °", degrees, -58, 58);
                        using (new EditorGUILayout.HorizontalScope())
                        {
                            if (GUILayout.Button("Fire")) result = sim.Fire(degrees, swap) ? sim.Trace.Last() : "No valid shot";
                            if (GUILayout.Button("Best move")) result = sim.Step() ? sim.Trace.Last() : sim.Status;
                        }
                    }
                    EditorGUILayout.HelpBox(result, MessageType.Info);
                    EditorGUILayout.HelpBox("Settled view. No inventory or bonus pots. Overlay validation only. Play Mode required for approval.", MessageType.None);
                    EditorGUILayout.EndScrollView();
                }
                DrawGrid();
            }
        }

        void Export()
        {
            string xml = draft.Export();
            string output = EditorUtility.SaveFilePanel("Create a fresh draft", "Tools/Campaign", "Draft", "txt");
            if (output.Length == 0) return;
            using var stream = new FileStream(output, FileMode.CreateNew, FileAccess.Write);
            using var writer = new StreamWriter(stream);
            writer.Write(xml);
            result = "Exported " + output;
        }

        void DrawGrid()
        {
            scroll = EditorGUILayout.BeginScrollView(scroll);
            Rect canvas = GUILayoutUtility.GetRect(388, 70 * 28 + 8, GUILayout.ExpandWidth(false));
            var e = Event.current;
            var style = new GUIStyle(EditorStyles.miniBoldLabel) {alignment = TextAnchor.MiddleCenter};
            style.normal.textColor = Color.white;
            for (int i = 0; i < 770; i++)
            {
                int row = i / 11;
                if (row * 28 < scroll.y - 40 || row * 28 > scroll.y + position.height) continue;
                float x = canvas.x + 30 + i % 11 * 32 + (row % 2) * 16;
                float y = canvas.y + 18 + row * 28;
                if (i % 11 == 0) GUI.Label(new Rect(canvas.x, y - 10, 20, 20), row.ToString(), EditorStyles.miniLabel);
                Rect cell = new Rect(x - 15, y - 14, 30, 28);
                if (sim == null && (e.type == EventType.MouseDown || e.type == EventType.MouseDrag) &&
                    cell.Contains(e.mousePosition) && e.button <= 1)
                {
                    Edit(() =>
                    {
                        string prefix = i + ":";
                        var parts = draft.covers.Split(',').Where(v => v.Length > 0 && !v.StartsWith(prefix, StringComparison.Ordinal)).ToList();
                        if (paintingCover && e.button == 0) parts.Add(prefix + Draft.CoverTypes[cover]);
                        if (!paintingCover) draft.tiles[i] = e.button == 1 ? 0 : Codes[brush];
                        draft.covers = string.Join(",", parts);
                    });
                    e.Use();
                }
                if (e.type != EventType.Repaint) continue;
                int tile = sim == null ? draft.tiles[i] : sim.Board[i];
                int tint = tile >= 11 && tile != 20 ? tile % 10 : tile;
                for (int k = 0; k < 6; k++)
                {
                    float angle = k * Mathf.PI / 3;
                    corners[k] = new Vector3(x + Mathf.Sin(angle) * 17, y + Mathf.Cos(angle) * 17);
                }
                using (new Handles.DrawingScope(tint < 0 || tint >= Paint.Length ? Color.gray : Paint[tint]))
                    Handles.DrawAAConvexPolygon(corners);
                string mark = draft.covers.Split(',').FirstOrDefault(s => s.StartsWith(i + ":", StringComparison.Ordinal));
                string label = mark == null ? (tile == 0 ? "" : tile.ToString()) : mark.Split(':')[1];
                GUI.Label(cell, label.Substring(0, Math.Min(3, label.Length)), style);
            }
            EditorGUILayout.EndScrollView();
        }
    }
}
