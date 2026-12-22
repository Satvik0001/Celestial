#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Celestial.Tests
{
    public sealed class SceneBindingTests
    {
        const string PathToGame="Assets/Celestial/Scenes/Celestial.unity";
        Scene scene;
        CelestialApp app;
        SoftButton play;
        Text caption;
        Vector2 position;
        string folder;

        void Loaded(Scene loaded,LoadSceneMode mode)
        {
            if (loaded.path!=PathToGame) return;
            scene=loaded;
            app=scene.GetRootGameObjects().Select(go=>go.GetComponent<CelestialApp>()).First(c=>c);
            app.profileDirectory=folder;
            app.Stage.board.rectTransform.sizeDelta+=Vector2.left*8;
            app.Stage.board.rectTransform.anchoredPosition+=Vector2.right*3;
            var home=app.Stage.screens[(int)Page.Home];
            play=home.GetComponentsInChildren<SoftButton>(true).Single(b=>b.name=="Play");
            var rect=(RectTransform)play.transform;
            position=rect.anchoredPosition+=Vector2.right*7;
            caption=play.GetComponentInChildren<Text>(true);
            caption.text="Inspector test";
            caption.fontSize=16;
            caption.color=Color.cyan;
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            SceneManager.sceneLoaded-=Loaded;
            if (scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
            if (folder!=null && Directory.Exists(folder))
            {
                foreach (var file in Directory.GetFiles(folder,"sky-*.json")) File.Delete(file);
                Directory.Delete(folder);
            }
        }

        [UnityTest]
        public IEnumerator AuthoredControlsKeepEditsAndRebindOnNavigation()
        {
            folder=Path.Combine(Application.temporaryCachePath,"CelestialScene-"+Guid.NewGuid().ToString("N"));
            SceneManager.sceneLoaded+=Loaded;
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(PathToGame,new LoadSceneParameters(LoadSceneMode.Additive));
            yield return null;
            Assert.IsNotNull(app);
            var stage=app.Stage;
            Assert.IsTrue(stage.roundedPanel);
            Assert.AreEqual(380,stage.board.rectTransform.sizeDelta.x,.01f);
            Assert.AreEqual(3,stage.board.rectTransform.anchoredPosition.x,.01f);
            Assert.AreEqual(5,stage.audioRig.GetComponentsInChildren<AudioSource>().Length);
            Assert.AreEqual(2,stage.audioRig.GetComponentsInChildren<AudioSource>().Count(s=>s.loop && s.clip));
            Assert.AreEqual(Enum.GetValues(typeof(Page)).Length,stage.screens.Length);
            Assert.AreEqual(Enum.GetValues(typeof(Dialog)).Length,stage.dialogs.Length);
            for (int pass=0;pass<2;pass++)
            {
                foreach (Page page in Enum.GetValues(typeof(Page)))
                {
                    app.PreviewPage(page);
                    Canvas.ForceUpdateCanvases();
                    var panel=stage.screens[(int)page];
                    Assert.IsTrue(panel.gameObject.activeInHierarchy,page.ToString());
                    Assert.AreEqual(1,stage.screens.Count(p=>p.isActiveAndEnabled));
                    Assert.Greater(panel.GetComponentsInChildren<Graphic>().Length,0,page.ToString());
                }
            }
            app.PreviewPage(Page.Play);
            var hint=stage.GetComponentsInChildren<SoftButton>().Single(b=>b.name=="Hint");
            hint.onClick.Invoke();
            Assert.IsTrue(stage.dialogs[(int)Dialog.Hint].isActiveAndEnabled);
            stage.GetComponentsInChildren<SoftButton>().Single(b=>b.name=="Cancel").onClick.Invoke();
            Assert.IsFalse(stage.dialogs.Any(d=>d.isActiveAndEnabled));
            app.PreviewPage(Page.Home);
            Assert.AreSame(play,stage.GetComponentsInChildren<SoftButton>().Single(b=>b.name=="Play"));
            Assert.AreEqual(position.x,((RectTransform)play.transform).anchoredPosition.x,.01f);
            Assert.AreEqual("Inspector test",caption.text);
            Assert.AreEqual(Color.cyan,caption.color);
            Assert.AreEqual(16,caption.fontSize);
            var settings=stage.GetComponentsInChildren<SoftButton>().Single(b=>b.name=="Settings");
            settings.onClick.Invoke();
            Assert.AreEqual(Page.Settings,app.Current);
            app.Go(Page.Audio);
            var music=stage.GetComponentsInChildren<Slider>()[0];
            music.value=.21f;
            Assert.AreEqual(.21f,app.Prefs.music,.001f);
            music.value=0;
            foreach (var source in stage.audioRig.GetComponentsInChildren<AudioSource>())
                if (source.loop) Assert.AreEqual(0,source.volume);
            yield return null;
        }
    }
}
#endif
