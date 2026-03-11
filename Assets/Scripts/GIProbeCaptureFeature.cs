using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class GIProbeCaptureFeature : ScriptableRendererFeature
{
    [System.Serializable]
    public class Settings
    {
        public Material overrideMaterial;
        public LayerMask layerMask = ~0;
        public RenderPassEvent renderPassEvent = RenderPassEvent.AfterRenderingOpaques;
    }

    public Settings settings = new Settings();

    private GIProbeCapturePass pass;

    public override void Create()
    {
        pass = new GIProbeCapturePass(settings)
        {
            renderPassEvent = settings.renderPassEvent
        };
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        if (settings.overrideMaterial == null)
            return;

        Camera cam = renderingData.cameraData.camera;
        if (cam == null)
            return;

        if (cam != DivisionLikeProbeBaker.ActiveCaptureCamera)
            return;

        renderer.EnqueuePass(pass);
    }

    private class GIProbeCapturePass : ScriptableRenderPass
    {
        private static readonly List<ShaderTagId> ShaderTagIds = new()
        {
            new ShaderTagId("UniversalForward"),
            new ShaderTagId("UniversalForwardOnly"),
            new ShaderTagId("SRPDefaultUnlit")
        };

        private readonly Settings settings;
        private FilteringSettings filteringSettings;

        public GIProbeCapturePass(Settings settings)
        {
            this.settings = settings;
            filteringSettings = new FilteringSettings(RenderQueueRange.opaque, settings.layerMask);
        }

        public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
        {
            if (settings.overrideMaterial == null)
                return;

            Camera cam = renderingData.cameraData.camera;
            if (cam == null || cam != DivisionLikeProbeBaker.ActiveCaptureCamera)
                return;

            SortingCriteria sortingCriteria = SortingCriteria.CommonOpaque;
            DrawingSettings drawingSettings = CreateDrawingSettings(ShaderTagIds, ref renderingData, sortingCriteria);

            drawingSettings.overrideMaterial = settings.overrideMaterial;
            drawingSettings.overrideMaterialPassIndex = 0;
            drawingSettings.perObjectData = PerObjectData.None;

            CommandBuffer cmd = CommandBufferPool.Get("GI Probe Capture Pass");
            using (new ProfilingScope(cmd, new ProfilingSampler("GI Probe Capture Pass")))
            {
                context.ExecuteCommandBuffer(cmd);
                cmd.Clear();

                context.DrawRenderers(renderingData.cullResults, ref drawingSettings, ref filteringSettings);
            }

            context.ExecuteCommandBuffer(cmd);
            CommandBufferPool.Release(cmd);
        }
    }
}