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

    public abstract UnitType GetUnitType();

    protected virtual void Awake()
    {
        highlighted = transform.Find("Highlighted")?.gameObject;
        selected = transform.Find("Selected")?.gameObject;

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
            highlighted.SetActive(true);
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
            selected.SetActive(true);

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
}
