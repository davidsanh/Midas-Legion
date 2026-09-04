using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Experimental.Rendering;


public class WorldRevealRendererFeature
    : ScriptableRendererFeature
{
    // ============================================================
    // SETTINGS
    // ============================================================

    [Header("World Reveal Shader")]

    [SerializeField]
    private Shader revealShader;


    // ============================================================
    // MAIN COLOR
    // ============================================================

    [Header("Main Color")]

    [SerializeField]
    private Color mainColor =
        new Color(
            0.03f,
            0.05f,
            0.08f,
            1f
        );


    // ============================================================
    // RENDER PASS
    // ============================================================

    [Header("Render Pass")]

    [SerializeField]
    private RenderPassEvent renderPassEvent =
        RenderPassEvent.AfterRenderingPostProcessing;


    private WorldRevealRenderPass renderPass;


    // ============================================================
    // CREATE
    // ============================================================

    public override void Create()
    {
        if (revealShader == null)
        {
            revealShader =
                Shader.Find(
                    "Custom/World Reveal Mask"
                );
        }


        if (revealShader == null)
        {
            Debug.LogError(
                "WORLD REVEAL FEATURE: " +
                "Could not find shader " +
                "'Custom/World Reveal Mask'."
            );

            return;
        }


        renderPass =
            new WorldRevealRenderPass(
                revealShader
            );


        if (renderPass == null)
        {
            Debug.LogError(
                "WORLD REVEAL FEATURE: " +
                "Failed to create World Reveal render pass."
            );

            return;
        }


        renderPass.renderPassEvent =
            renderPassEvent;


        ApplySettings();
    }


    // ============================================================
    // APPLY SETTINGS
    // ============================================================

    private void ApplySettings()
    {
        if (renderPass == null)
        {
            return;
        }


        renderPass.SetSettings(
            mainColor
        );
    }


    // ============================================================
    // ADD RENDER PASSES
    // ============================================================

    public override void AddRenderPasses(
        ScriptableRenderer renderer,
        ref RenderingData renderingData
    )
    {
        if (renderPass == null)
        {
            return;
        }


        ApplySettings();


        renderer.EnqueuePass(
            renderPass
        );
    }


    // ============================================================
    // DISPOSE
    // ============================================================

    protected override void Dispose(
        bool disposing
    )
    {
        if (renderPass != null)
        {
            renderPass.Dispose();

            renderPass =
                null;
        }
    }


    // ============================================================
    // RENDER PASS
    // ============================================================

    private class WorldRevealRenderPass
        : ScriptableRenderPass
    {
        // ========================================================
        // SHADER PROPERTY IDS
        // ========================================================

        private static readonly int MaskTextureID =
            Shader.PropertyToID(
                "_RevealMaskTexture"
            );


        private static readonly int MainColorID =
            Shader.PropertyToID(
                "_MainColor"
            );


        // ========================================================
        // MATERIAL
        // ========================================================

        private Material material;


        // ========================================================
        // SETTINGS
        // ========================================================

        private Color mainColor;


        // ========================================================
        // CONSTRUCTOR
        // ========================================================

        public WorldRevealRenderPass(
            Shader shader
        )
        {
            if (shader == null)
            {
                Debug.LogError(
                    "WORLD REVEAL PASS: " +
                    "Shader is null."
                );

                return;
            }


            material =
                CoreUtils.CreateEngineMaterial(
                    shader
                );


            if (material == null)
            {
                Debug.LogError(
                    "WORLD REVEAL PASS: " +
                    "Failed to create material."
                );
            }
        }


        // ========================================================
        // SET SETTINGS
        // ========================================================

        public void SetSettings(
            Color newMainColor
        )
        {
            mainColor =
                newMainColor;


            ApplyMaterialSettings();
        }


        // ========================================================
        // APPLY MATERIAL SETTINGS
        // ========================================================

        private void ApplyMaterialSettings()
        {
            if (material == null)
            {
                return;
            }


            material.SetColor(
                MainColorID,
                mainColor
            );
        }


        // ========================================================
        // RECORD RENDER GRAPH
        // ========================================================

        public override void RecordRenderGraph(
            RenderGraph renderGraph,
            ContextContainer frameContext
        )
        {
            if (material == null)
            {
                Debug.LogError(
                    "WORLD REVEAL PASS: " +
                    "Material is null."
                );

                return;
            }


            ApplyMaterialSettings();


            // ====================================================
            // RESOURCE DATA
            // ====================================================

            UniversalResourceData resourceData =
                frameContext.Get<
                    UniversalResourceData
                >();


            TextureHandle cameraColor =
                resourceData.activeColorTexture;


            if (!cameraColor.IsValid())
            {
                Debug.LogWarning(
                    "WORLD REVEAL PASS: " +
                    "Camera color is invalid."
                );

                return;
            }


            // ====================================================
            // BACK BUFFER
            // ====================================================

            if (resourceData.isActiveTargetBackBuffer)
            {
                Debug.LogWarning(
                    "WORLD REVEAL PASS: " +
                    "Active target is the back buffer. " +
                    "Skipping World Reveal."
                );

                return;
            }


            // ====================================================
            // CAMERA DATA
            // ====================================================

            UniversalCameraData cameraData =
                frameContext.Get<
                    UniversalCameraData
                >();


            // ====================================================
            // MASK
            // ====================================================

            RenderTextureDescriptor maskDescriptor =
                cameraData.cameraTargetDescriptor;


            maskDescriptor.depthBufferBits =
                0;


            maskDescriptor.msaaSamples =
                1;


            maskDescriptor.graphicsFormat =
                GraphicsFormat.R8_UNorm;


            TextureHandle maskTexture =
                UniversalRenderer.CreateRenderGraphTexture(
                    renderGraph,
                    maskDescriptor,
                    "World Reveal Mask",
                    false
                );


            if (!maskTexture.IsValid())
            {
                Debug.LogError(
                    "WORLD REVEAL PASS: " +
                    "Failed to create mask texture."
                );

                return;
            }


            // ====================================================
            // MASK PASS
            // ====================================================

            using (
                var builder =
                    renderGraph.AddRasterRenderPass<
                        MaskPassData
                    >(
                        "World Reveal Mask",
                        out MaskPassData passData
                    )
            )
            {
                passData.material =
                    material;


                builder.SetRenderAttachment(
                    maskTexture,
                    0,
                    AccessFlags.Write
                );


                builder.AllowPassCulling(
                    false
                );


                builder.SetRenderFunc(
                    (
                        MaskPassData data,
                        RasterGraphContext context
                    ) =>
                    {
                        context.cmd.ClearRenderTarget(
                            false,
                            true,
                            Color.black
                        );


                        WorldRevealRuntime.Render(
                            context.cmd,
                            data.material
                        );
                    }
                );
            }


            // ====================================================
            // FINAL COLOR
            // ====================================================

            RenderTextureDescriptor finalDescriptor =
                cameraData.cameraTargetDescriptor;


            finalDescriptor.depthBufferBits =
                0;


            finalDescriptor.msaaSamples =
                1;


            TextureHandle finalColor =
                UniversalRenderer.CreateRenderGraphTexture(
                    renderGraph,
                    finalDescriptor,
                    "World Reveal Final",
                    false
                );


            if (!finalColor.IsValid())
            {
                Debug.LogError(
                    "WORLD REVEAL PASS: " +
                    "Failed to create final color texture."
                );

                return;
            }


            // ====================================================
            // COMPOSITE PASS
            // ====================================================

            using (
                var builder =
                    renderGraph.AddRasterRenderPass<
                        CompositePassData
                    >(
                        "World Reveal Composite",
                        out CompositePassData passData
                    )
            )
            {
                passData.material =
                    material;


                passData.cameraColor =
                    cameraColor;


                passData.maskTexture =
                    maskTexture;


                builder.UseTexture(
                    cameraColor,
                    AccessFlags.Read
                );


                builder.UseTexture(
                    maskTexture,
                    AccessFlags.Read
                );


                builder.SetRenderAttachment(
                    finalColor,
                    0,
                    AccessFlags.Write
                );


                builder.AllowGlobalStateModification(
                    true
                );


                builder.AllowPassCulling(
                    false
                );


                builder.SetRenderFunc(
                    (
                        CompositePassData data,
                        RasterGraphContext context
                    ) =>
                    {
                        if (data.material == null)
                        {
                            return;
                        }


                        context.cmd.SetGlobalTexture(
                            MaskTextureID,
                            data.maskTexture
                        );


                        Blitter.BlitTexture(
                            context.cmd,
                            data.cameraColor,
                            new Vector4(
                                1f,
                                1f,
                                0f,
                                0f
                            ),
                            data.material,
                            1
                        );
                    }
                );
            }


            // ====================================================
            // FINAL CAMERA COLOR
            // ====================================================

            resourceData.cameraColor =
                finalColor;
        }


        // ========================================================
        // MASK PASS DATA
        // ========================================================

        private class MaskPassData
        {
            public Material material;
        }


        // ========================================================
        // COMPOSITE PASS DATA
        // ========================================================

        private class CompositePassData
        {
            public Material material;

            public TextureHandle cameraColor;

            public TextureHandle maskTexture;
        }


        // ========================================================
        // DISPOSE
        // ========================================================

        public void Dispose()
        {
            if (material != null)
            {
                CoreUtils.Destroy(
                    material
                );

                material =
                    null;
            }
        }
    }
}