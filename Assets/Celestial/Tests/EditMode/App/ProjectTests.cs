using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Celestial.Tests
{
    public sealed class ProjectTests
    {
        [Test]
        public void StartupSceneContainsGameAndAudioListener()
        {
            var scene=EditorBuildSettings.scenes[0];
            Assert.IsTrue(scene.enabled);
            Assert.AreEqual("Assets/Celestial/Scenes/Celestial.unity", scene.path);
            var loaded=SceneManager.GetSceneByPath(scene.path);
            bool owned=!loaded.isLoaded;
            if (owned) loaded=EditorSceneManager.OpenScene(scene.path,OpenSceneMode.Additive);
            try
            {
                int games=0;
                foreach (var root in loaded.GetRootGameObjects())
                {
                    if (!root.GetComponent<CelestialApp>()) continue;
                    games++;
                    Assert.IsTrue(root.GetComponent<Camera>().enabled);
                    Assert.IsTrue(root.GetComponent<AudioListener>().enabled);
                }
                Assert.AreEqual(1,games);
                Assert.IsNotNull(Resources.Load<GameObject>("Board").GetComponent<BoardGraphic>());
                Assert.AreEqual(SkyBook.ThemeCount,Resources.Load<SkyBook>("SkyBook").themes.Length);
                Assert.IsNotNull(Resources.Load<Shader>("Planet"));
                Assert.IsNotNull(Resources.Load<Texture2D>("Sky/Marble"));
            }
            finally { if (owned) EditorSceneManager.CloseScene(loaded,true); }
        }

        [Test]
        public void EveryAuthoringWindowIsAvailable()
        {
            foreach (var type in new[] { typeof(EditorTools.LevelStudio), typeof(EditorTools.GeneratorStudio), typeof(EditorTools.ThemeStudio) })
            {
                var window=ScriptableObject.CreateInstance(type);
                try { Assert.IsInstanceOf<EditorWindow>(window); }
                finally { Object.DestroyImmediate(window); }
            }
        }

        [Test]
        public void SeededLevelsReplayAcrossEveryBand()
        {
            var book=Resources.Load<SkyBook>("SkyBook");
            for (int n=1;n<=110;n++)
            {
                var level=LevelGenerator.Campaign(n,book.campaignSeed);
                Assert.IsEmpty(LevelValidator.ValidateGeometry(level));
                var run=new BoardState(level);
                foreach(int id in level.solution)
                    Assert.IsTrue(run.TryMove(id).Success,"Failed campaign replay at level "+n);
                Assert.IsTrue(run.IsComplete,"Incomplete campaign replay at level "+n);
            }
        }
    }
}
