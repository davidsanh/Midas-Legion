using UnityEngine;

// One callback component for the shared system, never one per droplet.
public sealed class BloodParticleCollision : MonoBehaviour
{
    public BloodVFXManager owner;
    private void OnParticleCollision(GameObject other)
    {
        if (owner != null) owner.ReceiveParticleCollisions(other);
    }
}
