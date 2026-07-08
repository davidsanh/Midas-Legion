using UnityEngine;

public class UnitUIManager : MonoBehaviour
{
    public static UnitUIManager Instance;

    [Header("Panels")]
    [SerializeField] private BoneguardUI boneguardPanel;

    private void Awake()
    {
        Instance = this;
        HideAllPanels();
    }

    public void ShowUnitUI(Selectable unit)
    {
        HideAllPanels();

        switch (unit.GetUnitType())
        {
            case UnitType.Boneguard:
                boneguardPanel.gameObject.SetActive(true);
                Boneguard boneguard = unit as Boneguard;
                boneguardPanel.UpdateUI(boneguard);
               break;
        }
    }

    public void HideAllPanels()
    {
        boneguardPanel.gameObject.SetActive(false);
    }
}