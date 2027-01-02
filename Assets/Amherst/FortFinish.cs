using UnityEngine;

namespace Amherst
{
    public sealed partial class Neighborhood
    {
        static void FortFinish(Mesh mesh, MeshRenderer view)
        {
            if (!mesh || !view) return;

            // A sheltered current has much finer ripples than the open tailwater.
            var water = new MaterialPropertyBlock();
            view.GetPropertyBlock(water);
            water.SetColor("_Shallow", new Color(.24f, .235f, .115f, .84f));
            water.SetColor("_Deep", new Color(.096f, .13f, .071f, .985f));
            water.SetFloat("_Clear", .28f);
            water.SetFloat("_Smoothness", .925f);
            water.SetFloat("_BumpScale", .068f);

            water.SetFloat("_Shore", .027f);
            water.SetFloat("_FoamDepth", .088f);
            water.SetFloat("_FoamEdge", .27f);
            water.SetColor("_FoamColor", new Color(.91f, .94f, .86f, .86f));

            // Shared UV0 runs downstream in +V at 6 m per unit. Water18 scrolls
            // opposite its flow vectors. Keep the two broad patterns nearly in step.
            water.SetVector("_TilingA", new Vector4(1.47f, 2.16f, 0f, 0f));
            water.SetVector("_FlowA", new Vector4(0f, -.091f, 0f, 0f));
            water.SetVector("_TilingB", new Vector4(2.37f, 3.08f, 0f, 0f));
            water.SetVector("_FlowB", new Vector4(.003f, -.142f, 0f, 0f));
            view.SetPropertyBlock(water);
        }
    }
}
