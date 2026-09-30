using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;

public class UIBlurRendererFeature : ScriptableRendererFeature
{
    [Header("Blur")]
    [SerializeField] private Shader blurShader;

    [Range(0.25f, 1f)]
    [SerializeField] private float resolutionScale = 0.5f;

    [Range(0f, 10f)]
    [SerializeField] private float blurStrength = 3f;

    private Material blurMaterial;
    private UIBlurRenderPass blurPass;

    public static bool IsBlurActive
    {
        get;
        private set;
    }

    private static float globalBlurStrength = 3f;

    public static void SetBlurActive(bool active)
    {
        IsBlurActive = active;
    }

    public static void SetBlurStrength(float strength)
    {
        globalBlurStrength =
            Mathf.Clamp(
                strength,
                0f,
                10f
            );
    }

    public override void Create()
    {
        if (blurShader == null)
        {
            blurShader =
                Shader.Find(
                    "Midas/UI Blur"
                );
        }

        if (blurShader == null)
        {
            return;
        }

        if (blurMaterial != null)
        {
            CoreUtils.Destroy(
                blurMaterial
            );
        }

        blurMaterial =
            CoreUtils.CreateEngineMaterial(
                blurShader
            );

        globalBlurStrength =
            blurStrength;

        blurPass =
            new UIBlurRenderPass(
                blurMaterial,
                resolutionScale,
                blurStrength
            );

        blurPass.renderPassEvent =
            RenderPassEvent.AfterRenderingPostProcessing;
    }

    public override void AddRenderPasses(
        ScriptableRenderer renderer,
        ref RenderingData renderingData)
    {
        if (!IsBlurActive)
        {
            return;
        }

        if (blurPass == null)
        {
            return;
        }

        if (blurMaterial == null)
        {
            return;
        }

        blurPass.SetBlurStrength(
            globalBlurStrength
        );

        renderer.EnqueuePass(
            blurPass
        );
    }

    protected override void Dispose(
        bool disposing)
    {
        if (blurPass != null)
        {
            blurPass.Dispose();
            blurPass = null;
        }

        if (blurMaterial != null)
        {
            CoreUtils.Destroy(
                blurMaterial
            );

            blurMaterial = null;
        }
    }

    private class UIBlurRenderPass :
        ScriptableRenderPass
    {
        private readonly Material material;
        private readonly float resolutionScale;

        private float blurRadius;

        private static readonly int BlurDirectionID =
            Shader.PropertyToID(
                "_BlurDirection"
            );

        private static readonly int BlurRadiusID =
            Shader.PropertyToID(
                "_BlurRadius"
            );

        private static readonly int GlobalBlurTextureID =
            Shader.PropertyToID(
                "_MidasUIBlurTexture"
            );

        private class GlobalTexturePassData
        {
            public TextureHandle texture;
        }

        public UIBlurRenderPass(
            Material material,
            float resolutionScale,
            float blurRadius)
        {
            this.material =
                material;

            this.resolutionScale =
                resolutionScale;

            this.blurRadius =
                blurRadius;
        }

        public void SetBlurStrength(
            float strength)
        {
            blurRadius =
                Mathf.Clamp(
                    strength,
                    0f,
                    10f
                );
        }

        public override void RecordRenderGraph(
            RenderGraph renderGraph,
            ContextContainer frameData)
        {
            UniversalResourceData resourceData =
                frameData.Get<UniversalResourceData>();

            UniversalCameraData cameraData =
                frameData.Get<UniversalCameraData>();

            if (resourceData.isActiveTargetBackBuffer)
            {
                return;
            }

            TextureHandle source =
                resourceData.activeColorTexture;

            if (!source.IsValid())
            {
                return;
            }

            RenderTextureDescriptor descriptor =
                cameraData.cameraTargetDescriptor;

            descriptor.width =
                Mathf.Max(
                    1,
                    Mathf.RoundToInt(
                        descriptor.width *
                        resolutionScale
                    )
                );

            descriptor.height =
                Mathf.Max(
                    1,
                    Mathf.RoundToInt(
                        descriptor.height *
                        resolutionScale
                    )
                );

            descriptor.depthBufferBits =
                0;

            descriptor.msaaSamples =
                1;

            TextureHandle horizontalTexture =
                UniversalRenderer.CreateRenderGraphTexture(
                    renderGraph,
                    descriptor,
                    "Midas UI Blur Horizontal",
                    false
                );

            TextureHandle verticalTexture =
                UniversalRenderer.CreateRenderGraphTexture(
                    renderGraph,
                    descriptor,
                    "Midas UI Blur Vertical",
                    false
                );

            AddHorizontalBlur(
                renderGraph,
                source,
                horizontalTexture,
                descriptor.width
            );

            AddVerticalBlur(
                renderGraph,
                horizontalTexture,
                verticalTexture,
                descriptor.height
            );

            PublishBlurTexture(
                renderGraph,
                verticalTexture
            );
        }

        private void AddHorizontalBlur(
            RenderGraph renderGraph,
            TextureHandle source,
            TextureHandle destination,
            int width)
        {
            material.SetVector(
                BlurDirectionID,
                new Vector4(
                    1f /
                    Mathf.Max(
                        width,
                        1
                    ),
                    0f,
                    0f,
                    0f
                )
            );

            material.SetFloat(
                BlurRadiusID,
                blurRadius
            );

            var blitParameters =
                new RenderGraphUtils.BlitMaterialParameters(
                    source,
                    destination,
                    material,
                    0
                );

            renderGraph.AddBlitPass(
                blitParameters,
                "Midas UI Horizontal Blur"
            );
        }

        private void AddVerticalBlur(
            RenderGraph renderGraph,
            TextureHandle source,
            TextureHandle destination,
            int height)
        {
            material.SetVector(
                BlurDirectionID,
                new Vector4(
                    0f,
                    1f /
                    Mathf.Max(
                        height,
                        1
                    ),
                    0f,
                    0f
                )
            );

            material.SetFloat(
                BlurRadiusID,
                blurRadius
            );

            var blitParameters =
                new RenderGraphUtils.BlitMaterialParameters(
                    source,
                    destination,
                    material,
                    0
                );

            renderGraph.AddBlitPass(
                blitParameters,
                "Midas UI Vertical Blur"
            );
        }

        private void PublishBlurTexture(
            RenderGraph renderGraph,
            TextureHandle texture)
        {
            using (
                var builder =
                    renderGraph.AddRasterRenderPass<GlobalTexturePassData>(
                        "Publish Midas UI Blur Texture",
                        out var passData
                    )
            )
            {
                passData.texture =
                    texture;

                builder.UseTexture(
                    texture,
                    AccessFlags.Read
                );

                builder.SetGlobalTextureAfterPass(
                    texture,
                    GlobalBlurTextureID
                );

                builder.AllowPassCulling(
                    false
                );

                builder.SetRenderFunc(
                    static (
                        GlobalTexturePassData data,
                        RasterGraphContext context
                    ) =>
                    {
                    }
                );
            }
        }

        public void Dispose()
        {
        }
    }
}