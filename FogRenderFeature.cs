using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Rendering.RenderGraphModule;

public class FogRenderFeature : ScriptableRendererFeature
{
    class FogPass : ScriptableRenderPass
    {
        private static readonly ProfilingSampler profiler = new ProfilingSampler("FogPass");

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            using (var builder = renderGraph.AddRenderPass<FogPassData>("Fog Pass", out var passData, profiler))
            {
                // Link to the current camera target to keep the graph valid
                var resources = frameData.Get<UniversalResourceData>();
                passData.colorTarget = resources.activeColorTexture;
                builder.ReadTexture(passData.colorTarget);

                // Only ensure fog stays enabled — don't overwrite color/density
                builder.SetRenderFunc((FogPassData data, RenderGraphContext context) =>
                {
                    if (!RenderSettings.fog)
                        RenderSettings.fog = true;
                });
            }
        }

        public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
        {
            // Old compatibility mode path
            if (!RenderSettings.fog)
                RenderSettings.fog = true;
        }

        private class FogPassData
        {
            public TextureHandle colorTarget;
        }
    }

    FogPass fogPass;

    public override void Create()
    {
        fogPass = new FogPass
        {
            // Run before transparents but after skybox — correct timing for atmospheric fog
            renderPassEvent = RenderPassEvent.BeforeRenderingTransparents
        };
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        renderer.EnqueuePass(fogPass);
    }
}
