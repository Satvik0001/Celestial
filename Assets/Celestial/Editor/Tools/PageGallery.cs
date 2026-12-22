using System;
using UnityEditor;
using UnityEngine;

namespace Celestial.EditorTools
{
    internal sealed class PageGallery : EditorWindow
    {
        Vector2 scroll;

        [MenuItem("Celestial/Page Gallery")]
        public static void Open() => GetWindow<PageGallery>("Page Gallery").Show();

        void OnGUI()
        {
            var stage=FindAnyObjectByType<CelestialStage>();
            if (!stage)
            {
                if (GUILayout.Button("Open Celestial scene")) PreviewScene.Open();
                return;
            }
            EditorGUILayout.HelpBox(Application.isPlaying ?
                "Play previews use a temporary profile. Leave Play mode to save visual edits." :
                "Choose a screen to frame it in Scene view. Edit its children in the Inspector. Play starts on Home.",MessageType.Info);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Canvas")) Selection.activeGameObject=stage.gameObject;
                if (GUILayout.Button("Audio")) Selection.activeGameObject=stage.audioRig.gameObject;
                if (GUILayout.Button("Themes")) Selection.activeObject=stage.skyBook;
            }
            scroll=EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.LabelField("Screens",EditorStyles.boldLabel);
            foreach (Page page in Enum.GetValues(typeof(Page)))
                if (GUILayout.Button(ObjectNames.NicifyVariableName(page.ToString()),GUILayout.Height(23)))
                {
                    if (Application.isPlaying) FindAnyObjectByType<CelestialApp>().PreviewPage(page);
                    else Show(stage,page);
                }
            if (!Application.isPlaying)
            {
                EditorGUILayout.LabelField("Gameplay dialogs",EditorStyles.boldLabel);
                foreach (Dialog id in Enum.GetValues(typeof(Dialog)))
                    if (GUILayout.Button(ObjectNames.NicifyVariableName(id.ToString()),GUILayout.Height(23)))
                        Show(stage,Page.Play,id);
            }
            EditorGUILayout.EndScrollView();
        }

        internal static void Show(CelestialStage stage,Page page,Dialog? dialog=null)
        {
            var screen=stage.screens[(int)page];
            var popup=dialog.HasValue ? stage.dialogs[(int)dialog.Value] : null;
            void Toggle(Component item,bool visible)
            {
                if (!item || item.gameObject.activeSelf==visible) return;
                Undo.RecordObject(item.gameObject,"Show Celestial screen");
                item.gameObject.SetActive(visible);
                EditorUtility.SetDirty(item.gameObject);
            }
            foreach (var item in stage.screens) Toggle(item,item==screen);
            foreach (var item in stage.dialogs) Toggle(item,item==popup);
            Toggle(stage.board,page==Page.Play);
            Canvas.ForceUpdateCanvases();
            Selection.activeGameObject=(popup ? popup : screen).gameObject;
            var view=SceneView.lastActiveSceneView;
            if (!view) return;
            view.in2DMode=true;
            var rect=stage.safeArea;
            view.Frame(new Bounds(rect.position,Vector3.Scale(rect.rect.size,rect.lossyScale)),true);
            view.Repaint();
        }
    }

    [CustomEditor(typeof(CelestialStage))]
    internal sealed class StageInspector : Editor
    {
        public override void OnInspectorGUI()
        {
            var stage=(CelestialStage)target;
            if (!Application.isPlaying)
            {
                int index=Array.FindIndex(stage.screens,item=>item && item.gameObject.activeSelf);
                var page=(Page)Mathf.Max(0,index);
                var selected=(Page)EditorGUILayout.EnumPopup("Scene preview",page);
                if (page!=selected || GUILayout.Button("Frame screen in Scene view"))
                    PageGallery.Show(stage,selected);
            }
            if (GUILayout.Button("Open Page Gallery")) PageGallery.Open();
            if (GUILayout.Button("Select Audio")) Selection.activeGameObject=stage.audioRig.gameObject;
            EditorGUILayout.Space();
            DrawDefaultInspector();
        }
    }

    [CustomEditor(typeof(ScreenLayout))]
    internal sealed class ScreenInspector : Editor
    {
        public override void OnInspectorGUI()
        {
            EditorGUILayout.HelpBox("Expand this panel in the Hierarchy. Adjust RectTransforms, text, colours and button styling on the child objects. Player data is refreshed in Play mode.",MessageType.Info);
            if (GUILayout.Button("Open Page Gallery")) PageGallery.Open();
        }
    }
}
