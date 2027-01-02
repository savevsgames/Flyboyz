using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace Flyboyz.Presentation.SpeedEffect
{
    /// <summary>Draws the speed effect over the camera's picture, outside the sharp areas.</summary>
    internal sealed class SpeedEffectPass : ScriptableRenderPass
    {
        private readonly Material material;

        public SpeedEffectPass(Material material)
        {
            this.material = material;
            // Before transparents, so markers, meters and his wings draw over the blur and stay crisp.
            // Transparent scenery such as water stays sharp too.
            renderPassEvent = RenderPassEvent.BeforeRenderingTransparents;
            requiresIntermediateTexture = true;
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            var resources = frameData.Get<UniversalResourceData>();
            if (resources.isActiveTargetBackBuffer)
            {
                return;
            }

            TextureHandle color = resources.activeColorTexture;
            TextureDesc description = renderGraph.GetTextureDesc(color);
            description.name = "_SpeedEffectScene";
            description.clearBuffer = false;
            description.msaaSamples = MSAASamples.None;
            TextureHandle scene = renderGraph.CreateTexture(description);
            renderGraph.AddBlitPass(color, scene, Vector2.one, Vector2.zero, passName: "Speed effect copy");

            // Draws back over the same picture. The shader skips the sharp areas, so they keep every MSAA sample
            // for the transparents that follow. ReadWrite loads what is already there.
            using (var builder = renderGraph.AddRasterRenderPass<PassData>("Speed effect", out PassData data))
            {
                data.Scene = scene;
                data.Material = material;
                builder.UseTexture(scene, AccessFlags.Read);
                builder.SetRenderAttachment(color, 0, AccessFlags.ReadWrite);
                builder.SetRenderFunc(static (PassData pass, RasterGraphContext context) =>
                    Blitter.BlitTexture(context.cmd, pass.Scene, new Vector4(1f, 1f, 0f, 0f), pass.Material, 0));
            }
        }

        private sealed class PassData
        {
            public TextureHandle Scene;
            public Material Material;
        }
    }
}
