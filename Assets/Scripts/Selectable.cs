using UnityEngine;

public enum UnitType
{
    // Player Hero
    KingMidas,

    // Skeletons
    Boneguard,
    Gravebow,
    Soulweaver,

    // Enemies
    EnemyGuard
}

public abstract class Selectable : MonoBehaviour
{
    private GameObject highlighted;
    private GameObject selected;
    public float SelectionMarkerRadius { get; private set; }

    public abstract UnitType GetUnitType();

    protected virtual void Awake()
    {
        highlighted = transform.Find("Highlighted")?.gameObject;
        selected = transform.Find("Selected")?.gameObject;

        FitSelectionMarkers();

        TacticalMarkerRendering.ConfigureUnit(gameObject);
        TacticalMarkerRendering.ConfigureMarker(highlighted);
        TacticalMarkerRendering.ConfigureMarker(selected);

        if (highlighted != null)
            highlighted.SetActive(false);

        if (selected != null)
            selected.SetActive(false);
    }

    public virtual void OnHoverEnter()
    {
        if (IsSelected())
            return;

        if (highlighted != null)
        {
            FitSelectionMarkers();
            highlighted.SetActive(true);
        }
    }

    public virtual void OnHoverExit()
    {
        if (highlighted != null)
            highlighted.SetActive(false);
    }

    public virtual void OnSelected()
    {
        OnHoverExit();

        if (selected != null)
        {
            FitSelectionMarkers();
            selected.SetActive(true);
        }

       // UnitUIManager.Instance.ShowUnitUI(this);
    }

    public virtual void SetPreparationMode(bool enabled)
    {
    }

    public virtual void OnDeselected()
    {
        if (selected != null)
            selected.SetActive(false);
    }

    private bool IsSelected()
    {
        return selected != null && selected.activeSelf;
    }

    private void FitSelectionMarkers()
    {
        // Only use the root body collider, never weapon/shield reach or marker bounds.
        float radius;
        Vector3 center = transform.position;
        if (TryGetComponent(out CapsuleCollider capsule))
        {
            Vector3 scale = transform.lossyScale;
            float radialScale = capsule.direction == 0 ? Mathf.Max(Mathf.Abs(scale.y), Mathf.Abs(scale.z))
                : capsule.direction == 2 ? Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y))
                : Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
            radius = capsule.radius * radialScale;
            center = transform.TransformPoint(capsule.center);
        }
        else if (TryGetComponent(out SphereCollider sphere))
        {
            Vector3 scale = transform.lossyScale;
            radius = sphere.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
            center = transform.TransformPoint(sphere.center);
        }
        else if (TryGetComponent(out Collider body) && body.enabled)
        {
            Vector3 extents = body.bounds.extents;
            radius = new Vector2(extents.x, extents.z).magnitude;
            center = body.bounds.center;
        }
        else if (TryGetComponent(out UnityEngine.AI.NavMeshAgent navAgent))
            radius = navAgent.radius * Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.z));
        else return;

        SelectionMarkerRadius = radius * 2.4f;
        FitMarker(highlighted, radius, center);
        FitMarker(selected, radius, center);
    }

    private static void FitMarker(GameObject marker, float radius, Vector3 center)
    {
        if (marker == null || radius <= 0f) return;
        var particle = marker.GetComponent<ParticleSystem>();
        if (particle == null) return;
        float authoredDiameter = particle.main.startSize.constantMax;
        if (authoredDiameter <= 0f) return;

        foreach (var child in marker.GetComponentsInChildren<ParticleSystem>(true))
        {
            var main = child.main;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        }
        float size = radius * 2f * 2.4f / authoredDiameter;
        Vector3 parentScale = marker.transform.parent.lossyScale;
        marker.transform.localScale = new Vector3(
            size / Mathf.Max(.0001f, Mathf.Abs(parentScale.x)),
            size / Mathf.Max(.0001f, Mathf.Abs(parentScale.y)),
            size / Mathf.Max(.0001f, Mathf.Abs(parentScale.z)));
        Vector3 position = marker.transform.position;
        marker.transform.position = new Vector3(center.x, position.y, center.z);
    }
}
