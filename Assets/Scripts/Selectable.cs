using UnityEngine;

public enum UnitType
{
    KingMidas,
    Boneguard,
    Gravebow,
    Soulweaver
}

public abstract class Selectable : MonoBehaviour
{
    [Header("Selection Visuals")]
    [SerializeField] private GameObject highlighted;
    [SerializeField] private GameObject selected;

    public abstract UnitType GetUnitType();

    protected virtual void Awake()
    {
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

        UnitUIManager.Instance.ShowUnitUI(this);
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