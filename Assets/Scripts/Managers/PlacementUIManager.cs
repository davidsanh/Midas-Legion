using UnityEngine;
using UnityEngine.UI;


public class PlacementUIManager : MonoBehaviour
{
    public static PlacementUIManager Instance { get; private set; }


    [Header("Placement Panels")]
    [SerializeField] private GameObject boneguardPlacementPanel;


    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }


        Instance = this;
    }



    private void Start()
    {
        HidePlacementUI();
    }



    public void ShowBoneguardPlacement()
    {
        HideAllPanels();


        if (boneguardPlacementPanel != null)
        {
            boneguardPlacementPanel.SetActive(true);
        }
    }



    public void HidePlacementUI()
    {
        HideAllPanels();
    }



    private void HideAllPanels()
    {
        if (boneguardPlacementPanel != null)
        {
            boneguardPlacementPanel.SetActive(false);
        }
    }
}