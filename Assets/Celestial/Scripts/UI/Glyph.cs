using UnityEngine;
using UnityEngine.UI;

namespace Celestial
{
    public enum Mark
    {
        None, Back, Next, Home, Pause, Undo, Hint, Reset, Play, Sky, Grid, Settings, Calendar,
        Infinite, Palette, Moon, Check, Lock, Chart, Help, Close, Star, Heart, Spark, Zodiac
    }

    // Single-colour line art, sized independently of the hit area.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class Glyph : MaskableGraphic
    {
        public Mark shape;
        public int sign;
        VertexHelper mesh;
        float unit;
        Vector2 center;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            mesh = vh;
            center = rectTransform.rect.center;
            unit = rectTransform.rect.width / 24f;
            switch (shape)
            {
                case Mark.Zodiac: Zodiac(); break;
                case Mark.Spark:
                    for (int j=0;j<4;j++)
                    {
                        var tip=Vector(j*90)*11;
                        Triangle(tip,Vector(j*90+45)*4,Vector2.zero);
                        Triangle(tip,Vector2.zero,Vector(j*90-45)*4);
                    }
                    break;
                case Mark.Play: Triangle(new(-5,8), new(8,0), new(-5,-8)); break;
                case Mark.Pause: Line(-4,7,-4,-7,3.4f); Line(4,7,4,-7,3.4f); break;
                case Mark.Back: Path(3,7,-4,0,3,-7); break;
                case Mark.Next: Path(-3,7,4,0,-3,-7); break;
                case Mark.Check: Path(-8,0,-2,-6,8,6); break;
                case Mark.Close: Line(-6,6,6,-6); Line(-6,-6,6,6); break;
                case Mark.Home: Path(-9,1,0,9,9,1,9,-8,3,-8,3,-2,-3,-2,-3,-8,-9,-8,-9,1); break;
                case Mark.Undo: Path(-4,9,-9,4,-4,-1); Line(-9,4,3,4); Arc(3,-2,6,-90,90); Line(3,-8,-5,-8); break;
                case Mark.Reset: RestartArrow(); break;
                case Mark.Hint: Arc(0,2,7,-58,238); Path(-3.7f,-4,-3,-6,3,-6,3.7f,-4); Line(-2,-9,2,-9); break;
                case Mark.Sky:
                    Path(-9,-4,-5,6,2,3,9,8,6,-6,-1,-8,-9,-4);
                    Dot(-9,-4); Dot(-5,6); Dot(2,3); Dot(9,8); Dot(6,-6); Dot(-1,-8); break;
                case Mark.Grid:
                    for (int x=-1; x<=1; x++) for (int y=-1; y<=1; y++) Dot(x*7,y*7,2); break;
                case Mark.Settings:
                    Arc(0,0,3); Arc(0,0,7);
                    for (int i=0; i<8; i++)
                    {
                        var d = Vector(i*45);
                        Line(d.x*7,d.y*7,d.x*9,d.y*9,3);
                    }
                    break;
                case Mark.Calendar:
                    Path(-9,-9,-9,7,9,7,9,-9,-9,-9); Line(-9,2,9,2); Line(-5,9,-5,5); Line(5,9,5,5);
                    Dot(-4,-3,1.3f); Dot(1,-3,1.3f); break;
                case Mark.Infinite:
                    Arc(-6,0,4.5f,50,310); Arc(6,0,4.5f,-130,130);
                    Line(-3.1f,3.45f,3.1f,-3.45f); Line(-3.1f,-3.45f,3.1f,3.45f); break;
                case Mark.Palette:
                    Arc(0,0,7);
                    Path(-6,0,-10,-4,-11,-6,-7,-6,1,-3,8,1,11,5,10,6,6,5); Dot(8,8,1.25f); break;
                case Mark.Moon: Arc(0,0,9,90,360); Arc(8,8,8.06f,173,277); break;
                case Mark.Lock:
                    Path(-7,1,7,1,7,-9,-7,-9,-7,1); Arc(0,4,4.5f,0,180); Line(-4.5f,4,-4.5f,1); Line(4.5f,4,4.5f,1); Dot(0,-4,1.2f); break;
                case Mark.Chart: Line(-7,-7,-7,1,3); Line(0,-7,0,8,3); Line(7,-7,7,4,3); break;
                case Mark.Help: Arc(0,0,10); Arc(0,3,3,-90,180); Line(0,0,0,-2); Dot(0,-5,1); break;
                case Mark.Heart: Dot(-4.6f,3.6f,5.2f); Dot(4.6f,3.6f,5.2f); Triangle(new(-9.6f,2.2f),new(9.6f,2.2f),new(0,-9.5f)); break;
                case Mark.Star: Path(0,10,2,2,9,0,2,-2,0,-10,-2,-2,-9,0,-2,2,0,10); break;
            }
            mesh = null;
        }

        // A continuous annular strip keeps the turn smooth at both toolbar and dialog sizes.
        void RestartArrow()
        {
            const float radius=8.35f, halfWidth=1.05f, start=205, end=520;
            const int steps=48;
            int first=mesh.currentVertCount;
            for (int i=0;i<=steps;i++)
            {
                Vector2 normal=Vector(Mathf.Lerp(start,end,i/(float)steps));
                Add(normal*(radius-halfWidth));
                Add(normal*(radius+halfWidth));
                if (i==0) continue;
                int n=first+2*i;
                mesh.AddTriangle(n-2,n-1,n);
                mesh.AddTriangle(n,n-1,n+1);
            }
            var tail=Vector(start)*radius;
            Dot(tail.x,tail.y,halfWidth);
            var tip=Vector(end)*radius;
            Line(tip.x,tip.y+5.8f,tip.x,tip.y,2*halfWidth);
            Line(tip.x,tip.y,tip.x+5.8f,tip.y,2*halfWidth);
        }

        // Conventional zodiac symbols drawn as strokes so mobile font coverage doesn't affect the atlas.
        void Zodiac()
        {
            switch (sign)
            {
                case 0: // Aries
                    Arc(-4.5f,4,4.5f,-6,212); Arc(4.5f,4,4.5f,-32,186); Line(0,4,0,-9); break;
                case 1: // Taurus
                    Arc(0,-3,6.5f); Arc(0,13,9.5f,205,335); break;
                case 2: // Gemini
                    Arc(0,24,17,237,303); Arc(0,-24,17,57,123); Line(-4,7,-4,-7); Line(4,7,4,-7); break;
                case 3: // Cancer
                    Arc(-5,2,3.5f); Arc(5,-2,3.5f); Arc(3,-6,14,65,145); Arc(-3,6,14,245,325); break;
                case 4: // Leo
                    Arc(-5,-2,3.5f); Arc(1,4,5,0,210); Path(-3.3f,1.5f,-1.6f,-2); Path(6,4,4,-2,3,-6,4,-8,7,-8,9,-6); break;
                case 5: // Virgo
                case 7: // Scorpius
                    Path(-10,7,-8,5,-8,-6); Arc(-5.5f,5,2.5f,0,180); Line(-3,5,-3,-6);
                    Arc(-.5f,5,2.5f,0,180); Line(2,5,2,-4);
                    if(sign==5) { Path(2,1,5,5,7,5,8,2,7,-2,4,-6,-1,-9); Path(2,-4,5,-7,9,-8); }
                    else { Path(2,-4,4,-7,7,-7,10,-3); Path(6,-3,10,-3,10,-7); }
                    break;
                case 6: // Libra
                    Arc(0,3,5,-65,245); Line(-9,-1.5f,-2,-1.5f); Line(2,-1.5f,9,-1.5f); Line(-9,-6,9,-6); break;
                case 8: // Sagittarius
                    Line(-8,-8,8,8); Path(0,8,8,8,8,0); Line(-8,1,0,-7); break;
                case 9: // Capricorn
                    Path(-10,6,-8,8,-6,7,-4,-4,0,7,1,8,2,6,3,-2,5,-5);
                    Arc(6,-2,3.5f,-105,180); Path(2.5f,-2,1,-6,-2,-8,-5,-8); break;
                case 10: // Aquarius
                    for(int j=-4;j<4;j+=6) Path(-10,j,-6,j+3,-3,j,1,j+3,4,j,8,j+3,10,j+1);
                    break;
                case 11: // Pisces
                    Arc(-17,0,13,-43,43); Arc(17,0,13,137,223); Line(-9,0,9,0); break;
            }
        }

        static Vector2 Vector(float angle) => new(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
        void Add(Vector2 v) => mesh.AddVert(center + unit * v, color, Vector2.zero);
        void Triangle(Vector2 a, Vector2 b, Vector2 c)
        {
            int n = mesh.currentVertCount;
            Add(a); Add(b); Add(c);
            mesh.AddTriangle(n,n+1,n+2);
        }
        void Dot(float x, float y, float r=1.8f)
        {
            Vector2 p = new(x,y);
            for (int i=0;i<12;i++) Triangle(p,p+Vector(i*30)*r,p+Vector((i+1)*30)*r);
        }
        void Path(params float[] coords)
        {
            for (int i=2;i<coords.Length;i+=2) Line(coords[i-2],coords[i-1],coords[i],coords[i+1]);
        }
        void Arc(float x, float y, float radius, float from=0, float to=360)
        {
            Vector2 a = Vector(from)*radius;
            for (int i=1;i<=36;i++)
            {
                Vector2 b = Vector(Mathf.Lerp(from,to,i/36f))*radius;
                Line(a.x+x,a.y+y,b.x+x,b.y+y,1.7f,false);
                a=b;
            }
        }
        void Line(float x,float y,float u,float v,float width=1.85f,bool round=true)
        {
            Vector2 a = new(x,y), b = new(u,v), d = Vector2.Perpendicular(b-a).normalized * (width*.5f);
            Triangle(a+d,b+d,b-d);
            Triangle(b-d,a-d,a+d);
            if (round) { Dot(x,y,width*.5f); Dot(u,v,width*.5f); }
        }
    }
}
