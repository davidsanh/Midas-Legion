using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

// Render markers with their original shaders against a depth buffer containing only units.
public class TacticalMarkerRendererFeature : ScriptableRendererFeature
{
    private MarkerPass pass;

    public override void Create()
    {
        pass = new MarkerPass { renderPassEvent = RenderPassEvent.AfterRenderingTransparents };
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        var camera = renderingData.cameraData.camera;
        if ((camera.cameraType == CameraType.Game || camera.cameraType == CameraType.SceneView) &&
            TacticalMarkerVisibility.HasVisibleMarker(camera))
            renderer.EnqueuePass(pass);
    }

    private class MarkerPass : ScriptableRenderPass
    {
        private static readonly List<ShaderTagId> Tags = new List<ShaderTagId>
        {
            new ShaderTagId("UniversalForward"),
            new ShaderTagId("UniversalForwardOnly"),
            new ShaderTagId("SRPDefaultUnlit")
        };
        private static readonly List<ShaderTagId> DepthTags = new List<ShaderTagId>
        {
            new ShaderTagId("DepthOnly"),
            new ShaderTagId("UniversalForward"),
            new ShaderTagId("UniversalForwardOnly"),
            new ShaderTagId("SRPDefaultUnlit")
        };

        private class PassData
        {
            public RendererListHandle renderers;
        }

        private static void CreateRendererList(RenderGraph graph, ref CullingResults culling,
            DrawingSettings drawing, FilteringSettings filtering, RenderStateBlock state,
            ref RendererListHandle handle)
        {
            var tags = new NativeArray<ShaderTagId>(1, Allocator.Temp);
            tags[0] = ShaderTagId.none;
            var states = new NativeArray<RenderStateBlock>(1, Allocator.Temp);
            states[0] = state;
            handle = graph.CreateRendererList(new RendererListParams(culling, drawing, filtering)
            {
                tagValues = tags,
                stateBlocks = states,
                isPassTagName = false
            });
        }
        public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData)
        {
            var resources = frameData.Get<UniversalResourceData>();
            var rendering = frameData.Get<UniversalRenderingData>();
            var camera = frameData.Get<UniversalCameraData>();
            var lights = frameData.Get<UniversalLightData>();

            // Match camera dimensions, MSAA and XR layout, but clear away environment depth.
            var depthDesc = graph.GetTextureDesc(resources.activeDepthTexture);
            depthDesc.name = "Tactical marker unit depth";
            depthDesc.clearBuffer = true;
            var depth = graph.CreateTexture(depthDesc);

            var drawing = RenderingUtils.CreateDrawingSettings(DepthTags, rendering, camera,
                lights, SortingCriteria.CommonOpaque);
            var filtering = new FilteringSettings(RenderQueueRange.opaque, ~(1 << TacticalMarkerRendering.MarkerLayer),
                TacticalMarkerRendering.UnitRenderingLayer);
            var noColor = new RenderTargetBlendState((ColorWriteMask)0);
            var state = new RenderStateBlock(RenderStateMask.Depth | RenderStateMask.Blend | RenderStateMask.Stencil)
            {
                depthState = new DepthState(true, CompareFunction.LessEqual),
                blendState = new BlendState { blendState0 = noColor },
                stencilState = StencilState.defaultValue
            };
            RendererListHandle units = default;
            CreateRendererList(graph, ref rendering.cullResults,
                drawing, filtering, state, ref units);

            using (var builder = graph.AddRasterRenderPass<PassData>("Tactical marker unit depth", out var data))
            {
                data.renderers = units;
                builder.UseRendererList(units);
                builder.SetRenderAttachmentDepth(depth, AccessFlags.Write);
                builder.SetRenderFunc(static (PassData data, RasterGraphContext context) =>
                    context.cmd.DrawRendererList(data.renderers));
            }

            drawing = RenderingUtils.CreateDrawingSettings(Tags, rendering, camera,
                lights, SortingCriteria.CommonTransparent);
            filtering = new FilteringSettings(RenderQueueRange.all, 1 << TacticalMarkerRendering.MarkerLayer);
            state = new RenderStateBlock(RenderStateMask.Depth | RenderStateMask.Stencil)
            {
                depthState = new DepthState(false, CompareFunction.LessEqual),
                stencilState = StencilState.defaultValue
            };
            RendererListHandle markers = default;
            CreateRendererList(graph, ref rendering.cullResults,
                drawing, filtering, state, ref markers);

            using (var builder = graph.AddRasterRenderPass<PassData>("Tactical markers", out var data))
            {
                data.renderers = markers;
                builder.UseRendererList(markers);
                builder.SetRenderAttachment(resources.activeColorTexture, 0, AccessFlags.ReadWrite);
                builder.SetRenderAttachmentDepth(depth, AccessFlags.Read);
                builder.SetRenderFunc(static (PassData data, RasterGraphContext context) =>
                    context.cmd.DrawRendererList(data.renderers));
            }
        }
    }
}


