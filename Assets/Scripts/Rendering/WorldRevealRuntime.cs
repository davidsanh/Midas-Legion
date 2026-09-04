using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public static class WorldRevealRuntime
{
    // ============================================================
    // REGISTERED RENDERERS
    // ============================================================

    private static readonly List<
        WorldRevealMeshRenderer
    > renderers =
        new List<
            WorldRevealMeshRenderer
        >();


    // ============================================================
    // REGISTER
    // ============================================================

    public static void Register(
        WorldRevealMeshRenderer renderer
    )
    {
        if (renderer == null)
        {
            return;
        }


        if (!renderers.Contains(renderer))
        {
            renderers.Add(renderer);

            Debug.Log(
                "WORLD REVEAL REGISTERED: " +
                renderer.gameObject.name +
                " | Total: " +
                renderers.Count
            );
        }
    }


    // ============================================================
    // UNREGISTER
    // ============================================================

    public static void Unregister(
        WorldRevealMeshRenderer renderer
    )
    {
        if (renderer == null)
        {
            return;
        }


        renderers.Remove(
            renderer
        );


        Debug.Log(
            "WORLD REVEAL UNREGISTERED | Total: " +
            renderers.Count
        );
    }


    // ============================================================
    // RENDER
    // ============================================================

    public static void Render(
        RasterCommandBuffer commandBuffer,
        Material material
    )
    {
        for (
            int i = 0;
            i < renderers.Count;
            i++
        )
        {
            WorldRevealMeshRenderer renderer =
                renderers[i];


            if (renderer == null)
            {
                continue;
            }


            renderer.Render(
                commandBuffer,
                material
            );
        }
    }
}