using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Portals;

[ExcludeFromPreset]
public class RenderPortalView : ScriptableRendererFeature {
    [System.Serializable]
    public class RenderPortalViewSettings {
        public LayerMask layerMask = 0;
        public string[] passNames;
        public Shader overrideShader;
    }

    public RenderPortalViewSettings settings = new RenderPortalViewSettings();

    ClearDepthPass clearDepthPass;
    RenderObjectsPass renderObjectsPass;

    // Setup function
    public override void Create() {
        // Clear depth before rendering opaque objects
        clearDepthPass = new ClearDepthPass(RenderPassEvent.BeforeRenderingOpaques);

        // Create RenderObjects pass to render the view through the portal
        renderObjectsPass = new RenderObjectsPass(
            "RenderPortalView",
            RenderPassEvent.AfterRenderingOpaques,
            settings.passNames,
            RenderQueueType.Opaque,
            settings.layerMask,
            new RenderObjects.CustomCameraSettings()
        );

        // Don't override material or shader
        renderObjectsPass.overrideMaterial = null;
        renderObjectsPass.overrideShader = settings.overrideShader;
    }

    // This function runs every frame and injects the render pass into the renderer
    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData) {
        Camera cam = renderingData.cameraData.camera;

        // Early exit if camera is not a portal camera
        if (!cam.CompareTag("PortalCamera")) return;

        Portal portal = cam.GetComponentInParent<Portal>();
        int portalId = portal.portalId;

        // Setup stencil buffer operations
        renderObjectsPass.SetStencilState(
            portalId, // Reference value
            CompareFunction.Equal, // Compare function
            StencilOp.Keep, // Pass operation
            StencilOp.Keep, // Fail operation
            StencilOp.Keep // ZFail operation
        );

        renderer.EnqueuePass(clearDepthPass);
        renderer.EnqueuePass(renderObjectsPass);
    }
}
