using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class GIProbePreviewFeature : ScriptableRendererFeature
{
    [System.Serializable]
    public class Settings
    {
        public RenderPassEvent renderPassEvent = RenderPassEvent.AfterRenderingOpaques;
        public bool renderInSceneView = true;
        public bool renderInGame = true;
    }

    public Settings settings = new Settings();

    private GIProbePreviewPass pass;

    public override void Create()
    {
        pass = new GIProbePreviewPass(settings)
        {
            renderPassEvent = settings.renderPassEvent
        };
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        Camera cam = renderingData.cameraData.camera;
        if (cam == null)
            return;

        if (!DivisionLikeProbeBaker.PreviewEnabled)
            return;

        if (DivisionLikeProbeBaker.PreviewMeshForRendering == null ||
            DivisionLikeProbeBaker.PreviewMaterialForRendering == null ||
            DivisionLikeProbeBaker.PreviewProbeBuffer == null ||
            DivisionLikeProbeBaker.PreviewArgsBuffer == null)
        {
            return;
        }

        if (renderingData.cameraData.cameraType == CameraType.SceneView && !settings.renderInSceneView)
            return;

        if (renderingData.cameraData.cameraType == CameraType.Game && !settings.renderInGame)
            return;

        pass.SetCamera(cam);
        renderer.EnqueuePass(pass);
    }

    private class GIProbePreviewPass : ScriptableRenderPass
    {
        private readonly Settings settings;
        private Camera currentCamera;
        private readonly MaterialPropertyBlock mpb = new MaterialPropertyBlock();

        public GIProbePreviewPass(Settings settings)
        {
            this.settings = settings;
        }

        public void SetCamera(Camera cam)
        {
            currentCamera = cam;
        }

        public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
        {
            if (!DivisionLikeProbeBaker.PreviewEnabled)
                return;

            if (DivisionLikeProbeBaker.PreviewMeshForRendering == null ||
                DivisionLikeProbeBaker.PreviewMaterialForRendering == null ||
                DivisionLikeProbeBaker.PreviewProbeBuffer == null ||
                DivisionLikeProbeBaker.PreviewArgsBuffer == null)
            {
                return;
            }

            CommandBuffer cmd = CommandBufferPool.Get("GI Probe Preview Indirect");

            using (new ProfilingScope(cmd, new ProfilingSampler("GI Probe Preview Indirect")))
            {
                mpb.Clear();
                mpb.SetBuffer("_ProbePreviewBuffer", DivisionLikeProbeBaker.PreviewProbeBuffer);

                // Optional but useful for some pipelines/shader code.
                Matrix4x4 identity = Matrix4x4.identity;
                mpb.SetMatrix("_ObjectToWorld", identity);
                mpb.SetMatrix("_WorldToObject", identity);

                cmd.DrawMeshInstancedIndirect(
                    DivisionLikeProbeBaker.PreviewMeshForRendering,
                    0,
                    DivisionLikeProbeBaker.PreviewMaterialForRendering,
                    0,
                    DivisionLikeProbeBaker.PreviewArgsBuffer,
                    0,
                    mpb
                );
            }

            context.ExecuteCommandBuffer(cmd);
            CommandBufferPool.Release(cmd);
        }
    }
}