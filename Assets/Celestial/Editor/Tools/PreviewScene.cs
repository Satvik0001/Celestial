using UnityEditor;
using UnityEditor.SceneManagement;

namespace Celestial.EditorTools
{
    // Only override the launch scene for the requested preview. Restore the user's setting after play.
    [InitializeOnLoad]
    internal static class PreviewScene
    {
        const string Previous = "Celestial.PreviousScene";
        const string Game = "Assets/Celestial/Scenes/Celestial.unity";
        static PreviewScene() => EditorApplication.playModeStateChanged += OnMode;

        [MenuItem("Celestial/Open game scene")]
        internal static void Open()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(Game);
        }

        public static void Enter()
        {
            var old = EditorSceneManager.playModeStartScene;
            SessionState.SetString(Previous, old ? AssetDatabase.GetAssetPath(old) : "");
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(Game);
            EditorApplication.isPlaying = true;
        }

        static void OnMode(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredEditMode) return;
            string previous = SessionState.GetString(Previous,"-");
            if (previous == "-") return;
            SessionState.EraseString(Previous);
            SessionState.EraseString("Celestial.PlayLevel");
            EditorSceneManager.playModeStartScene = previous.Length==0 ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous);
        }
    }
}
