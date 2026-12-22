using UnityEngine;
using UnityEngine.UI;

namespace Celestial
{
    // Rounded horizon artwork in the gallery. A single fan avoids one mask per tile.
    public sealed class LandscapeTile : RawImage
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r=rectTransform.rect;
            float radius=Mathf.Min(15,r.height/2);
            void Point(Vector2 p)
            {
                float u=(p.x-r.xMin)/r.width,v=(p.y-r.yMin)/r.height;
                vh.AddVert(p,color,new Vector2(uvRect.x+u*uvRect.width,uvRect.y+v*uvRect.height));
            }
            Point(r.center);
            for(int i=0;i<4;i++)
            {
                Vector2 c=new Vector2(i==0||i==3?r.xMax-radius:r.xMin+radius,i<2?r.yMax-radius:r.yMin+radius);
                for(int k=0;k<=8;k++)
                {
                    float a=(i+k/8f)*Mathf.PI/2;
                    Point(c+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius);
                    int n=vh.currentVertCount-1;
                    if(n>1) vh.AddTriangle(0,n-1,n);
                }
            }
            vh.AddTriangle(0,vh.currentVertCount-1,1);
        }
    }
}
