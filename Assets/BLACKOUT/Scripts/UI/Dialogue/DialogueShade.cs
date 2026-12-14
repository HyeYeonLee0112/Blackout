using UnityEngine;
using UnityEngine.UI;

namespace Blackout.UI
{
    // 화면 비율에 맞춰 늘어나는 하단 음영을 별도 텍스처 없이 만든다.
    [RequireComponent(typeof(Image))]
    public sealed class DialogueShade : BaseMeshEffect
    {
        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive())
                return;

            Rect rect = graphic.rectTransform.rect;
            var vertex = new UIVertex();
            for (int i = 0; i < mesh.currentVertCount; i++)
            {
                mesh.PopulateUIVertex(ref vertex, i);
                if (vertex.position.y > rect.center.y)
                {
                    vertex.color.a = 0;
                    mesh.SetUIVertex(vertex, i);
                }
            }
        }
    }
}
