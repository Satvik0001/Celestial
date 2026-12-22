using System;
using UnityEngine;
using static Celestial.Panels;

namespace Celestial
{
    public sealed partial class MenuPages
    {
        void Pager(string caption, bool previous, bool next, Action<int> change)
        {
            ui.Round(Mark.Back,-139,H-60,()=>change(-1)).gameObject.SetActive(previous);
            ui.Round(Mark.Next,139,H-60,()=>change(1)).gameObject.SetActive(next);
            ui.Label(caption,H-60,15,ui.Ink,0,214);
            Ensure<UnityEngine.UI.Image>(ui.Root.gameObject).color = Color.clear;
            Ensure<PageSwipe>(ui.Root.gameObject).OnSwipe = delta =>
            {
                if (delta<0 ? previous : next) { app.Pulse(TouchCue.Tap); change(delta); }
            };
        }

        void Levels()
        {
            ui.Header("Levels",Back);
            ui.Label("Current level  "+Data.next,97,15,ui.Accent);
            float row=Mathf.Min(82,(H-265)/5);
            for(int i=0;i<20;i++)
            {
                int level=firstLevel+i;
                bool locked=level>Data.next, current=level==Data.next;
                float x=(i%4-1.5f)*83, y=152+(i/4)*row;
                var item=ui.Button("Level "+level,x,y,72,row-9,
                    ()=>app.Begin(current?Journey.Campaign:Journey.Replay,level),
                    current?ui.Accent:Fade(Panel,locked?.51f:.98f),14,key:"Level");
                item.name="Level "+level;
                item.interactable=!locked;
                var color=current?Navy:locked?Fade(Muted,.74f):ui.Ink;
                ui.Label(level.ToString(),(row-9)/2-7,level>9999?12:17,color,0,70,24,item.transform);
                float bottom=(row-9)/2+12;
                ui.Icon(locked?Mark.Lock:current?Mark.Play:Mark.Check,item.transform,0,bottom,13,color);
            }
            Pager(firstLevel+" – "+(firstLevel+19),firstLevel>1,firstLevel+20<=Data.next+19,
                delta=>{firstLevel+=delta*20;app.Draw();});
        }

        const float AtlasRow=176;
        int filter, selected;
        int[] atlasOrder;
        float atlasOffset;

        public void OpenAtlas()
        {
            filter=0;
            atlasOrder=null;
            atlasOffset=Math.Min(Data.Stars/5,StarAtlas.Count-1)/2*AtlasRow;
        }

        void Collection()
        {
            ui.Header("Star atlas",Back);
            ui.Round(Mark.Help,151,40,()=>Go(Page.Sources));
            int unlocked=Math.Min(StarAtlas.Count,Data.Stars/5);
            ui.Label(unlocked+" of "+StarAtlas.Count+" constellations complete",80,14,ui.Ink);
            string[] names={"Journey","Zodiac","A–Z"};
            for(int i=0;i<3;i++)
            {
                int tab=i;
                bool active=filter==i;
                var option=ui.Button(names[i],(i-1)*116,123,110,44,()=>{
                    if (tab==0) OpenAtlas();
                    else { filter=tab; atlasOffset=0; atlasOrder=null; }
                    app.Draw(false);
                },active?ui.Accent:Fade(Panel,.94f),22);
                ui.Label(names[i],22,14,active?Navy:ui.Ink,0,100,26,option.transform,bold:active);
            }

            if (atlasOrder==null)
            {
                atlasOrder=new int[filter==1 ? 12 : StarAtlas.Count];
                for(int i=0;i<atlasOrder.Length;i++) atlasOrder[i]=filter==1 ? i+6 : i;
                if(filter==2) Array.Sort(atlasOrder,(a,b)=>string.Compare(StarChart.Title(a),StarChart.Title(b),StringComparison.OrdinalIgnoreCase));
            }

            const float top=158;
            float height=H-top, total=atlasOrder.Length/2*AtlasRow+14;
            var view=Node("Atlas scroll",ui.Root,0,top+height/2,390,height);
            Ensure<UnityEngine.UI.RectMask2D>(view.gameObject);
            Ensure<UnityEngine.UI.Image>(view.gameObject).color=Color.clear;
            var content=Node("Atlas content",view,0,0,390,total);
            content.pivot=new Vector2(.5f,1);
            var scroll=VerticalScroll(view,content);
            atlasOffset=Mathf.Clamp(atlasOffset,0,total-height);
            content.anchoredPosition=new Vector2(0,atlasOffset);

            // Only create enough cards for the visible rows and one partial row on either end.
            int rows=Math.Min(atlasOrder.Length/2,Mathf.CeilToInt(height/AtlasRow)+2);
            var cards=new Action<int>[rows*2];
            for(int i=0;i<cards.Length;i++) cards[i]=MakeCard(i%2);
            int previous=-1;
            void Refresh()
            {
                if(!content || !content.gameObject.activeInHierarchy) return;
                atlasOffset=Mathf.Clamp(content.anchoredPosition.y,0,total-height);
                int first=Mathf.Clamp(Mathf.FloorToInt(atlasOffset/AtlasRow)-1,0,atlasOrder.Length/2-rows);
                if(first==previous) return;
                previous=first;
                for(int i=0;i<cards.Length;i++) cards[i](first*2+i);
            }
            scroll.onValueChanged.AddListener(_=>Refresh());
            Refresh();

            Action<int> MakeCard(int col)
            {
                int position=0;
                var card=ui.Button("Chart",col==0?-88:88,0,166,165,()=>{
                    selected=position;
                    Go(Page.StarDetail);
                },Fade(Panel,.75f),20,content);
                var chart=Ensure<StarChart>(Node("Constellation",card.transform,0,65,136,94).gameObject);
                var code=ui.Label("",18,11,Muted,-49,64,20,card.transform);
                var symbol=ui.Icon(Mark.Zodiac,card.transform,59,19,20,Gold);
                var title=ui.Label("",123,15,ui.Ink,0,158,22,card.transform,bold:true);
                title.resizeTextForBestFit=true;
                title.resizeTextMinSize=11;
                title.resizeTextMaxSize=15;
                var status=ui.Label("",145,12,Muted,0,160,18,card.transform);
                return slot=>{
                    position=slot;
                    int id=atlasOrder[slot];
                    var figure=StarAtlas.Get(id);
                    int earned=Mathf.Clamp(Data.Stars-5*id,0,5);
                    var tint=app.Book.themes[(id+1)%SkyBook.Chapters].accent;
                    card.name=title.text=figure.title;
                    card.targetGraphic.color=Color.Lerp(ui.Theme.zenith,tint,earned==5?.21f:earned>0?.16f:.082f);
                    card.GetComponent<RectTransform>().anchoredPosition=new Vector2(col==0?-88:88,-(slot/2*AtlasRow+87));
                    code.text=figure.code;
                    symbol.sign=StarAtlas.Sign(id);
                    symbol.enabled=symbol.sign>=0;
                    symbol.SetVerticesDirty();
                    chart.Show(id,earned,false,tint);
                    status.color=earned==5?Gold:earned>0?tint:Muted;
                    status.text=earned==5?"Complete":earned>0 || Data.Stars==id*5 ? earned+" / 5 stars" : "Levels "+(id*5+1)+"–"+(id*5+5);
                };
            }
        }

        static UnityEngine.UI.ScrollRect VerticalScroll(RectTransform view,RectTransform content)
        {
            var scroll=Ensure<UnityEngine.UI.ScrollRect>(view.gameObject);
            scroll.onValueChanged.RemoveAllListeners();
            scroll.StopMovement();
            scroll.viewport=view;
            scroll.content=content;
            scroll.horizontal=false;
            scroll.vertical=true;
            scroll.movementType=UnityEngine.UI.ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity=42;
            scroll.decelerationRate=.135f;
            return scroll;
        }

        void StarDetail()
        {
            if(atlasOrder==null) atlasOrder=new[]{0};
            int id=atlasOrder[selected];
            var figure=StarAtlas.Get(id);
            int earned=Mathf.Clamp(Data.Stars-id*5,0,5);
            ui.Header("Star atlas",Back);
            ui.Round(Mark.Help,151,40,()=>Go(Page.Sources));
            float y=H*.16f;
            int sign=StarAtlas.Sign(id);
            var symbol=ui.Icon(Mark.Zodiac,ui.Root,0,y-24,24,Gold);
            symbol.sign=sign;
            symbol.enabled=sign>=0;
            symbol.SetVerticesDirty();
            Title(figure.title,y+6);
            ui.Label(figure.code+"   ·   "+figure.stars.Length+" plotted stars",y+33,13,ui.Accent);
            float centre=H*.436f, diameter=Mathf.Min(H*.351f,317);
            ui.Box(ui.Root,0,centre,diameter,diameter,Fade(ui.Accent,.16f),diameter/2);
            ui.Box(ui.Root,0,centre,diameter-2,diameter-2,Fade(ui.Theme.zenith,.97f),diameter/2);
            var chart=Ensure<StarChart>(Node("Star map",ui.Root,0,centre,diameter*.81f,diameter*.81f).gameObject);
            chart.Show(id,earned,ui.Motion,ui.Accent,true);
            ui.Label("N",centre-diameter/2+14,11,Muted,0,20,18);
            ui.Label("E",centre,11,Muted,-diameter/2+14,20,18);
            var star=figure.stars[figure.focus];
            string ra=(star.ra/15f).ToString("0.000",System.Globalization.CultureInfo.InvariantCulture);
            string dec=star.dec.ToString("+0.00;-0.00;0.00",System.Globalization.CultureInfo.InvariantCulture);
            string name=figure.label;
            if(!name.StartsWith("HIP ")) name+="   ·   HIP "+star.hip;
            ui.Label(name,H*.654f,16,Gold,0,350,27,bold:true);
            ui.Label("RA  "+ra+" h      Dec  "+dec+"°      J2000",H*.696f,13,ui.Ink);
            ui.Box(ui.Root,0,H*.77f,326,54,Fade(ui.Theme.zenith,.91f),18);
            ui.Label("Levels "+(id*5+1)+"–"+(id*5+5),H*.77f,14,ui.Ink,-78,156,28);
            for(int k=0;k<5;k++)
                ui.Icon(k<earned?Mark.Spark:Mark.Star,ui.Root,23+k*26,H*.77f,19,k<earned?Gold:Muted);
            if(atlasOrder.Length>1) Pager((selected+1)+"  /  "+atlasOrder.Length,selected>0,selected+1<atlasOrder.Length,step=>{
                selected+=step;
                atlasOffset=selected/2*AtlasRow;
                app.Draw(false);
            });
        }

        void Sources()
        {
            ui.Header("Reading the atlas",Back);
            var view=Node("Guide",ui.Root,0,(H+86)/2,348,H-86);
            Ensure<UnityEngine.UI.RectMask2D>(view.gameObject);
            Ensure<UnityEngine.UI.Image>(view.gameObject).color=Fade(ui.Theme.zenith,.91f);
            var content=Node("Guide content",view,0,0,348,1);
            content.pivot=new Vector2(.5f,1);
            content.anchoredPosition=Vector2.zero;
            float top=12;
            void Block(string text,int size,Color tint)
            {
                var label=ui.Label(text,0,size,tint,0,316,40,content,TextAnchor.UpperLeft);
                float h=Mathf.Ceil(label.preferredHeight)+5;
                label.rectTransform.sizeDelta=new Vector2(316,h);
                label.rectTransform.anchoredPosition=new Vector2(0,-top-h/2);
                top+=h+12;
            }
            Block("Find your way",19,ui.Accent);
            Block("Tap a constellation to explore it. North is up and east is left. The gold circle marks the featured star. Larger points generally indicate brighter stars.",15,ui.Ink);
            Block("The sky has 88 recognized constellations. The lines show traditional figures within the sky, and the 12 zodiac symbols mark the familiar signs. Each map has its own scale.",15,ui.Ink);
            Block("Right ascension (RA) and declination (Dec) give a star’s position in the J2000 reference frame. HIP is its number in the Hipparcos catalogue. These maps are independent of your location and time.",15,ui.Ink);
            Block("Each campaign puzzle earns one star. Five wins complete a chart, whatever the number of stars in its pattern.",15,ui.Ink);
            Block("Star data and line figures",19,ui.Accent);
            Block("Adapted from Olaf Frohn’s d3-celestial catalogue. The connecting lines are visual guides. The International Astronomical Union defines constellations by their boundaries.",14,ui.Ink);
            Block(Resources.Load<TextAsset>("AtlasLicense").text,12,Muted);
            content.sizeDelta=new Vector2(348,top+30);
            VerticalScroll(view,content);
        }

        // Show the freely available skies first without reordering saved theme IDs.
        static readonly int[] DisplayOrder={0,9,11,10,1,2,3,4,5,6,7,8};

        void Themes()
        {
            ui.Header("Themes",Back);
            Toggle("Follow campaign chapters",99,Prefs.theme<0,on=>Prefs.theme=on?-1:Data.Chapter);
            float pitch=Mathf.Min(160,(H-174)/4);
            float height=pitch-10;
            for(int j=0;j<DisplayOrder.Length;j++)
            {
                int id=DisplayOrder[j];
                var theme=app.Book.themes[id];
                float x=(j%3-1)*116, y=132+pitch*(j/3+.5f);
                bool locked=!Data.HasTheme(id),active=Data.Theme==id;
                var b=ui.Button(theme.title,x,y,108,height,()=>{PreviewIndex=id;Go(Page.ThemePreview);},
                    active?theme.accent:Fade(theme.accent,.32f),18);
                float border=active?2.5f:1;
                ui.Box(b.transform,0,height/2,108-2*border,height-2*border,Color.Lerp(theme.zenith,theme.horizon,.33f),18-border);
                float skyHeight=height-43;
                var art=Ensure<LandscapeTile>(Node("Landscape",b.transform,0,border+skyHeight/2,108-2*border,skyHeight).gameObject);
                art.raycastTarget=false;
                art.texture=theme.Landscape;
                var uv=theme.LandscapeRect;
                uv.height=Mathf.Clamp(skyHeight*.5f/108,.31f,.56f);
                art.uvRect=uv;
                PlanetView.Create(b.transform,0,border+skyHeight*.39f,Mathf.Min(102,skyHeight*1.27f),theme,0,false);
                ui.Label(theme.title,height-30,12,theme.ink,0,106,20,b.transform,bold:true);
                if (locked)
                {
                    ui.Icon(Mark.Lock,b.transform,-29,height-14,11,theme.accent);
                    ui.Label("Level "+SkyBook.UnlockAt(id),height-14,11,theme.accent,6,76,17,b.transform);
                }
                else if (active)
                {
                    ui.Icon(Mark.Check,b.transform,-24,height-14,12,theme.accent);
                    ui.Label("Active",height-14,11,theme.accent,6,70,17,b.transform);
                }
                else Swatches(b.transform,theme,height-14,6,11);
            }
            ui.Label("Tap a sky to preview it",138+pitch*4+12,13,ui.Ink);
        }

        void Swatches(Transform parent,SkyTheme theme,float y,float size,float pitch)
        {
            for(int k=0;k<theme.arrows.Length;k++)
                ui.Box(parent,(k-(theme.arrows.Length-1)*.5f)*pitch,y,size,size,theme.arrows[k]);
        }

        void PreviewTheme()
        {
            int id=PreviewIndex;
            var theme=app.Book.themes[id];
            ui.Header("Theme preview",Back);
            int at=Array.IndexOf(DisplayOrder,id);
            void Browse(int step)
            {
                PreviewIndex=DisplayOrder[(at+step+DisplayOrder.Length)%DisplayOrder.Length];
                app.Draw(false);
            }
            PlanetView.Create(ui.Root,0,H*.335f,Mathf.Min(366,H*.52f),theme,Prefs.Motion);
            ui.Round(Mark.Back,-145,H*.56f,()=>Browse(-1)).name="Previous theme";
            ui.Round(Mark.Next,145,H*.56f,()=>Browse(1)).name="Next theme";
            ui.Label(theme.title,H*.56f,25,theme.ink,0,240,42,bold:true);
            Swatches(ui.Root,theme,H*.635f,14,28);
            if (!Data.HasTheme(id))
            {
                ui.Box(ui.Root,0,H*.763f,274,78,Fade(theme.zenith,.82f),26);
                ui.Icon(Mark.Lock,ui.Root,0,H*.735f,24,theme.accent);
                ui.Label("Complete level "+SkyBook.UnlockAt(id)+" to unlock",H*.79f,16,theme.ink);
            }
            else if (Prefs.theme==id) ui.Choice("Currently selected",H*.775f,Back);
            else ui.Choice("Use this theme",H*.775f,()=>{
                app.Pulse(TouchCue.Switch);
                Prefs.theme=id;
                app.ChangeSettings(false);
                Back();
            },true);
        }

        void Stats()
        {
            ui.Header("Statistics",Back);
            Caption("YOUR NIGHT SKY",H*.184f);
            Title(Data.Stars+" campaign stars",H*.248f);
            ui.Label(Data.stardust.ToString("N0")+" stardust available",H*.306f,15,Gold);
            string[] labels={ "Puzzles completed", "Without hints", "Daily skies cleared", "Constellations", "Arrows released", "Hints used", "Moves undone" };
            int[] values={Data.solved, Data.unaided, Data.dailyWins.Count, Math.Min(Data.Stars/5,StarAtlas.Count), Data.releases, Data.hints, Data.undos};
            for (int i=0;i<labels.Length;i++)
            {
                float y=H*(.385f+.081f*i);
                ui.Label(labels[i],y,16,Muted,-37,235,30,anchor:TextAnchor.MiddleLeft);
                ui.Label(values[i].ToString(),y,17,ui.Ink,105,100,32,anchor:TextAnchor.MiddleRight);
                ui.Box(ui.Root,0,y+22,312,1,Fade(ui.Ink,.12f),0);
            }
        }
    }
}
