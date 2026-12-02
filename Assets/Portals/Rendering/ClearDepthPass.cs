using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Rendering.RenderGraphModule;

class ClearDepthPass : ScriptableRenderPass {
    class PassData { }

    public ClearDepthPass(RenderPassEvent renderEvent) {
        renderPassEvent = renderEvent;
    }

    public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameContext) {
        UniversalCameraData cameraData = frameContext.Get<UniversalCameraData>();
        UniversalResourceData resourceData = frameContext.Get<UniversalResourceData>();

        // Add a raster render pass that clears the depth buffer
        using (var builder = renderGraph.AddRasterRenderPass<PassData>("Clear Depth Only", out var passData)) {
            // Assign the active depth texture to the pass for writing
            builder.SetRenderAttachmentDepth(resourceData.activeDepthTexture, AccessFlags.Write);
            // Function that executes the render pass
            builder.SetRenderFunc(static (PassData data, RasterGraphContext context) => {
                // Clear depth buffer
                context.cmd.ClearRenderTarget(
                    clearFlags: RTClearFlags.Depth,
                    backgroundColor: Color.clear,
                    depth: 1.0f,
                    stencil: 0
                );
            });
        }
    }
}
