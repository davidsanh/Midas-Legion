using UnityEngine;

public class UnitInfoWindow : MonoBehaviour
{
    public static UnitInfoWindow Instance;

    private void Awake()
    {
        Instance = this;
    }

    public void Show(UnitData data)
    {
        gameObject.SetActive(true);

        // Portrait
        // Name
        // Description
        // Damage
        // Health
        // etc...
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }
}