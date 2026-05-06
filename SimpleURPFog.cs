using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Full-screen fog drawn by URP itself
public class SimpleURPFog : ScriptableRendererFeature
{
    class FogPass : ScriptableRenderPass
    {
        static readonly int _Color = Shader.PropertyToID("_FogColor");
        static readonly int _Density = Shader.PropertyToID("_FogDensity");

        public override void Execute(ScriptableRenderContext ctx, ref RenderingData data)
        {
            // pull the values your FogController updates
            var c = RenderSettings.fogColor;
            var d = RenderSettings.fogDensity;

            // send them to shaders globally
            Shader.SetGlobalColor(_Color, c);
            Shader.SetGlobalFloat(_Density, d);

            // simple full-screen draw
            var cmd = CommandBufferPool.Get("SimpleFog");
            var sheet = Shader.Find("Hidden/SimpleURPFog");
            if (sheet)
            {
                cmd.Blit(null, BuiltinRenderTextureType.CameraTarget, new Material(sheet));
            }
            ctx.ExecuteCommandBuffer(cmd);
            CommandBufferPool.Release(cmd);
        }
    }

    FogPass pass;

    public override void Create()
    {
        pass = new FogPass { renderPassEvent = RenderPassEvent.BeforeRenderingTransparents };
    }

    public override void AddRenderPasses(ScriptableRenderer r, ref RenderingData d)
    {
        r.EnqueuePass(pass);
    }
}
