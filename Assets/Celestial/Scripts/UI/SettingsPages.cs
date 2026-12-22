using System;
using UnityEngine;
using UnityEngine.UI;
using static Celestial.Panels;

namespace Celestial
{
    public sealed partial class MenuPages
    {
        // Settings screens sit in the band under the header. This puts a block of the given height inside that band,
        // slightly above centre, so nothing hugs the header or the bottom edge on any screen height.
        float BlockTop(float contentHeight)
        {
            const float top=92, bottom=28;
            return top+Mathf.Max(8,(H-top-bottom-contentHeight)*.42f);
        }

        void Settings()
        {
            ui.Header("Settings",Back);
            const float row=62, toggleH=52, gap=16;
            float y=BlockTop(toggleH+gap+row*6);
            Toggle("Bedtime mode",y+toggleH/2,Prefs.bedtime,v=>Prefs.bedtime=v);
            y+=toggleH+gap;
            void Link(int i, Mark mark,string name,Page page)
            {
                var b=ui.Button(name,0,y+row*(i+.5f),336,row-8,()=>Go(page),Fade(Panel,.84f),17);
                float mid=(row-8)*.5f;
                ui.Icon(mark,b.transform,-137,mid,20,ui.Accent);
                ui.Label(name,mid,16,ui.Ink,8,232,32,b.transform,TextAnchor.MiddleLeft);
                ui.Icon(Mark.Next,b.transform,140,mid,16,Muted);
            }
            Link(0,Mark.Palette,"Themes",Page.Themes);
            Link(1,Mark.Settings,"Sound",Page.Audio);
            Link(2,Mark.Chart,"Statistics",Page.Stats);
            Link(3,Mark.Help,"How to play",Page.Help);
            Link(4,Mark.Lock,"Privacy policy",Page.Info);
            Link(5,Mark.Sky,"Star atlas",Page.Collection);
        }

        // Flips in place instead of rebuilding the page, so the row never flickers or jumps when tapped.
        // Pass redraw:true only when the change recolours the whole screen (bedtime mode).
        void Toggle(string name,float y,bool on,Action<bool> change,bool redraw=true)
        {
            bool state=on;
            Image track=null, knob=null;
            var b=ui.Button(name,0,y,336,52,()=>
            {
                state=!state;
                change(state);
                app.ChangeSettings(redraw);
                app.Pulse(TouchCue.Switch);
                if (redraw) return;
                if (ui.Motion) app.StartCoroutine(Slide(track,knob,state));
                else SetSwitch(track,knob,state,1);
            });
            // The row itself stays perfectly still: no press-shrink, no tint. Only the knob moves.
            b.motion=false;
            b.transition=Selectable.Transition.None;
            ui.Label(name,26,16,ui.Ink,-35,242,34,b.transform,TextAnchor.MiddleLeft);
            track=ui.Box(b.transform,130,26,49,28,on?ui.Accent:Hex("525374"),14);
            knob=ui.Box(b.transform,130+(on?10:-10),26,21,21,on?Navy:ui.Ink);
        }

        void SetSwitch(Image track,Image knob,bool on,float t)
        {
            // t=0 is the previous state, t=1 the new one.
            float from=on?-10:10, to=on?10:-10;
            var p=knob.rectTransform.anchoredPosition;
            p.x=130+Mathf.Lerp(from,to,t);
            knob.rectTransform.anchoredPosition=p;
            track.color=Color.Lerp(on?Hex("525374"):ui.Accent,on?ui.Accent:Hex("525374"),t);
            knob.color=Color.Lerp(on?ui.Ink:Navy,on?Navy:ui.Ink,t);
        }

        System.Collections.IEnumerator Slide(Image track,Image knob,bool on)
        {
            for (float t=0;t<.14f;t+=Time.unscaledDeltaTime)
            {
                if (!track || !knob || !track.gameObject.activeInHierarchy) yield break; // page was closed mid-slide
                SetSwitch(track,knob,on,Mathf.SmoothStep(0,1,t/.14f));
                yield return null;
            }
            if (track && knob) SetSwitch(track,knob,on,1);
        }

        // Volume slider: large touch area, round knob that grows while held, 5% steps, and a short preview on release.
        void Range(string title,float y,float value,Action<float> change,Signal? preview=null)
        {
            var rect=Node(title,ui.Root,0,y,310,70);
            ui.Label(title,13,15,ui.Ink,-45,220,26,rect,TextAnchor.MiddleLeft);
            var label=ui.Label(Mathf.RoundToInt(100*value)+"%",13,14,ui.Accent,120,70,24,rect,TextAnchor.MiddleRight);
            var track=ui.Box(rect,0,46,310,48,Color.clear);
            track.raycastTarget=true;
            ui.Box(track.transform,0,24,296,8,Hex("4C4C70"),4);
            var area=Node("Rail",track.transform,0,24,284,8);
            var fill=ui.Box(area,0,0,0,8,ui.Accent,4);
            Stretch(fill.rectTransform);
            var knob=ui.Box(area,0,0,26,26,ui.Ink,13);
            knob.rectTransform.anchoredPosition=Vector2.zero;
            knob.rectTransform.sizeDelta=new Vector2(26,26);
            var slider=Ensure<Slider>(track.gameObject);
            slider.onValueChanged.RemoveAllListeners();
            slider.navigation=new Navigation{mode=Navigation.Mode.None};
            slider.targetGraphic=knob;
            slider.fillRect=fill.rectTransform;
            slider.handleRect=knob.rectTransform;
            slider.SetValueWithoutNotify(value);
            if (!Application.isPlaying) return;
            slider.onValueChanged.AddListener(v=>{
                v=Mathf.Round(v*20)/20f; // 5% steps; 0 and 100 are always reachable
                change(v);
                label.text=Mathf.RoundToInt(v*100)+"%";
                app.ChangeSettings(false);
            });
            var trigger=Ensure<UnityEngine.EventSystems.EventTrigger>(track.gameObject);
            trigger.triggers.Clear();
            void On(UnityEngine.EventSystems.EventTriggerType type,Action action)
            {
                var entry=new UnityEngine.EventSystems.EventTrigger.Entry{eventID=type};
                entry.callback.AddListener(_=>action());
                trigger.triggers.Add(entry);
            }
            On(UnityEngine.EventSystems.EventTriggerType.PointerDown,()=>{knob.rectTransform.localScale=Vector3.one*1.25f;label.color=ui.Ink;});
            On(UnityEngine.EventSystems.EventTriggerType.PointerUp,()=>
            {
                knob.rectTransform.localScale=Vector3.one;
                label.color=ui.Accent;
                if (preview.HasValue) app.PlaySignal(preview.Value);
            });
        }

        void Audio()
        {
            ui.Header("Sound",Back);
            // Only what a player actually adjusts: music and effects volume, and vibration.
            // A volume at zero is how you mute; the old master switch, ambience and haptics detail are gone.
            if (!Prefs.sound) { Prefs.sound=true; app.ChangeSettings(false); } // older saves may still have the master switch off
            const float rangePitch=84, gap=10, toggleH=52;
            float y=BlockTop(rangePitch*2+gap+toggleH);
            Range("Music",y+35,Prefs.music,v=>Prefs.music=v);
            Range("Sound effects",y+rangePitch+35,Prefs.effects,v=>Prefs.effects=v,Signal.Release);
            Toggle("Vibration",y+rangePitch*2+gap+toggleH/2,Prefs.vibration,v=>{Prefs.vibration=v;Prefs.haptics=v;},false);
        }

        void Help()
        {
            ui.Header("How to play",Back);
            string[] names={"Find a path","Linked stars","Changing paths","Moving stars"};
            string[] rules={
                "Tap any part of an arrow. Its head travels straight and the rest follows.\n\nA clear arrow flies away. If it bumps into something, try releasing the arrow in its way first.\n\nUse Hint for a safe move or Undo to take a move back.",
                "Matching rings mark twins. Both paths must be open for them to leave together.\n\nRelease an arrow marked with a key to open a lock.\n\nStars with dots make a chain. Start with one dot and follow the sequence.",
                "A curved marker turns an arrow by a quarter turn. A gravity circle sends it in the direction shown.\n\nDouble rings are portals. Follow the dotted line to see where an arrow will reappear.\n\nA star inside a circle stays put and blocks the way.",
                "A little orbiting moon changes position after each successful move. Undo also restores its position.\n\nA split star disappears when its linked arrow escapes. Tap a blocked arrow to see what is in its way.\n\nIf you get stuck, undo a move and try a hint."};
            ui.Icon(new[]{Mark.Hint,Mark.Infinite,Mark.Reset,Mark.Palette}[help],ui.Root,0,H*.209f,39,ui.Accent);
            Title(names[help],H*.304f);
            Body(rules[help],H*.572f,H*.46f);
            Pager((help+1)+"  /  4",help>0,help<3,d=>{help+=d;app.Draw();});
        }

        // Short, plain-language privacy policy that fits on a single screen. Edit the text here.
        static readonly string[][] Policy =
        {
            new[]{"Stays on your device","Progress, stardust, hearts and settings are saved only on this device."},
            new[]{"Nothing is collected","No accounts, personal details, location, camera or microphone. No analytics, ads or trackers."},
            new[]{"Fully offline","Celestial never sends data to us or to anyone else."},
            new[]{"Your control","Clearing the app's data or uninstalling erases everything. Stardust is in-game only and has no cash value."}
        };

        void Info()
        {
            ui.Header("Privacy policy",Back);
            // Lay the blocks out top to bottom, then centre the whole group in the space under the header.
            float total=0;
            var heights=new float[Policy.Length];
            for (int i=0;i<Policy.Length;i++)
            {
                heights[i]=Mathf.Ceil(Policy[i][1].Length/44f)*19+4;
                total+=26+heights[i]+(i<Policy.Length-1?22:0);
            }
            float y=Mathf.Max(100,84+(H-84-total-40)/2);
            for (int i=0;i<Policy.Length;i++)
            {
                ui.Label(Policy[i][0],y+12,16,ui.Ink,0,318,24,null,TextAnchor.MiddleLeft,true);
                y+=26;
                ui.Label(Policy[i][1],y+heights[i]/2,13,Muted,0,318,heights[i],null,TextAnchor.UpperLeft);
                y+=heights[i]+22;
            }
            ui.Label("Celestial   ·   version "+Application.version,H-34,12,Fade(Muted,.8f),0,318,20);
        }
    }
}
