using UnityEngine;

// Pure distance accumulator, with no scene queries or per-step allocations.
public struct FootstepStride
{
    private Vector3 previousPosition;
    private float accumulatedDistance;

    public void Reset(Vector3 position)
    {
        previousPosition = position;
        accumulatedDistance = 0;
    }

    public bool Advance(Vector3 position, float spacing, float teleportDistance)
    {
        Vector3 delta = position - previousPosition;
        if (delta.sqrMagnitude > teleportDistance * teleportDistance)
        {
            Reset(position);
            return false;
        }
        delta.y = 0;
        float squared = delta.sqrMagnitude;
        // Ignore tiny crowd/transform jitter; blocked units do not leave marks.
        // Keep the previous sample so genuine slow movement still accumulates.
        if (squared < 0.000025f) return false;
        previousPosition = position;
        accumulatedDistance += Mathf.Sqrt(squared);
        spacing = Mathf.Max(0.05f, spacing);
        if (accumulatedDistance < spacing) return false;
        // Emit at most once per sample. Dropped steps never catch up in a burst.
        accumulatedDistance %= spacing;
        return true;
    }
}
