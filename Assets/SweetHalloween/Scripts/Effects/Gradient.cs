using UnityEngine;
using UnityEngine.UI;

[AddComponentMenu("UI/Effects/Gradient")]
public partial class Gradient : BaseMeshEffect
{
    [SerializeField]
    private Color32 topColor = Color.white;

    [SerializeField]
    private Color32 bottomColor = Color.black;

    public override void ModifyMesh(VertexHelper vertices)
    {
        if (!IsActive() || vertices.currentVertCount == 0)
            return;

        UIVertex vertex = default;
        vertices.PopulateUIVertex(ref vertex, 0);
        float bottom = vertex.position.y;
        float top = bottom;

        for (int index = 1; index < vertices.currentVertCount; index++)
        {
            vertices.PopulateUIVertex(ref vertex, index);
            bottom = Mathf.Min(bottom, vertex.position.y);
            top = Mathf.Max(top, vertex.position.y);
        }

        for (int index = 0; index < vertices.currentVertCount; index++)
        {
            vertices.PopulateUIVertex(ref vertex, index);
            vertex.color = Color32.Lerp(bottomColor, topColor, Mathf.InverseLerp(bottom, top, vertex.position.y));
            vertices.SetUIVertex(vertex, index);
        }
    }
}
