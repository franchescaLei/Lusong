using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class FogSyncToURP : ScriptableRendererFeature
{
    class FogSyncPass : ScriptableRenderPass
    {
        public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
        {
            // This ensures the fog state from FogController is respected every frame
            if (RenderSettings.fog)
            {
                Shader.SetGlobalColor("_FogColor", RenderSettings.fogColor);
                Shader.SetGlobalFloat("_FogDensity", RenderSettings.fogDensity);
            }
        }
    }

    FogSyncPass pass;

    public override void Create()
    {
        pass = new FogSyncPass
        {
            renderPassEvent = RenderPassEvent.BeforeRenderingTransparents
        };
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        renderer.EnqueuePass(pass);
    }
}
