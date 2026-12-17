using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public class YHeightWorldRendererFeature : ScriptableRendererFeature
{
    private const string MainMenuScene = "MainMenu";
    public static float FogStartY { get; private set; } = 1f;
    [SerializeField]
    private Material material;

    [SerializeField]
    private RenderPassEvent renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;

    private YHeightWorldRenderPass renderPass;

    public override void Create()
    {
        UpdateFogHeight();
        renderPass = new YHeightWorldRenderPass(material);
        renderPass.renderPassEvent = renderPassEvent;
    }

    public override void AddRenderPasses(
        ScriptableRenderer renderer,
        ref RenderingData renderingData)
    {
        var cameraData = renderingData.cameraData;
        if (material == null || cameraData.cameraType == CameraType.Preview ||
            SceneManager.GetActiveScene().name == MainMenuScene ||
            cameraData.camera.gameObject.scene.name == MainMenuScene)
            return;

        UpdateFogHeight();
        renderer.EnqueuePass(renderPass);
    }

    private void UpdateFogHeight()
    {
        if (material != null && material.HasProperty("_FadeStartY"))
            FogStartY = material.GetFloat("_FadeStartY");
    }

    protected override void Dispose(bool disposing)
    {
        renderPass = null;
    }

    private class YHeightWorldRenderPass : ScriptableRenderPass
    {
        private readonly Material material;

        private class PassData
        {
            public TextureHandle source;
            public Material material;
        }

        public YHeightWorldRenderPass(Material material)
        {
            this.material = material;
            ConfigureInput(ScriptableRenderPassInput.Depth);
            requiresIntermediateTexture = true;

            profilingSampler =
                new ProfilingSampler("Y Height World");
        }

        public override void RecordRenderGraph(
            RenderGraph renderGraph,
            ContextContainer frameData)
        {
            if (material == null)
                return;

            UniversalResourceData resourceData =
                frameData.Get<UniversalResourceData>();

            TextureHandle source =
                resourceData.activeColorTexture;

            if (!source.IsValid() || !resourceData.cameraDepthTexture.IsValid() || resourceData.isActiveTargetBackBuffer)
                return;

            TextureDesc sourceDesc =
                renderGraph.GetTextureDesc(source);

            sourceDesc.name = "Y Height World";

            TextureHandle destination =
                renderGraph.CreateTexture(sourceDesc);

            using (var builder =
                renderGraph.AddRasterRenderPass<PassData>(
                    "Y Height World",
                    out var passData,
                    profilingSampler))
            {
                passData.source = source;
                passData.material = material;

                builder.UseTexture(
                    source,
                    AccessFlags.Read
                );
                // Keep the sampled scene depth alive until this pass executes.
                builder.UseTexture(resourceData.cameraDepthTexture, AccessFlags.Read);

                builder.SetRenderAttachment(
                    destination,
                    0,
                    AccessFlags.Write
                );

                builder.SetRenderFunc(
                    static (PassData data, RasterGraphContext context) =>
                    {
                        Blitter.BlitTexture(
                            context.cmd,
                            data.source,
                            new Vector4(1, 1, 0, 0),
                            data.material,
                            0
                        );
                    }
                );
            }

            resourceData.cameraColor =
                destination;
        }
    }
}
