using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace Flyboyz.Presentation.SpeedEffect
{
    /// <summary>Redraws the camera's picture through the speed effect material.</summary>
    internal sealed class SpeedEffectPass : ScriptableRenderPass
    {
        private readonly Material material;

        public SpeedEffectPass(Material material)
        {
            this.material = material;
            renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
            requiresIntermediateTexture = true;
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            var resources = frameData.Get<UniversalResourceData>();
            if (resources.isActiveTargetBackBuffer)
            {
                return;
            }

            TextureHandle source = resources.activeColorTexture;
            TextureDesc description = renderGraph.GetTextureDesc(source);
            description.name = "_SpeedEffectColor";
            description.clearBuffer = false;
            description.msaaSamples = MSAASamples.None;
            TextureHandle destination = renderGraph.CreateTexture(description);

            renderGraph.AddBlitPass(
                new RenderGraphUtils.BlitMaterialParameters(source, destination, material, 0), "Speed effect");
            resources.cameraColor = destination;
        }
    }
}
