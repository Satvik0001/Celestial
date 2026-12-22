using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using static Celestial.Panels;

namespace Celestial
{
    public enum Page { Home, Welcome, Loading, Play, Pause, Restart, Leave, Won, Settings, Access,
        Audio, Help, Info, Levels, Themes, Collection, Stats, Unlock, Problem, Lose, ThemePreview, StarDetail, Sources }

    public sealed class CelestialApp : MonoBehaviour
    {
        public Page Current { get; private set; }
        public PlaySession Session { get; private set; }
        public Observatory Profile { get; private set; }
        public BoardGraphic Board { get; private set; }
        public SkyBook Book { get; private set; }
        public Preferences Prefs => Profile.prefs;
        public int Today
        {
            get { var date = DateTime.UtcNow; return date.Year*10000+date.Month*100+date.Day; }
        }

        readonly Stack<Page> history = new();
        [SerializeField] CelestialStage stage;
        public CelestialStage Stage => stage;
        ScreenLayout screen;
        RectTransform safe, surface;
        Canvas canvas;
        SkyBackdrop sky;
        Feedback feedback;
        ProfileStore store;
        LevelQueue queue;
        Panels ui;
        MenuPages menus;
        PlayHud hud;
        Rect lastArea;
        Vector2 boardOffset, boardResize;
        Vector2Int resolution;
        bool preview, unsaved;
        float settingsDelay;
        int loading;
        int day;
        Coroutine entering;
        GameObject events;

        // An explicit path keeps automated sessions independent of a player's files.
        [NonSerialized] public string profileDirectory;

        void Start()
        {
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.Portrait;
            Book = stage ? stage.skyBook : Resources.Load<SkyBook>("SkyBook");
            LevelData studio = null;
            string galleryPage = "";
#if UNITY_EDITOR
            string previewJson = UnityEditor.SessionState.GetString("Celestial.PlayLevel","");
            UnityEditor.SessionState.EraseString("Celestial.PlayLevel");
            galleryPage = UnityEditor.SessionState.GetString("Celestial.PreviewPage","");
            UnityEditor.SessionState.EraseString("Celestial.PreviewPage");
            if (!string.IsNullOrEmpty(previewJson))
            {
                studio = JsonUtility.FromJson<LevelData>(previewJson);
                preview = LevelValidator.Validate(studio).Count == 0;
            }
#endif
            store = new ProfileStore(profileDirectory ?? Path.Combine(Application.persistentDataPath,"Observatory"));
            Profile = preview ? new Observatory { introduced = true } : store.Load();
            unsaved = store.ReadOnly;
            queue = new LevelQueue(Book);
            feedback = stage ? stage.audioRig : Ensure<Feedback>(gameObject);
            ui = new Panels(()=>feedback.Play(Signal.Button),stage?.roundedPanel,stage?.typeface);
            menus = new MenuPages(this,ui);
            hud = new PlayHud(this,ui);
            if (stage)
            {
                stage.Prepare();
                canvas=stage.GetComponent<Canvas>();
                safe=stage.safeArea;
                Board=stage.board;
                boardOffset=Board.rectTransform.anchoredPosition-new Vector2(0,11-CelestialStage.ReferenceHeight*.5f);
                boardResize=Board.rectTransform.sizeDelta-new Vector2(388,CelestialStage.ReferenceHeight-252);
                sky=stage.backdrop;
            }
            else
            {
                // Standalone studio and test hosts can run without a serialized scene.
                canvas = new GameObject("Celestial",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster)).GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                var backdrop=Node("Firmament",canvas.transform,0,0,0,0);
                Stretch(backdrop);
                sky = backdrop.gameObject.AddComponent<SkyBackdrop>();
                safe=Node("Safe area",canvas.transform,0,0,390,800);
                safe.anchorMin=safe.anchorMax=Vector2.zero;
                Board=Instantiate(Resources.Load<GameObject>("Board"),safe).GetComponent<BoardGraphic>();
            }
            if (!EventSystem.current)
                events = new GameObject("Input",typeof(EventSystem),typeof(InputSystemUIInputModule));
            Board.MoveRequested += TryRelease;
            Board.Cue += OnCue;
            Layout(Screen.safeArea);
            ApplyPreferences();
            day=Today;
            if (preview) Open(new BoardState(studio),Journey.Studio,studio.levelId,false);
            else if (Enum.TryParse(galleryPage,out Page gallery)) PreviewPage(gallery);
            else Home();
        }

        void Layout(Rect area)
        {
            resolution = new Vector2Int(Screen.width,Screen.height);
            lastArea = area;
            if (area.width <= 0 || area.height <= 0) area = new Rect(0,0,Screen.width,Screen.height);
            float scale = Mathf.Max(.01f,Mathf.Min(area.width/390f, area.height/650f));
            ui.Height = Mathf.Clamp(area.height/scale,650,970);
            safe.sizeDelta=new Vector2(390,ui.Height);
            canvas.scaleFactor=scale;
            safe.anchoredPosition=area.center/scale;
            if (!stage) Board.rectTransform.anchorMin = Board.rectTransform.anchorMax = new Vector2(.5f,1);
            Board.rectTransform.sizeDelta = new Vector2(388,ui.Height-252)+boardResize;
            Board.rectTransform.anchoredPosition = new Vector2(0,-ui.Height*.5f+11)+boardOffset;
        }

        public void ApplyPreferences()
        {
            Application.targetFrameRate = 60;
            feedback.Apply(Prefs);
            ui.Theme=Book.themes[Profile.Theme];
            ui.Motion=Prefs.Motion>0;
            Board.ReducedMotion=!ui.Motion;
            Board.AnimationIntensity=Prefs.Motion*ui.Theme.particleIntensity;
            Color[] colors=ui.Theme.arrows;
            if (Prefs.bedtime)
            {
                colors=(Color[])colors.Clone();
                for (int i=0;i<colors.Length;i++) colors[i]=Color.Lerp(colors[i],Hex("E6AA94"),.34f)*new Color(.9f,.84f,.81f,1);
            }
            Board.SetPalette(colors);
            sky.Apply(ui.Theme,Prefs,Current==Page.Home);
        }

        public void ChangeSettings(bool redraw)
        {
            ApplyPreferences();
            settingsDelay=.35f;
            if (redraw) Draw(false);
        }

        internal void Pulse(TouchCue cue) => feedback.Pulse(cue);
        internal void PlaySignal(Signal signal) => feedback.Play(signal);

        void OnCue(BoardCue cue)
        {
            if (cue==BoardCue.Complete) return;
            feedback.Play(cue switch
            {
                BoardCue.Blocked => Signal.Blocked,
                BoardCue.Transform => Signal.Transform,
                BoardCue.Release => Signal.Release,
                _ => Signal.Selection
            });
        }

        /// <summary>
        /// Editor page gallery: shows any page using a throw-away profile (nothing is saved).
        /// Pages that need a run (Won, Pause, Unlock...) get a sample level, finished when the page is a result page.
        /// </summary>
        public void PreviewPage(Page page)
        {
            preview=true;
            loading++;
            history.Clear();
            bool needsRun=page==Page.Play||page==Page.Pause||page==Page.Restart||page==Page.Leave||page==Page.Won||page==Page.Unlock||page==Page.Lose;
            int number=page==Page.Unlock?10:12;
            Profile=new Observatory{introduced=true,next=number,infinite=4,stardust=120};
            Profile.dailyWins.Add(Today-1);
            ApplyPreferences();
            if (needsRun)
            {
                var level=LevelGenerator.Campaign(number,Book.campaignSeed);
                var state=new BoardState(level);
                Session=new PlaySession(Profile,Journey.Campaign,number,state,false);
                Board.SetBoard(state);
                if (page==Page.Lose) Session.Slot.hearts=0;
                if (page==Page.Won||page==Page.Unlock)
                    foreach (int id in level.solution) Session.Move(id);
            }
            else { Session=null; Board.SetBoard(null); }
            Current=page;
            Draw(false);
        }

        public void Home()
        {
            loading++;
            history.Clear();
            Session=null;
            Board.SetBoard(null);
            Board.color=Color.white;
            Current=Page.Home;
            ApplyPreferences();
            Draw();
            queue.Request(Journey.Campaign,Profile.next,Profile.endlessSeed);
        }

        public void Go(Page next)
        {
            if (next==Page.Collection) menus.OpenAtlas();
            if (Current!=next) history.Push(Current);
            Current=next;
            Draw();
        }

        public void Back()
        {
            if (Current==Page.Home) return;
            if (Current==Page.Loading || Current==Page.Problem || Current==Page.Won || Current==Page.Lose) { Home(); return; }
            if (Current==Page.Play) { Go(Page.Pause); return; }
            if (history.Count==0) { Home(); return; }
            Current=history.Pop();
            Draw();
        }

        public void Begin(Journey mode,int number)
        {
            if (!Profile.introduced && mode==Journey.Campaign)
            {
                Profile.introduced=true;
                Save();
                Go(Page.Welcome);
                return;
            }
            if (mode==Journey.Studio && Session!=null)
            {
                Open(new BoardState(Session.Board.Level),mode,number,false);
                return;
            }
            var saved=Profile.Slot(mode).Restore(number);
            if (saved!=null) { Open(saved,mode,number,true); return; }
            StartCoroutine(Generate(mode,number,++loading));
        }

        IEnumerator Generate(Journey mode,int number,int serial)
        {
            var task=queue.Request(mode,number,Profile.endlessSeed);
            if (!task.IsCompleted)
            {
                Current=Page.Loading;
                Draw(false);
                while (!task.IsCompleted && serial==loading) yield return null;
            }
            if (serial!=loading) yield break;
            if (task.IsFaulted || task.IsCanceled)
            {
                if (task.IsFaulted) Debug.LogException(task.Exception);
                queue.Dispose();
                Current=Page.Problem;
                Draw();
                yield break;
            }
            Open(new BoardState(task.Result),mode,number,false);
        }

        void Open(BoardState state,Journey mode,int number,bool restored)
        {
            history.Clear();
            Session=new PlaySession(Profile,mode,number,state,restored);
            Board.SetBoard(state);
            Current=Page.Play;
            Draw();
            if (fadeNext && ui.Motion) { Board.color=new Color(1,1,1,0); StartCoroutine(FadeBoard(0,1,.45f)); }
            else Board.color=Color.white;
            fadeNext=false;
            if (carryNote!=null) { hud.Note(carryNote); carryNote=null; }
            if (mode!=Journey.Studio && state.Turn==0 && PlaySession.Tip(state.Level,Session.UsesHearts,Profile.seenTips,out var tipId,out var tipTitle,out var tipBody))
            {
                Profile.seenTips.Add(tipId);
                hud.ShowTip(tipTitle,tipBody);
            }
            if (mode==Journey.Campaign && number==1 && state.Turn==0) Board.ShowHint(state.Hint());
            Save();
            if (Session.Lost) Go(Page.Lose); // a run saved at zero hearts reopens on the lose page
            if (mode==Journey.Campaign) queue.Request(mode,number+1,Profile.endlessSeed);
            else if (mode==Journey.Endless) queue.Request(mode,number+1,unchecked(Profile.endlessSeed*1664525+1013904223));
        }

        public bool CanAct => CanMove && !Session.Lost;
        bool CanMove => Current==Page.Play && Session!=null && !Board.IsAnimating && !Session.Board.IsComplete;
        // Arrows can be released while others are still flying; only undo/hint/restart wait for animations.
        bool CanRelease => Current==Page.Play && Session!=null && !Session.Board.IsComplete && !Session.Lost;
        public void TryRelease(int id)
        {
            if (!CanRelease || !Session.Board.IsActive(id)) return;
            var result=Session.Move(id);
            if (!result.Success)
            {
                if (Board.IsRecoiling) return;
                Board.PlayBlocked(id,result,AfterFlight);
                bool outOfHearts=Session.LoseHeart();
                Save();
                hud.Refresh();
                hud.Note(outOfHearts ? "No hearts left." : result.Reason);
                if (outOfHearts) StartCoroutine(ShowLose(Session));
                return;
            }
            Save();
            Board.PlayMove(result,Session.Board,AfterFlight);
        }

        IEnumerator ShowLose(PlaySession run)
        {
            // Let the blocked shake and any arrows still in flight finish before the page changes.
            while (Session==run && Board.IsAnimating) yield return null;
            if (ui.Motion) yield return new WaitForSecondsRealtime(.25f);
            if (Session==run && Current==Page.Play && run.Lost) Go(Page.Lose);
        }

        /// <summary>Lose page: pay stardust, get the hearts back, keep every move made so far.</summary>
        public void ContinueRun()
        {
            if (Session==null || !Session.Continue()) return;
            Pulse(TouchCue.Continue);
            Save();
            history.Clear();
            Board.SetBoard(Session.Board);
            Current=Page.Play;
            Draw();
        }

        // Endless has no win screen: the finished board fades out and the next random puzzle fades in at once.
        bool fadeNext;
        string carryNote;

        IEnumerator FadeBoard(float from,float to,float seconds)
        {
            for (float t=0;t<seconds;t+=Time.unscaledDeltaTime)
            {
                Board.color=new Color(1,1,1,Mathf.Lerp(from,to,Mathf.SmoothStep(0,1,t/seconds)));
                yield return null;
            }
            Board.color=new Color(1,1,1,to);
        }

        IEnumerator EndlessAdvance(PlaySession run)
        {
            int pay=Profile.lastReward!=null ? Profile.lastReward.total : 0;
            if (ui.Motion)
            {
                yield return new WaitForSecondsRealtime(.15f);
                yield return FadeBoard(1,0,.3f);
            }
            while (Session==run && Current!=Page.Play) yield return null;
            if (Session!=run) { Board.color=Color.white; yield break; }
            fadeNext=true;
            carryNote=pay>0 ? "+"+pay+" stardust" : null;
            Begin(Journey.Endless,Profile.infinite);
        }

        /// <summary>
        /// Lose page "retry". Campaign levels restart the same board. Endless starts a brand-new random puzzle at the same
        /// point of the run, so a loss never replays a board the player already memorised.
        /// </summary>
        public void RetryAfterLoss()
        {
            if (Session==null) return;
            if (Session.Mode!=Journey.Endless) { Restart(); return; }
            Pulse(TouchCue.Restart);
            Profile.endlessSeed=Guid.NewGuid().GetHashCode();
            Profile.endless.layout="";
            Profile.endless.moves.Clear();
            queue.Dispose();
            Save();
            fadeNext=true;
            Begin(Journey.Endless,Profile.infinite);
        }

        void AfterFlight()
        {
            hud.Advance();
            // Wait for the last flying arrow before finishing the level.
            if (!Session.Board.IsComplete || Board.IsAnimating) return;
            StartCoroutine(Finish(Session));
        }

        IEnumerator Finish(PlaySession run)
        {
            if (ui.Motion) yield return new WaitForSecondsRealtime(.18f);
            while (Session==run && Current!=Page.Play) yield return null;
            if (Session!=run) yield break;
            feedback.Play(Signal.Complete);
            if (run.Mode==Journey.Endless) { yield return EndlessAdvance(run); yield break; }
            history.Clear();
            Current=Page.Won;
            ApplyPreferences();
            Draw();
            if (Session.Mode==Journey.Campaign && Session.Number%5==0 && Session.Number<SkyBook.Chapters*5)
            {
                Go(Page.Unlock);
                StartCoroutine(UnlockSound());
            }
        }

        IEnumerator UnlockSound()
        {
            yield return new WaitForSecondsRealtime(.65f);
            if (Current==Page.Unlock) feedback.Play(Signal.Unlock);
        }

        public void Undo()
        {
            if (!CanMove || Session.Board.Turn==0) return;
            if (Profile.stardust<Session.UndoCost)
            {
                hud.Note("Undo costs "+Session.UndoCost+" stardust. You have "+Profile.stardust+".");
                return;
            }
            if (!Session.Undo()) return;
            Pulse(TouchCue.Undo);
            Board.SetBoard(Session.Board);
            hud.Advance();
            Save();
        }

        /// <summary>
        /// Checked before the price popup opens, so nobody is asked to pay for a hint that cannot be given.
        /// A new hint never repeats an arrow that is already glowing; with nothing else to offer it points back at the glow.
        /// </summary>
        public bool HintPossible()
        {
            if (!CanMove) return false;
            var glowing=Board.GlowingHints();
            if (Session.Board.Hint(glowing)!=0) return true;
            Pulse(TouchCue.Blocked);
            hud.Note(glowing.Count switch
            {
                0 => "No arrow can move yet. Try undoing a move.",
                1 => "Tap the glowing arrow to release it.",
                _ => "Tap one of the glowing arrows to release it."
            });
            return false;
        }

        public void Hint()
        {
            if (!CanMove) return;
            if (Profile.stardust<Session.HintCost)
            {
                hud.Note("A hint costs "+Session.HintCost+" stardust. You have "+Profile.stardust+".");
                return;
            }
            var glowing=Board.GlowingHints();
            int id=Session.Hint(glowing);
            if (id==0)
            {
                hud.Note(glowing.Count>0 ? "Tap the glowing arrow to release it." : "No arrow can move yet. Try undoing a move.");
                return;
            }
            feedback.Play(Signal.Hint);
            Board.ShowHint(id);
            hud.Refresh();
            hud.Note(glowing.Count>0 ? "Another arrow is glowing now. Tap any glowing arrow." : "Tap the glowing arrow to release it.");
            Save();
        }

        public void Restart()
        {
            if (Session==null || Session.Board.IsComplete) return;
            Session.Restart();
            Pulse(TouchCue.Restart);
            Board.SetBoard(Session.Board);
            Current=Page.Play;
            history.Clear();
            Draw();
            Save();
        }

        public void ExitLevel()
        {
            if (Session.Board.Turn==0 && !Board.IsAnimating) Home();
            else Go(Page.Leave);
        }

        public void Draw(bool transition=true)
        {
            if (entering!=null) StopCoroutine(entering);
            if (stage) stage.CloseDialogs();
            if (screen) screen.Hide();
            else if (surface) { surface.gameObject.SetActive(false); Destroy(surface.gameObject); }
            bool playing=Current==Page.Play;
            Board.Paused=!playing;
            Board.InputEnabled=playing;
            Board.gameObject.SetActive(playing);
            ui.Theme=Book.themes[Current==Page.ThemePreview ? menus.PreviewIndex : Profile.Theme];
            sky.Apply(ui.Theme,Prefs,Current==Page.Home || Current==Page.ThemePreview);
            screen=stage ? stage.screens[(int)Current] : null;
            if (screen)
            {
                screen.Begin(ui.Height);
                ui.Root=surface=screen.Root;
                if (surface.TryGetComponent<CanvasGroup>(out var group)) group.alpha=screen.Opacity;
            }
            else ui.Root=surface=Node(Current+" panel",safe,0,ui.Height/2,390,ui.Height);
            if (playing) hud.Draw(); else menus.Draw(Current);
            if (unsaved) ui.Label("Progress could not be saved on this device.",ui.Height-13,12,Gold);
            if (screen) screen.Finish();
            if (transition && ui.Motion) entering=StartCoroutine(Enter(surface));
        }

        IEnumerator Enter(RectTransform target)
        {
            var group=Ensure<CanvasGroup>(target.gameObject);
            var start=target.anchoredPosition;
            float opacity=group.alpha;
            for(float time=0;time<.19f;time+=Time.unscaledDeltaTime)
            {
                float t=1-Mathf.Pow(1-time/.19f,3);
                group.alpha=opacity*t;
                target.anchoredPosition=start+Vector2.down*(9*(1-t)*Prefs.Motion);
                yield return null;
            }
            group.alpha=opacity;
            target.anchoredPosition=start;
            entering=null;
        }

        void Update()
        {
            if (!safe) return;
            if (resolution.x!=Screen.width || resolution.y!=Screen.height || lastArea!=Screen.safeArea)
            {
                Layout(Screen.safeArea);
                Draw(false);
            }
            if (Current==Page.Home)
            {

                if (Time.frameCount%120==0 && day!=Today) { day=Today; Draw(false); }
            }
            if (Current==Page.Play) hud.Tick();
            if (Keyboard.current?.escapeKey.wasPressedThisFrame==true) Back();
            if (settingsDelay>0 && (settingsDelay-=Time.unscaledDeltaTime)<=0) Save();
        }

        void Save()
        {
            if (!preview && Profile!=null) unsaved=!store.Save(Profile);
        }

        public void Suspend()
        {
            if (Current==Page.Play && Session!=null) Go(Page.Pause);
            Save();
        }

        void OnApplicationPause(bool paused) { if (paused) Suspend(); }
        void OnApplicationFocus(bool focused) { if (!focused) Suspend(); }
        void OnApplicationQuit() => Save();

        void OnDestroy()
        {
            queue?.Dispose();
            ui?.Dispose();
            if (canvas && !stage) Destroy(canvas.gameObject);
            if (events) Destroy(events);
        }
    }
}
