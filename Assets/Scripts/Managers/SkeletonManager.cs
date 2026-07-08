using System.Collections.Generic;
using UnityEngine;

public class SkeletonManager : MonoBehaviour
{
    public static SkeletonManager Instance { get; private set; }

    [Header("Performance")]
    [SerializeField] private int skeletonsPerFrame = 20;

    private readonly List<Skeleton> skeletons = new();

    private int currentIndex;


    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }


    private void Update()
    {
        if (skeletons.Count == 0)
            return;


        int updates = Mathf.Min(skeletonsPerFrame, skeletons.Count);


        for (int i = 0; i < updates; i++)
        {
            if (currentIndex >= skeletons.Count)
                currentIndex = 0;


            Skeleton skeleton = skeletons[currentIndex];


            if (skeleton != null)
            {
                skeleton.TickAI();
            }


            currentIndex++;
        }
    }


    public void RegisterSkeleton(Skeleton skeleton)
    {
        if (!skeletons.Contains(skeleton))
        {
            skeletons.Add(skeleton);
        }
    }


    public void UnregisterSkeleton(Skeleton skeleton)
    {
        skeletons.Remove(skeleton);
    }

    public void SetPreparationMode(bool enabled)
    {
        foreach (Skeleton skeleton in skeletons)
        {
            if (skeleton != null)
            {
                skeleton.SetPreparationMode(enabled);
            }
        }
    }

    public void MoveAllSkeletons(Vector3 destination)
    {
        foreach (Skeleton skeleton in skeletons)
        {
            if (skeleton != null)
            {
                skeleton.MoveToObjective(destination);
            }
        }
    }
}