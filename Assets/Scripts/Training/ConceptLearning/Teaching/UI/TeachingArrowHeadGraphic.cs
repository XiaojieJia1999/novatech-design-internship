using UnityEngine;
using UnityEngine.UI;

[ExecuteAlways]
[RequireComponent(typeof(CanvasRenderer))]
public sealed class TeachingArrowHeadGraphic : MaskableGraphic
{
    [SerializeField, Range(0f, 0.35f)] private float rearInset;

    public float RearInset
    {
        get => rearInset;
        set
        {
            rearInset = Mathf.Clamp(value, 0f, 0.35f);
            SetVerticesDirty();
        }
    }

    protected override void OnPopulateMesh(VertexHelper vertexHelper)
    {
        vertexHelper.Clear();
        Rect rect = GetPixelAdjustedRect();
        float rearX = Mathf.Lerp(rect.xMin, rect.xMax, rearInset);
        Color32 vertexColor = color;

        vertexHelper.AddVert(new Vector3(rearX, rect.yMin), vertexColor, Vector2.zero);
        vertexHelper.AddVert(new Vector3(rearX, rect.yMax), vertexColor, Vector2.up);
        vertexHelper.AddVert(new Vector3(rect.xMax, rect.center.y), vertexColor, Vector2.one);
        vertexHelper.AddTriangle(0, 1, 2);
    }

#if UNITY_EDITOR
    protected override void OnValidate()
    {
        base.OnValidate();
        rearInset = Mathf.Clamp(rearInset, 0f, 0.35f);
        SetVerticesDirty();
    }
#endif
}
