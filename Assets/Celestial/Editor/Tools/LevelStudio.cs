using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

namespace Celestial.EditorTools
{
    public sealed class LevelStudio : EditorWindow
    {
        enum Brush { Select, Draw, Erase, Tile }
        Brush brush;
        TileType tile;
        [SerializeField] LevelData level = new LevelData { width = 7, height = 9 };
        ArrowData stroke;
        int arrowIndex = -1, tileIndex = -1;
        string status;
        Vector2 scroll;

        [MenuItem("Celestial/Level Studio")]
        static void Open() => GetWindow<LevelStudio>("Level Studio");

        public static void Edit(LevelData source)
        {
            var window = GetWindow<LevelStudio>("Level Studio");
            window.Load(JsonUtility.ToJson(source));
        }

        void Load(string json)
        {
            try
            {
                var next = JsonUtility.FromJson<LevelData>(json);
                if (next?.arrows == null || next.tiles == null || next.arrows.Exists(a => a?.cells == null)
                    || next.tiles.Exists(t => t == null)) throw new InvalidDataException("Malformed level");
                if (next.width < 1 || next.width > 64 || next.height < 1 || next.height > 64) throw new InvalidDataException("Dimensions must be 1 through 64");
                level = next;
                arrowIndex = tileIndex = -1;
                stroke = null;
                status = "";
                Repaint();
            }
            catch (Exception e) { status = e.Message; }
        }

        internal static bool ValidatePuzzle(LevelData puzzle, out string report)
        {
            try
            {
                var errors = LevelValidator.ValidateGeometry(puzzle);
                if (errors.Count > 0) { report = string.Join("\n", errors); return false; }
                var board = new BoardState(puzzle);
                var solution = PuzzleSolver.Solve(board);
                if (!solution.Solved) { report = "No solution found within budget"; return false; }
                var replay = new BoardState(puzzle);
                foreach (int id in solution.Moves)
                    if (!replay.TryMove(id).Success) throw new InvalidDataException("Replay failed");
                if (!replay.IsComplete) throw new InvalidDataException("Incomplete replay");
                puzzle.solution = new List<int>(solution.Moves);
                puzzle.difficulty = DifficultyEvaluator.Evaluate(puzzle);
                report = $"Solved in {puzzle.solution.Count} moves · Difficulty {puzzle.difficulty:0.00}";
                return true;
            }
            catch (Exception e) { report = e.Message; return false; }
        }

        void Save(bool validate)
        {
            if (validate && !ValidatePuzzle(level, out status)) return;
            if (!validate) level.solution = new List<int>();
            string path = EditorUtility.SaveFilePanel("Save puzzle", "", $"Level-{level.levelId}", "json");
            if (path.Length > 0) File.WriteAllText(path, JsonUtility.ToJson(level, true));
        }

        void OnGUI()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Load"))
                {
                    string path = EditorUtility.OpenFilePanel("Load puzzle", "", "json");
                    if (path.Length > 0) Load(File.ReadAllText(path));
                }
                if (GUILayout.Button("Save draft")) Save(false);
                if (GUILayout.Button("Export")) Save(true);
                if (GUILayout.Button("Validate")) ValidatePuzzle(level, out status);
                using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
                    if (GUILayout.Button("Play") && ValidatePuzzle(level, out status))
                    {
                        SessionState.SetString("Celestial.PlayLevel", JsonUtility.ToJson(level));
                        PreviewScene.Enter();
                    }
            }
            if (!string.IsNullOrEmpty(status)) EditorGUILayout.HelpBox(status, MessageType.Info);
            EditorGUI.BeginChangeCheck();
            level.width = EditorGUILayout.IntSlider("Width", level.width, 1, 64);
            level.height = EditorGUILayout.IntSlider("Height", level.height, 1, 64);
            brush = (Brush)GUILayout.Toolbar((int)brush, Enum.GetNames(typeof(Brush)));
            if (brush == Brush.Tile) tile = (TileType)EditorGUILayout.EnumPopup("Place", tile);
            EditorGUILayout.LabelField("Drag from tail to head. Right click to erase.");
            Rect area = GUILayoutUtility.GetRect(100, Mathf.Max(150, position.height * .47f), GUILayout.ExpandWidth(true));
            Rect grid = Preview(level, area);
            Paint(grid);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            using (var serialized = new SerializedObject(this))
            {
                var root = serialized.FindProperty("level");
                foreach (string name in new[] {"levelId", "seed", "constellationChain"})
                    EditorGUILayout.PropertyField(root.FindPropertyRelative(name), true);
                if (arrowIndex >= 0 && arrowIndex < level.arrows.Count)
                {
                    EditorGUILayout.HelpBox("For twins, set reciprocal twin IDs. Set key ID to the unlocking arrow. Zero means none.", MessageType.None);
                    var item = root.FindPropertyRelative("arrows").GetArrayElementAtIndex(arrowIndex);
                    EditorGUILayout.PropertyField(item, new GUIContent("Arrow " + level.arrows[arrowIndex].id), true);
                }
                if (tileIndex >= 0 && tileIndex < level.tiles.Count)
                    EditorGUILayout.PropertyField(root.FindPropertyRelative("tiles").GetArrayElementAtIndex(tileIndex), new GUIContent("Tile"), true);
                serialized.ApplyModifiedProperties();
            }
            EditorGUILayout.EndScrollView();
            if (EditorGUI.EndChangeCheck()) status = "";
        }

        void Paint(Rect grid)
        {
            var e = Event.current;
            if (e.rawType == EventType.MouseUp) stroke = null;
            if (!grid.Contains(e.mousePosition) || (e.type != EventType.MouseDown && e.type != EventType.MouseDrag)) return;
            float size = grid.width / level.width;
            var c = new Cell((int)((e.mousePosition.x - grid.x) / size), level.height - 1 - (int)((e.mousePosition.y - grid.y) / size));
            int a = level.arrows.FindIndex(v => v.cells.Contains(c));
            int t = level.tiles.FindIndex(v => v.cell.Equals(c));
            if (e.button == 1 || brush == Brush.Erase)
            {
                if (a >= 0) level.arrows.RemoveAt(a);
                else if (t >= 0) level.tiles.RemoveAt(t);
                arrowIndex = tileIndex = -1;
            }
            else if (brush == Brush.Select)
            {
                arrowIndex = a;
                tileIndex = t;
            }
            else if (a < 0 && t < 0)
            {
                if (brush == Brush.Tile)
                {
                    level.tiles.Add(new TileData { cell = c, type = tile });
                    tileIndex = level.tiles.Count - 1;
                    arrowIndex = -1;
                }
                else if (e.type == EventType.MouseDown)
                {
                    int id = 1;
                    foreach (var existing in level.arrows) id = Math.Max(id, existing.id + 1);
                    stroke = new ArrowData { id = id, cells = new List<Cell> { c } };
                    level.arrows.Add(stroke);
                    arrowIndex = level.arrows.Count - 1;
                    tileIndex = -1;
                }
                else if (stroke != null)
                {
                    Cell d = c - stroke.Head;
                    if (Math.Abs(d.x) + Math.Abs(d.y) != 1) return;
                    stroke.direction = d.x > 0 ? Direction.Right : d.x < 0 ? Direction.Left : d.y > 0 ? Direction.Up : Direction.Down;
                    stroke.cells.Add(c);
                }
            }
            status = "";
            e.Use();
            Repaint();
        }

        internal static Rect Preview(LevelData puzzle, Rect area)
        {
            float side = Mathf.Min(area.width / puzzle.width, area.height / puzzle.height);
            Rect grid = new Rect(area.center.x - puzzle.width * side / 2, area.y, puzzle.width * side, puzzle.height * side);
            if (Event.current.type != EventType.Repaint) return grid;
            Vector3 Point(Cell c) => new Vector3(grid.x + (c.x + .5f) * side, grid.yMax - (c.y + .5f) * side);
            EditorGUI.DrawRect(grid, new Color(.07f,.09f,.19f));
            Handles.BeginGUI();
            Color prior = Handles.color;
            Handles.color = Color.gray;
            for (int x = 0; x < puzzle.width; x++)
                for (int y = 0; y < puzzle.height; y++)
                    Handles.DrawSolidDisc(Point(new Cell(x,y)), Vector3.forward, 1);
            foreach (var tile in puzzle.tiles)
            {
                var p = Point(tile.cell);
                EditorGUI.DrawRect(new Rect(p.x - side*.4f,p.y - side*.4f,side*.8f,side*.8f), new Color(.4f,.31f,.42f));
                GUI.Label(new Rect(p.x - 5,p.y - 9,16,18), tile.type.ToString().Substring(0,1));
            }
            foreach (var arrow in puzzle.arrows)
            {
                if (arrow.cells.Count == 0) continue;
                Handles.color = Color.HSVToRGB(Mathf.Repeat(arrow.id * .38f, 1), .28f, .98f);
                var points = arrow.cells.ConvertAll(Point).ToArray();
                if (points.Length > 1) Handles.DrawAAPolyLine(side * .16f, points);
                var p = Point(arrow.Head);
                var d = (arrow.direction == Direction.Up ? Vector3.down : arrow.direction == Direction.Down ? Vector3.up :
                    arrow.direction == Direction.Left ? Vector3.left : Vector3.right) * (side * .33f);
                var n = new Vector3(d.y,-d.x) * .8f;
                Handles.DrawAAConvexPolygon(p+d,p-d*.5f+n,p-d*.5f-n);
                if (side > 23) GUI.Label(new Rect(points[0].x - 5, points[0].y - 12, 35, 20), arrow.id.ToString(), EditorStyles.whiteBoldLabel);
            }
            Handles.color = prior;
            Handles.EndGUI();
            return grid;
        }
    }
}

