using System;
using UnityEngine;
using UnityEngine.UI;
using static Celestial.Panels;

namespace Celestial
{
    public sealed partial class MenuPages
    {
        readonly CelestialApp app;
        readonly Panels ui;
        int firstLevel=1, help;
        public int PreviewIndex { get; private set; }
        float H => ui.Height;
        Observatory Data => app.Profile;
        Preferences Prefs => app.Prefs;
        PlaySession Run => app.Session;
        void Go(Page page) => app.Go(page);
        void Back() => app.Back();
        void Begin() => app.Begin(Journey.Campaign,Data.next);

        public MenuPages(CelestialApp app,Panels ui) { this.app=app; this.ui=ui; }

        public void Draw(Page page)
        {

            switch(page)
            {
                case Page.Home: Home(); break;
                case Page.Welcome: Welcome(); break;
                case Page.Play: break;
                case Page.Pause: Pause(); break;
                case Page.Restart: Confirm(true); break;
                case Page.Leave: Confirm(false); break;
                case Page.Won: Won(); break;
                case Page.Unlock: Unlock(); break;
                case Page.Lose: Lose(); break;
                case Page.Levels: Levels(); break;
                case Page.Collection: Collection(); break;
                case Page.StarDetail: StarDetail(); break;
                case Page.Sources: Sources(); break;
                case Page.Themes: Themes(); break;
                case Page.ThemePreview: PreviewTheme(); break;
                case Page.Stats: Stats(); break;
                case Page.Settings: Settings(); break;
                case Page.Audio: Audio(); break;
                case Page.Help: Help(); break;
                case Page.Info: Info(); break;
                case Page.Loading:
                    ui.Art("Star",0,H*.47f,72);
                    ui.Label("Mapping the stars…",H*.55f,17,ui.Ink);
                    ui.Choice("Return home",H*.74f,app.Home);
                    break;
                case Page.Problem:
                    ui.Label("This sky could not be opened.",H*.44f,18,ui.Ink);
                    ui.Choice("Return home",H*.58f,app.Home,true);
                    break;
            }
        }

        void Title(string title,float y) => ui.Label(title,y,26,ui.Ink,0,358,44,bold:true);
        void Caption(string caption,float y) => ui.Label(caption,y,12,ui.Accent);
        void Body(string text,float y,float h=80) => ui.Label(text,y,16,Muted,0,314,h);

        void Home()
        {
            float barY=36, wordY=Mathf.Max(99,H*.14f);
            var moon=ui.Round(Mark.Moon,-151,barY,()=>{Prefs.bedtime=!Prefs.bedtime;app.ChangeSettings(true);app.Pulse(TouchCue.Switch);});
            if (Prefs.bedtime)
            {
                moon.targetGraphic.color=Gold;
                moon.GetComponentInChildren<Glyph>().color=Navy;
            }
            ui.Round(Mark.Settings,151,barY,()=>Go(Page.Settings));
            var balance=ui.Button("Stardust",0,barY,128,46,()=>Go(Page.Stats));
            string value=Data.stardust.ToString("N0");
            float width=Mathf.Max(78,50+value.Length*9);
            ui.Box(balance.transform,0,23,width,32,Fade(Gold,.22f),16);
            ui.Box(balance.transform,0,23,width-2,30,Fade(ui.Theme.zenith,.94f),15);
            ui.Art("Star",-(width-38)*.5f,23,29,balance.transform).color=Gold;
            ui.Label(value,23,14,Gold,11,width-29,23,balance.transform,bold:true);

            ui.Art("Wordmark",0,wordY,292);
            float playY=H*.591f;
            float globeY=(wordY+playY)*.5f-11;
            float size=Mathf.Min(365,(playY-wordY-113)*1.72f);
            PlanetView.Create(ui.Root,0,globeY,size,ui.Theme,Prefs.Motion);
            ui.Art("Star",-.326f*size,globeY-.156f*size,24).color=Gold;
            ui.Art("Star",.342f*size,globeY+.158f*size,31).color=ui.Accent;
            ui.Art("Star",.272f*size,globeY-.239f*size,15);
            var chapter=ui.Button("Chapter",0,playY-66,236,46,()=>Go(Page.Collection));
            ui.Label(app.Book.themes[Data.Chapter].title.ToUpperInvariant(),23,12,ui.Ink,-61,114,24,chapter.transform,TextAnchor.MiddleRight,true);
            ui.Box(chapter.transform,9,23,1,13,Fade(ui.Ink,.34f),0);
            for(int k=0;k<5;k++)
            {
                bool lit=k<Data.Stars%5;
                ui.Icon(lit?Mark.Spark:Mark.Star,chapter.transform,29+k*18,23,15,lit?Gold:Fade(ui.Ink,.66f));
            }
            ui.Box(ui.Root,0,playY+4,308,60,Fade(ui.Theme.zenith,.8f),30);
            var play=ui.Button("Play",0,playY,308,62,Begin,ui.Accent,31);
            Ensure<ButtonLight>(play.gameObject);
            string action=string.IsNullOrEmpty(Data.campaign.layout)?"Play":"Continue";
            ui.Icon(Mark.Play,play.transform,-119,31,20,Navy);
            ui.Label(action+"   ·   Level "+Data.next,31,18,Navy,5,235,38,play.transform,bold:true);

            bool done=Data.dailyWins.Contains(app.Today);
            Mode(done?Mark.Check:Mark.Calendar,done?"Replay daily":"Daily puzzle",-80,playY+70,()=>app.Begin(Journey.Daily,app.Today));
            Mode(Mark.Infinite,"Endless",80,playY+70,()=>app.Begin(Journey.Endless,Data.infinite));
            float dockY=Mathf.Max(playY+151,H*.793f);
            ui.Box(ui.Root,0,dockY,340,81,Fade(ui.Theme.zenith,.79f),26);
            for(int side=-1;side<=1;side+=2) ui.Box(ui.Root,side*55,dockY,1,32,Fade(ui.Ink,.16f),0);
            ui.Dock(Mark.Grid,"Levels",-110,dockY,()=>{firstLevel=(Data.next-1)/20*20+1;Go(Page.Levels);});
            ui.Dock(Mark.Sky,"Star atlas",0,dockY,()=>Go(Page.Collection));
            ui.Dock(Mark.Palette,"Themes",110,dockY,()=>Go(Page.Themes));
        }

        void Mode(Mark mark,string title,float x,float y,Action act)
        {
            var b=ui.Button(title,x,y,148,52,act,Fade(ui.Accent,.31f),24,key:x<0?"Daily":"Endless");
            ui.Box(b.transform,0,26,146,50,Color.Lerp(ui.Theme.zenith,ui.Theme.horizon,.26f),23);
            ui.Icon(mark,b.transform,-49,26,19,ui.Accent);
            ui.Label(title,26,14,ui.Ink,13,108,29,b.transform);
        }

        void Welcome()
        {
            ui.Round(Mark.Back,-151,40,Back);
            PlanetView.Create(ui.Root,0,H*.256f,258,ui.Theme,Prefs.Motion);
            Title("Set the stars free",H*.458f);
            Body("Tap an arrow with a clear path. Its tail will follow it out into the night.",H*.566f);
            Body("There’s no timer. You can undo a move or ask for a hint at any time.",H*.69f);
            ui.Choice("Start level 1",H*.846f,Begin,true);
        }

        void Pause()
        {
            Caption(Run.Name.ToUpperInvariant(),H*.13f);
            Title("Paused",H*.21f);
            float y=H*.34f;
            ui.Choice("Resume",y,Back,true);
            if (!Run.Board.IsComplete) ui.Choice("Restart",y+64,()=>Go(Page.Restart));
            ui.Choice("How to play",y+128,()=>{help=0;Go(Page.Help);});
            ui.Choice("Settings",y+192,()=>Go(Page.Settings));
            ui.Choice("Return home",y+256,app.ExitLevel);
        }

        void Confirm(bool restart)
        {
            ui.Icon(restart?Mark.Reset:Mark.Home,ui.Root,0,H*.235f,48,ui.Accent);
            Title(restart?"Restart puzzle?":"Return home?",H*.37f);
            Body(restart?"All arrows will return to their starting positions.":Run.Board.IsComplete?
                "Your completed puzzle has been recorded.":"Your moves are saved. You can pick up here when you return.",H*.49f);
            ui.Choice(restart?"Restart":"Return home",H*.637f,restart?app.Restart:app.Home,true);
            ui.Choice("Keep playing",H*.637f+65,()=>{Back(); if (app.Current==Page.Pause) Back();});
        }

        void Chart(int index,int earned,float y,float w=294)
        {
            var stars=Ensure<StarChart>(Node("Constellation",ui.Root,0,y,w,w*.5f).gameObject);
            stars.Show(index,earned,ui.Motion,Gold);
        }

        void Won()
        {
            bool campaign=Run.Mode==Journey.Campaign;
            int star=campaign?Run.Number-1:Mathf.Max(0,Data.Stars-1);
            // Top to bottom: heading, constellation, run summary, reward card, buttons. Each block gets its own band.
            Caption(Run.Mode==Journey.Daily?"DAILY CHALLENGE":Run.Name.ToUpperInvariant(),H*.075f);
            Title(Run.Mode==Journey.Daily?"Daily complete":"Sky cleared",H*.135f);
            Chart(star/5,campaign?star%5+1:5,H*.295f,250);
            ui.Label(campaign?StarChart.Title(star/5):"A quiet moment",H*.43f,19,ui.Ink);
            if (campaign) ui.Label((star%5+1)+" of 5 stars",H*.468f,14,Gold,key:"Progress");
            ui.Label(Run.Board.Turn+" moves   ·   "+Run.Slot.hints+" hints   ·   "+Run.Slot.undos+" undos",H*.52f,13,Muted,0,330,22);
            var reward=Run.LastReward;
            if (reward!=null && reward.total>0)
            {
                float cardY=H*.625f;
                ui.Box(ui.Root,0,cardY,286,84,Fade(Panel,.92f),22);
                ui.Label("+"+reward.total+" stardust",cardY-14,22,Gold,0,270,32,bold:true);
                string detail=reward.repeat ? "Replay reward" :
                    "Puzzle +"+(reward.basePay+reward.arrowPay+reward.difficultyPay)+(reward.flawless>0 ? "   ·   Flawless +"+reward.flawless : "");
                ui.Label(detail,cardY+14,12,Muted,0,270,20);
                ui.Label("Balance "+Run.Stardust,cardY+32,12,ui.Ink,0,270,20);
            }
            string next=Run.Mode switch
            {
                Journey.Daily => "Campaign",
                Journey.Endless => "Next puzzle",
                Journey.Studio => "Replay preview",
                Journey.Replay => "Replay level",
                _ => "Next level"
            };
            ui.Choice(next,H*.79f,()=>{
                if (Run.Mode==Journey.Studio || Run.Mode==Journey.Replay) app.Begin(Run.Mode,Run.Number);
                else Begin();
            },true,key:"Next run");
            ui.Choice("Home",H*.79f+64,app.Home);
        }

        void Lose()
        {
            int cost=Run.ContinueCost;
            bool canPay=Data.stardust>=cost;
            Caption(Run.Name.ToUpperInvariant(),H*.075f);
            for (int i=0;i<Economy.MaxHearts;i++) ui.Icon(Mark.Heart,ui.Root,(i-1)*46,H*.15f,34,Fade(ui.Ink,.22f));
            Title("Out of hearts",H*.235f);
            Body("Your progress is saved. Pick up where you stopped, or begin again.",H*.31f,52);
            var go=ui.Choice("Continue with "+Economy.MaxHearts+" hearts  ·  "+cost,H*.43f,app.ContinueRun,true,key:"Revive");
            go.interactable=canPay;
            if (!canPay) Ensure<CanvasGroup>(go.gameObject).alpha=.45f;
            else if (go.TryGetComponent<CanvasGroup>(out var group)) group.alpha=1;
            ui.Label(canPay ? "You have "+Data.stardust+" stardust" : "Need "+(cost-Data.stardust)+" more stardust  ·  you have "+Data.stardust,
                H*.43f+46,12,canPay?Muted:Gold,0,320,20);
            ui.Choice(Run.Mode==Journey.Endless?"Retry with a new puzzle":"Retry from the beginning",H*.58f,app.RetryAfterLoss,key:"Retry");
            ui.Choice("Home",H*.58f+64,app.Home);
            ui.Label("No stardust is earned for a lost run.",H*.58f+64+50,12,Muted,0,320,20);
        }

        void Unlock()
        {
            int i=Run.Number/5;
            Caption("NEW THEME",H*.14f);
            Title(app.Book.themes[i].title,H*.23f);
            Chart(i-1,5,H*.407f);
            Body(StarChart.Title(i-1)+" is complete. Explore its star pattern in your atlas.",H*.61f);
            ui.Choice("Use this theme",H*.75f,()=>{Prefs.theme=i;app.ChangeSettings(false);Back();},true);
            ui.Choice("Continue",H*.75f+65,Back);
        }
    }
}
