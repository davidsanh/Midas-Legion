using UnityEngine;
using UnityEngine.Rendering;

public class WorldRevealMeshRenderer : MonoBehaviour
{
    // ============================================================
    // DATA
    // ============================================================

    private Mesh mesh;

    private int areaID;

    private float reveal;


    // ============================================================
    // STATE
    // ============================================================

    private bool isSetup;


    // ============================================================
    // PROPERTIES
    // ============================================================

    public Mesh Mesh =>
        mesh;


    public int AreaID =>
        areaID;


    public float Reveal =>
        reveal;


    // ============================================================
    // ENABLE
    // ============================================================

    private void OnEnable()
    {
        WorldRevealRuntime.Register(this);

        Debug.Log(
            "WORLD REVEAL ENABLED: " +
            gameObject.name +
            " | Active: " +
            gameObject.activeInHierarchy,
            this
        );
    }


    // ============================================================
    // DISABLE
    // ============================================================

    private void OnDisable()
    {
        WorldRevealRuntime.Unregister(this);

        Debug.LogWarning(
            "WORLD REVEAL DISABLED: " +
            gameObject.name +
            " | Active Self: " +
            gameObject.activeSelf +
            " | Active In Hierarchy: " +
            gameObject.activeInHierarchy,
            this
        );
    }


    // ============================================================
    // DESTROY
    // ============================================================

    private void OnDestroy()
    {
        WorldRevealRuntime.Unregister(this);

        Debug.LogWarning(
            "WORLD REVEAL DESTROYED: " +
            gameObject.name +
            " | Area: " +
            areaID,
            this
        );
    }


    // ============================================================
    // SETUP
    // ============================================================

    public void Setup(
        Mesh sourceMesh,
        int newAreaID
    )
    {
        mesh =
            sourceMesh;

        areaID =
            newAreaID;

        isSetup =
            mesh != null;


        if (!isSetup)
        {
            Debug.LogError(
                "WORLD REVEAL SETUP FAILED: " +
                gameObject.name +
                " has no mesh.",
                this
            );

            return;
        }


        Bounds bounds =
            mesh.bounds;


        Debug.Log(
            "WORLD REVEAL SETUP:\n" +
            "Area: " +
            areaID +
            "\nMesh: " +
            mesh.name +
            "\nVertices: " +
            mesh.vertexCount +
            "\nTriangle Indices: " +
            mesh.triangles.Length +
            "\nTriangles: " +
            (mesh.triangles.Length / 3) +
            "\nBounds: " +
            bounds +
            "\nGameObject: " +
            gameObject.name +
            "\nActive: " +
            gameObject.activeInHierarchy,
            this
        );
    }


    // ============================================================
    // SET REVEAL
    // ============================================================

    public void SetReveal(
        float value
    )
    {
        reveal =
            Mathf.Clamp01(
                value
            );
    }


    // ============================================================
    // RENDER
    // ============================================================

    public void Render(
        RasterCommandBuffer commandBuffer,
        Material material
    )
    {
        if (!isSetup)
        {
            return;
        }


        if (mesh == null)
        {
            Debug.LogWarning(
                "WORLD REVEAL RENDER: " +
                gameObject.name +
                " has NO MESH.",
                this
            );

            return;
        }


        if (material == null)
        {
            Debug.LogError(
                "WORLD REVEAL RENDER: " +
                "Material is NULL.",
                this
            );

            return;
        }


        // --------------------------------------------------------
        // PROPERTY BLOCK
        // --------------------------------------------------------

        MaterialPropertyBlock properties =
            new MaterialPropertyBlock();


        properties.SetFloat(
            "_Reveal",
            reveal
        );


        // --------------------------------------------------------
        // DRAW
        // --------------------------------------------------------
        //
        // Pass 0 of the reveal shader is the MASK pass.
        //
        // The renderer feature is responsible for putting the
        // resulting geometry into the reveal mask texture.
        //
        // --------------------------------------------------------

        commandBuffer.DrawMesh(
            mesh,
            transform.localToWorldMatrix,
            material,
            0,
            0,
            properties
        );
    }
}