using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(
    fileName = "WorldRevealMesh",
    menuName = "Midas/World Reveal Mesh"
)]
public class WorldRevealMeshAsset : ScriptableObject
{
    // ============================================================
    // AREA DATA
    // ============================================================

    [Serializable]
    public class AreaData
    {
        public int areaID;

        public Mesh mesh;
    }


    // ============================================================
    // AREAS
    // ============================================================

    [SerializeField]
    private List<AreaData> areas =
        new List<AreaData>();


    // ============================================================
    // PROPERTIES
    // ============================================================

    public List<AreaData> Areas =>
        areas;


    // ============================================================
    // FIND AREA
    // ============================================================

    public Mesh GetMesh(
        int areaID
    )
    {
        foreach (
            AreaData area
            in areas
        )
        {
            if (
                area.areaID ==
                areaID
            )
            {
                return area.mesh;
            }
        }


        return null;
    }
}