using UnityEngine;
using UnityEngine.UI;

namespace Blackout.UI
{
    // 표지 왼쪽의 글자 영역만 어둡게 하고 오른쪽은 원래 색을 유지한다
    [RequireComponent(typeof(Image))]
    public sealed class MenuShade : BaseMeshEffect
    {
        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive())
                return;

            Rect bounds = graphic.rectTransform.rect;
            var vertex = new UIVertex();
            for (int i = 0; i < mesh.currentVertCount; i++)
            {
                mesh.PopulateUIVertex(ref vertex, i);
                float position = Mathf.InverseLerp(bounds.xMin, bounds.xMax, vertex.position.x);
                vertex.color.a = (byte)(vertex.color.a * (1f - position));
                mesh.SetUIVertex(vertex, i);
            }
        }
    }
}
