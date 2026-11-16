using UnityEngine;

public static class BloodHitDirection
{
    public static Vector3 Calculate(Vector3 impact, Vector3 normal, Vector3 fallback, bool reflect)
    {
        if (impact.sqrMagnitude < 0.0001f) impact = fallback;
        if (impact.sqrMagnitude < 0.0001f) impact = Vector3.forward;
        impact.Normalize();
        if (reflect && normal.sqrMagnitude > 0.0001f)
        {
            normal.Normalize();
            float dot = Vector3.Dot(impact, normal);
            if (dot < 0) impact -= 2 * dot * normal;
        }
        return impact.normalized;
    }
}
