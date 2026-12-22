using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Celestial.EditorTools
{
    public sealed class GeneratorStudio : EditorWindow
    {
        [SerializeField] GenerationConfig config;
        int count = 20, index;
        Vector2 scroll;
        string status;
        readonly List<LevelData> results = new List<LevelData>();

        [MenuItem("Celestial/Generator Studio")]
        static void Open() => GetWindow<GeneratorStudio>("Generator Studio");

        void OnEnable() => config ??= LevelGenerator.ConfigForLevel(10);

        void OnGUI()
        {
            scroll = EditorGUILayout.BeginScrollView(scroll);
            using (var data = new SerializedObject(this))
            {
                var settings = data.FindProperty("config");
                settings.isExpanded = true;
                EditorGUILayout.PropertyField(settings, true);
                data.ApplyModifiedProperties();
            }
            EditorGUILayout.EndScrollView();
            count = Mathf.Clamp(EditorGUILayout.IntField("Batch size", count), 1, 10000);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Generate")) Generate(1);
                if (GUILayout.Button("Batch")) Generate(count);
                if (GUILayout.Button("Reset")) config = LevelGenerator.ConfigForLevel(10);
            }
            if (!string.IsNullOrEmpty(status)) EditorGUILayout.HelpBox(status, MessageType.Info);
            if (results.Count == 0) return;
            index = EditorGUILayout.IntSlider("Preview", index, 0, results.Count - 1);
            var puzzle = results[index];
            GUILayout.Label($"Seed {puzzle.seed}   Difficulty {puzzle.difficulty:F2}   {puzzle.solution.Count} moves");
            LevelStudio.Preview(puzzle, GUILayoutUtility.GetRect(100, position.height * .32f, GUILayout.ExpandWidth(true)));
            if (GUILayout.Button("Open in Level Studio")) LevelStudio.Edit(puzzle);
            if (GUILayout.Button("Export validated batch"))
            {
                var folder = EditorUtility.OpenFolderPanel("Export puzzles", "", "");
                if (folder.Length == 0) return;
                int written = 0;
                foreach (var level in results)
                {
                    var file = Path.Combine(folder, $"Puzzle-{level.levelId}-{level.seed}.json");
                    if (File.Exists(file)) continue;
                    File.WriteAllText(file, JsonUtility.ToJson(level, true));
                    written++;
                }
                status = $"Saved {written} puzzles. Skipped {results.Count - written} existing files.";
            }
        }

        void Generate(int quantity)
        {
            results.Clear();
            index = 0;
            var timer = System.Diagnostics.Stopwatch.StartNew();
            string lastError = "";
            int attempts = 0;
            float total = 0;
            var settings = JsonUtility.ToJson(config);
            try
            {
                for (int i = 0; i < quantity; i++)
                {
                    if (quantity > 1 && EditorUtility.DisplayCancelableProgressBar("Generating puzzles", $"{i}/{quantity}", i / (float)quantity)) break;
                    attempts++;
                    var request = JsonUtility.FromJson<GenerationConfig>(settings);
                    request.seed = unchecked(request.seed + i);
                    request.levelId += i;
                    var puzzle = LevelGenerator.Generate(request);
                    if (!LevelStudio.ValidatePuzzle(puzzle, out string report)) { lastError = report; continue; }
                    results.Add(puzzle);
                    total += puzzle.difficulty;
                }
            }
            catch (Exception e) { lastError = e.Message; }
            finally { EditorUtility.ClearProgressBar(); }
            status = $"{results.Count}/{attempts} solved and replayed in {timer.ElapsedMilliseconds} ms. Mean difficulty {total / Mathf.Max(1, results.Count):F2}. {lastError}";
        }
    }
}
