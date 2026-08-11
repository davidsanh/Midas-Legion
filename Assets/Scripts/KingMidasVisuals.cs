using UnityEngine;

public class KingMidasVisuals : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private int idleCount = 3;

    private int currentIdle = -1;

    private static readonly int IdleIndexHash = Animator.StringToHash("IdleIndex");

    public void PickNextIdle()
    {
        int next;

        do
        {
            next = Random.Range(0, idleCount);
        }
        while (next == currentIdle);

        currentIdle = next;

        float blendValue = next / (float)(idleCount - 1);
        animator.SetFloat(IdleIndexHash, blendValue);
    }
}