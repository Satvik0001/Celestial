using UnityEditor;
using UnityEngine;

namespace Celestial.EditorTools
{
    public sealed class ThemeStudio : EditorWindow
    {
        SkyBook book;
        SerializedObject data;
        Vector2 scroll;
        int index;

        [MenuItem("Celestial/Theme Studio")]
        static void Open() => GetWindow<ThemeStudio>("Theme Studio");

        void OnEnable() => book = Resources.Load<SkyBook>("SkyBook");
        void OnInspectorUpdate() => Repaint();

        void OnGUI()
        {
            book = (SkyBook)EditorGUILayout.ObjectField("Palette library", book, typeof(SkyBook), false);
            if (!book || book.themes == null || book.themes.Length == 0) return;
            if (data == null || data.targetObject != book) data = new SerializedObject(book);
            index = EditorGUILayout.IntSlider("Theme", index, 0, book.themes.Length - 1);
            SkyTheme t = book.themes[index];
            Rect sky = GUILayoutUtility.GetRect(100, 240, GUILayout.ExpandWidth(true));
            if (Event.current.type == EventType.Repaint && t != null)
            {
                for (int i = 0; i < 100; i++)
                    EditorGUI.DrawRect(new Rect(sky.x, sky.y + i * 2.4f, sky.width, 3), Color.Lerp(t.zenith, t.horizon, i / 99f));
                float time = (float)EditorApplication.timeSinceStartup * t.animationSpeed;
                for (int i = 0; i < 72; i++)
                    Dot(sky, Mathf.Repeat(i * .618f, 1), Mathf.Repeat(i * .353f, 1), 2,
                        Tint(t.ink, t.starIntensity * (.35f + .25f * Mathf.Sin(time + i))));
                for (int i = 0; i < 18; i++)
                    Dot(sky, Mathf.Repeat(time * .25f - i * .01f, 1), .26f + .02f * Mathf.Sin(i), 4,
                        Tint(t.accent, t.particleIntensity * (1 - i / 18f)));
                GUI.Label(new Rect(sky.x + 16, sky.y + 12, sky.width - 32, 28), t.title,
                    new GUIStyle(EditorStyles.boldLabel) { normal = { textColor = t.ink } });
                if (t.arrows != null)
                {
                    Handles.BeginGUI();
                    Color prior = Handles.color;
                    for (int i = 0; i < t.arrows.Length; i++)
                    {
                        Handles.color = t.arrows[i];
                        Vector3 p = new Vector3(sky.x + sky.width * (i + .5f) / t.arrows.Length, sky.y + 110);
                        Handles.DrawAAPolyLine(6, p + Vector3.up * 70, p);
                        Handles.DrawAAConvexPolygon(p + Vector3.down * 10, p + new Vector3(10,10), p + new Vector3(-10,10));
                    }
                    Handles.color = prior;
                    Handles.EndGUI();
                }
            }
            data.Update();
            scroll = EditorGUILayout.BeginScrollView(scroll);
            var theme = data.FindProperty("themes").GetArrayElementAtIndex(index);
            theme.isExpanded = true;
            EditorGUILayout.PropertyField(theme, true);
            EditorGUILayout.EndScrollView();
            data.ApplyModifiedProperties();
            if (GUILayout.Button("Save library")) AssetDatabase.SaveAssetIfDirty(book);
        }

        static Color Tint(Color color, float alpha) { color.a = Mathf.Clamp01(alpha); return color; }
        static void Dot(Rect rect, float x, float y, float size, Color color) =>
            EditorGUI.DrawRect(new Rect(rect.x + x * rect.width, rect.y + y * rect.height, size, size), color);
    }
}
