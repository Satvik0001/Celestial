using UnityEngine;
using UnityEngine.UI;

namespace Celestial
{
    // Shade the sliced control in its own coordinates, without another texture or draw.
    public sealed class ButtonLight : BaseMeshEffect
    {
        public override void ModifyMesh(VertexHelper vertices)
        {
            if (!IsActive()) return;
            var rect=graphic.rectTransform.rect;
            var vertex=UIVertex.simpleVert;
            for (int i=0;i<vertices.currentVertCount;i++)
            {
                vertices.PopulateUIVertex(ref vertex,i);
                float y=Mathf.InverseLerp(rect.yMin,rect.yMax,vertex.position.y);
                Color original=vertex.color;
                vertex.color=Color.Lerp(Color.Lerp(original,new Color(.46f,.36f,.84f),.18f),Color.Lerp(original,Color.white,.42f),y);
                vertices.SetUIVertex(vertex,i);
            }
        }
    }
}
