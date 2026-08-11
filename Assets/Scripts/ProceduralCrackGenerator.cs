using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ProceduralCrackGenerator : MonoBehaviour
{
    [Header("Generation")]
    public int segments = 12;

    public float segmentLength = 1f;

    public float segmentWidth = 0.35f;

    public int subdivisions = 3;

    [Header("Randomness")]

    [Range(0, 1)]
    public float lengthRandomizer = .15f;

    [Range(0, 1)]
    public float widthRandomizer = .2f;

    public float randomAngle = 35;

    public float minHeight = -.15f;

    public float maxHeight = .25f;

    [Header("Growth")]

    public float segmentDelay = .1f;

    [Range(0, 1)]
    public float delayRandomizer = .3f;

    private bool initialized = false;

    [Header("Visual")]

    public Material crackMaterial;

    private readonly List<Vector3> points =
        new List<Vector3>();

    private readonly List<Vector3> vertices =
        new List<Vector3>();

    private readonly List<int> triangles =
        new List<int>();

    private Mesh mesh;

    private GameObject meshObject;

    private Vector3 startDirection;

    bool generating;

    private Transform originalParent;

    private bool baked = false;

    private readonly List<Vector2> uvs =
    new List<Vector2>();

    public bool IsGenerating()
    {
        return generating;
    }

    [Header("Branching")]

    public ProceduralCrackGenerator branchPrefab;

    [Range(0f, 1f)]
    public float branchChance = 0.35f;

    [Range(0f, 1f)]
    public float branchChanceMultiplier = 0.6f;

    public int maxBranchDepth = 3;

    [HideInInspector]
    public int currentDepth = 0;

    public float branchAngle = 50f;

    public int minimumSegmentBeforeBranch = 2;

    public int maximumSegmentBeforeBranch = 999;

    private bool hasSpawnedBranch = false;

    public void Initialize(Vector3 position, Vector3 direction)
    {
        if (initialized)
            return;

        initialized = true;

        originalParent = transform.parent;

        transform.position = position;

        startDirection = direction.normalized;

        Generate();
    }

    void Start()
    {
        if (currentDepth == 0)
        {
            Initialize(
                transform.position,
                transform.forward
            );
        }
    }


    public void Generate()
    {
        generating = true;

        Clear();

        GeneratePoints();

        CreateMeshObject();

        StartCoroutine(GrowRoutine());
    }

    void GeneratePoints()
    {
        points.Clear();

        Vector3 current = Vector3.zero;

        Vector3 direction = startDirection;

        points.Add(current);

        for (int i = 0; i < segments; i++)
        {
            direction =
                Quaternion.Euler(
                    0,
                    Random.Range(
                        -randomAngle,
                        randomAngle
                    ),
                    0
                ) * direction;

            float length =
                segmentLength *
                Random.Range(
                    1 - lengthRandomizer,
                    1 + lengthRandomizer
                );

            current += direction * length;

            points.Add(current);
        }
    }

    void CreateMeshObject()
    {
        Transform oldMesh =
            transform.Find("Crack Mesh");

        if (oldMesh != null)
            Destroy(oldMesh.gameObject);


        meshObject =
            new GameObject("Crack Mesh");

        meshObject.transform.SetParent(
            transform,
            false
        );

        MeshFilter filter =
            meshObject.AddComponent<MeshFilter>();

        MeshRenderer renderer =
            meshObject.AddComponent<MeshRenderer>();

        mesh =
            new Mesh();

        filter.mesh = mesh;

        renderer.material = crackMaterial;
    }

    IEnumerator GrowRoutine()
    {
        for (int i = 0; i < points.Count - 1; i++)
        {
            AddSegment(i);

            UpdateMesh();

            TrySpawnBranch(i);

            float delay =
                segmentDelay *
                Random.Range(
                    1 - delayRandomizer,
                    1 + delayRandomizer
                );

            yield return new WaitForSeconds(delay);
        }

        generating = false;

        if (currentDepth == 0)
        {
            StartCoroutine(WaitForBranchesAndBake());
        }
    }

    IEnumerator WaitForBranchesAndBake()
    {
        yield return new WaitForSeconds(1f);

        ProceduralCrackGenerator[] children =
            GetComponentsInChildren<ProceduralCrackGenerator>();

        foreach (ProceduralCrackGenerator child in children)
        {
            if (child == this)
                continue;

            while (child.IsGenerating())
            {
                yield return null;
            }
        }

        BakeCrack();
    }

    void BakeCrack()
    {
        if (baked)
            return;

        baked = true;


        MeshFilter[] filters =
            GetComponentsInChildren<MeshFilter>();


        List<CombineInstance> combines =
            new List<CombineInstance>();


        foreach (MeshFilter filter in filters)
        {
            if (filter.sharedMesh == null)
                continue;


            CombineInstance combine =
                new CombineInstance();

            combine.mesh =
                filter.sharedMesh;


            combine.transform =
                filter.transform.localToWorldMatrix;


            combines.Add(combine);
        }


        Mesh finalMesh =
            new Mesh();

        finalMesh.name =
            "Baked Crack";


        finalMesh.CombineMeshes(
            combines.ToArray()
        );


        GameObject bakedObject =
            new GameObject("Midas Crack");

        bakedObject.transform.SetParent(
            originalParent,
            true
        );


        MeshFilter finalFilter =
            bakedObject.AddComponent<MeshFilter>();


        MeshRenderer finalRenderer =
            bakedObject.AddComponent<MeshRenderer>();


        finalFilter.sharedMesh =
            finalMesh;


        finalRenderer.material =
            crackMaterial;


        bakedObject.transform.position =
            Vector3.zero;


        DestroyGenerators();
    }

    void DestroyGenerators()
    {
        ProceduralCrackGenerator[] generators =
            GetComponentsInChildren<ProceduralCrackGenerator>();


        foreach (ProceduralCrackGenerator generator in generators)
        {
            Destroy(generator.gameObject);
        }
    }

    void TrySpawnBranch(int segmentIndex)
    {
        if (hasSpawnedBranch)
            return;

        if (branchPrefab == null)
            return;

        if (currentDepth >= maxBranchDepth)
            return;

        if (segmentIndex < minimumSegmentBeforeBranch)
            return;

        if (segmentIndex > maximumSegmentBeforeBranch)
            return;

        if (Random.value > branchChance)
            return;

        SpawnBranch(segmentIndex);

        hasSpawnedBranch = true;
    }

    void SpawnBranch(int segmentIndex)
    {
        Vector3 spawnPosition =
            transform.TransformPoint(points[segmentIndex + 1]);

        Vector3 parentDirection =
            (
            transform.TransformPoint(points[segmentIndex + 1]) -
            transform.TransformPoint(points[segmentIndex])
            ).normalized;


        Vector3 newDirection =
            Quaternion.Euler(
                0,
                Random.Range(-branchAngle, branchAngle),
                0
            ) * parentDirection;


        ProceduralCrackGenerator child =
            Instantiate(
                branchPrefab,
                spawnPosition,
                Quaternion.identity,
                transform
            );


        CopySettings(child);

        child.currentDepth =
            currentDepth + 1;

        child.branchChance =
            branchChance * branchChanceMultiplier;


        child.Initialize(
            spawnPosition,
            newDirection
        );
    }

    void CopySettings(ProceduralCrackGenerator child)
    {
        child.branchPrefab = branchPrefab;

        child.crackMaterial = crackMaterial;

        child.segmentLength = segmentLength;

        child.segmentWidth = segmentWidth;

        child.segments = segments;

        child.subdivisions = subdivisions;

        child.randomAngle = randomAngle;

        child.lengthRandomizer = lengthRandomizer;

        child.widthRandomizer = widthRandomizer;

        child.minHeight = minHeight;

        child.maxHeight = maxHeight;

        child.segmentDelay = segmentDelay;

        child.delayRandomizer = delayRandomizer;

        child.branchAngle = branchAngle;

        child.maxBranchDepth = maxBranchDepth;

        child.branchChanceMultiplier = branchChanceMultiplier;

        child.minimumSegmentBeforeBranch = minimumSegmentBeforeBranch;

        child.maximumSegmentBeforeBranch = maximumSegmentBeforeBranch;
    }

    void AddSegment(int index)
    {
        Vector3 start =
            points[index];

        Vector3 end =
            points[index + 1];

        Vector3 direction =
            (end - start).normalized;

        Vector3 side =
            Vector3.Cross(
                Vector3.up,
                direction
            ).normalized;

        float width =
            segmentWidth *
            Random.Range(
                1 - widthRandomizer,
                1 + widthRandomizer
            );

        int startVertex =
            vertices.Count;

        for (int i = 0; i <= subdivisions; i++)
        {
            float t =
                (float)i /
                subdivisions;

            Vector3 center =
                Vector3.Lerp(
                    start,
                    end,
                    t
                );

            center.y +=
                Random.Range(
                    minHeight,
                    maxHeight
                );

            vertices.Add(
                center -
                side * width
            );

            vertices.Add(
                center +
                side * width
            );


            // UVs
            uvs.Add(
                new Vector2(
                    0,
                    (float)i / subdivisions
                )
            );

            uvs.Add(
                new Vector2(
                    1,
                    (float)i / subdivisions
                )
            );
        }

        if (index == 0)
            return;

        int previous =
            startVertex -
            ((subdivisions + 1) * 2);

        for (int i = 0; i < subdivisions; i++)
        {
            int a =
                previous + i * 2;

            int b =
                previous + i * 2 + 1;

            int c =
                startVertex + i * 2;

            int d =
                startVertex + i * 2 + 1;

            int e =
                startVertex + i * 2 + 2;

            int f =
                startVertex + i * 2 + 3;

            triangles.Add(a);
            triangles.Add(c);
            triangles.Add(d);

            triangles.Add(a);
            triangles.Add(d);
            triangles.Add(b);

            triangles.Add(c);
            triangles.Add(e);
            triangles.Add(f);

            triangles.Add(c);
            triangles.Add(f);
            triangles.Add(d);
        }
    }

    void UpdateMesh()
    {
        mesh.Clear();

        mesh.SetVertices(vertices);

        mesh.SetUVs(
            0,
            uvs
        );

        mesh.SetTriangles(
            triangles,
            0
        );

        mesh.RecalculateNormals();

        mesh.RecalculateBounds();
    }

    public void Clear()
    {
        StopAllCoroutines();

        uvs.Clear();

        points.Clear();

        vertices.Clear();

        triangles.Clear();

        if (meshObject != null)
            Destroy(meshObject);
    }
}

