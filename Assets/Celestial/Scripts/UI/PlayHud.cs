using UnityEngine;
using UnityEngine.UI;
using static Celestial.Panels;

namespace Celestial
{
    public sealed class PlayHud
    {
        readonly CelestialApp app;
        readonly Panels ui;
        Text note, count;
        SoftButton undo, hint;
        Text wallet;
        Glyph[] hearts;
        Image fill;
        float shown, target;
        PlaySession Run => app.Session;

        public PlayHud(CelestialApp app,Panels ui) { this.app=app; this.ui=ui; }

        public void Draw()
        {
            ui.Round(Mark.Home,-151,41,app.ExitLevel);
            ui.Round(Mark.Pause,151,41,()=>app.Go(Page.Pause));
            ui.Label(ui.Theme.title.ToUpperInvariant(),25,11,ui.Accent,0,210,20);
            ui.Label(Run.Name,51,22,ui.Ink,0,225,36,bold:true);
            ui.Box(ui.Root,0,91,340,36,Fade(ui.Theme.zenith,.73f),18);
            ui.Box(ui.Root,-22,91,100,5,Fade(ui.Ink,.17f));
            fill=ui.Box(ui.Root,-72,91,1,5,ui.Accent,2.5f);
            fill.rectTransform.pivot=new Vector2(0,.5f);
            count=ui.Label("",91,12,ui.Ink,59,56,22);
            hearts=new Glyph[Economy.MaxHearts];
            for (int i=0;i<hearts.Length;i++) hearts[i]=ui.Icon(Mark.Heart,ui.Root,-142+i*19,91,15,Gold);
            if (!Run.UsesHearts) ui.Label(Run.Mode==Journey.Studio?"Preview":"Tutorial",91,12,ui.Accent,-123,84,22,key:"Mode");
            ui.Art("Star",99,91,23).color=Gold;
            wallet=ui.Label("",91,13,Gold,136,57,22,anchor:TextAnchor.MiddleLeft,bold:true);
            wallet.resizeTextForBestFit=true;
            wallet.resizeTextMinSize=9;
            wallet.resizeTextMaxSize=13;
            ui.Box(ui.Root,0,ui.Height-55,340,80,Fade(ui.Theme.zenith,.84f),26);
            for (int side=-1;side<=1;side+=2) ui.Box(ui.Root,side*56,ui.Height-55,1,32,Fade(ui.Ink,.16f),0);
            note=ui.Label("",ui.Height-123,14,ui.Ink,0,345,52);
            var shadow=Ensure<Shadow>(note.gameObject);
            shadow.effectColor=Fade(Navy,.94f);
            shadow.effectDistance=new Vector2(0,-1);
            undo=ui.Dock(Mark.Undo,"Undo",-112,ui.Height-54,()=>Ask(Dialog.Undo,"Undo last move?","Take back",Run.UndoCost,app.Undo,Run.Board.Turn>0));
            hint=ui.Dock(Mark.Hint,"Hint",0,ui.Height-54,()=>{ if (app.HintPossible()) Ask(Dialog.Hint,"Use a hint?","Show hint",Run.HintCost,app.Hint,true); });
            ui.Dock(Mark.Reset,"Restart",112,ui.Height-54,()=>{if (!app.Board.IsAnimating && !Run.Board.IsComplete) app.Go(Page.Restart);});
            Advance();
            shown=target;
            Tick();
        }

        public void Note(string message) => note.text=message;

        public void Advance()
        {
            int total=Run.Board.Level.arrows.Count;
            int done=total-Run.Board.RemainingCount;
            target=(float)done/total;
            count.text=done+" / "+total;
            undo.interactable=Run.Board.Turn>0;
            Refresh();
            var group=undo.GetComponent<CanvasGroup>();
            if (!group) group=undo.gameObject.AddComponent<CanvasGroup>();
            group.alpha=undo.interactable ? 1 : .4f;
            string guide=PlaySession.Guide(Run.Board.Level);
            if (Run.Mode==Journey.Campaign && Run.Number==1)
                guide=Run.Board.RemainingCount==1 ? "Send the last arrow into the sky." :
                    Run.Board.IsActive(2) ? "Tap the upward arrow to free the path." :
                    "Now the arrow pointing right can leave.";
            Note(guide);
        }

        /// <summary>Updates the stardust balance and the price shown under Undo and Hint.</summary>
        public void Refresh()
        {
            wallet.text=Run.Stardust.ToString();
            for (int i=0;i<hearts.Length;i++)
            {
                hearts[i].gameObject.SetActive(Run.UsesHearts);
                hearts[i].color=i<Run.Hearts ? Gold : Fade(ui.Ink,.22f);
            }
        }

        // Asks before spending stardust. Free actions (tutorial levels) run immediately.
        RectTransform Open(Dialog dialog)
        {
            return app.Stage ? app.Stage.OpenDialog(dialog,ui.Height) :
                Panels.Node(dialog==Dialog.Tutorial?"Tip":"Popup",ui.Root,0,ui.Height/2,390,ui.Height);
        }

        void Dismiss(RectTransform popup)
        {
            if (app.Stage) app.Stage.CloseDialogs();
            else Object.Destroy(popup.gameObject);
        }

        void Ask(Dialog dialog,string title,string confirm,int cost,System.Action act,bool available)
        {
            if (!available || !app.CanAct) return;
            if (cost<=0) { act(); return; }
            int have=Run.Stardust;
            bool canPay=have>=cost;
            if (!canPay) app.Pulse(TouchCue.Blocked);
            var parent=ui.Root;
            var popup=Open(canPay ? dialog : Dialog.InsufficientFunds);
            ui.Root=popup;
            var dim=ui.Box(popup,0,ui.Height/2,2400,ui.Height*3,Fade(Navy,.72f),0);
            dim.raycastTarget=true; // swallows taps so the board underneath can't be touched
            float y=ui.Height*.43f;
            // Stacked, centred rows: title, big price, unit, balance line, buttons. Nothing shares a row, so nothing overlaps.
            float cardTop=y-112, cardBottom=canPay?y+164:y+128;
            ui.Box(popup,0,(cardTop+cardBottom)/2,306,cardBottom-cardTop,Panel,26);
            ui.Label(title,y-84,20,ui.Ink,0,280,30,bold:true);
            ui.Label(cost.ToString(),y-36,40,Gold,0,280,52,bold:true);
            ui.Label("stardust",y-2,13,Muted,0,280,20);
            ui.Label(canPay ? "Balance  "+have+"  →  "+(have-cost) : "You have "+have+"  ·  need "+(cost-have)+" more",
                y+26,13,canPay?ui.Ink:Gold,0,280,22);
            void Close() => Dismiss(popup);
            if (canPay)
            {
                ui.Choice(confirm,y+72,()=>{Close();act();},true,254);
                ui.Choice("Cancel",y+132,Close,false,254);
            }
            else ui.Choice("Close",y+82,Close,false,254);
            if (app.Stage) popup.GetComponent<ScreenLayout>().Finish();
            ui.Root=parent;
        }

        // Small one-time card introducing a new mechanic. The persistent hint under the board stays as is.
        public void ShowTip(string title,string body)
        {
            var parent=ui.Root;
            var popup=Open(Dialog.Tutorial);
            ui.Root=popup;
            var dim=ui.Box(popup,0,ui.Height/2,2400,ui.Height*3,Fade(Navy,.6f),0);
            dim.raycastTarget=true;
            float y=ui.Height*.42f;
            ui.Box(popup,0,y,306,184,Panel,26);
            ui.Label("NEW",y-72,11,Gold,0,280,16,bold:true);
            ui.Label(title,y-48,20,ui.Ink,0,280,30,bold:true);
            ui.Label(body,y-6,13,Muted,0,260,56);
            var ok=ui.Button("Got it",0,y+64,116,36,()=>Dismiss(popup),ui.Accent,18);
            ui.Label("Got it",18,14,Navy,0,100,24,ok.transform,bold:true);
            if (app.Stage) popup.GetComponent<ScreenLayout>().Finish();
            ui.Root=parent;
        }

        public void Tick()
        {
            shown=ui.Motion ? Mathf.MoveTowards(shown,target,Time.unscaledDeltaTime*2) : target;
            fill.enabled=shown>0;
            fill.rectTransform.sizeDelta=new Vector2(100*shown,5);
        }
    }
}
