using UnityEngine;
using System.Collections.Generic;

public class HealthBarManager : MonoBehaviour
{
    // ============================================================
    // SINGLETON
    // ============================================================

    public static HealthBarManager Instance { get; private set; }


    // ============================================================
    // SETTINGS
    // ============================================================

    [Header("Health Bar Settings")]

    [SerializeField]
    private GameObject healthBarPrefab;


    [SerializeField]
    private Transform healthBarContainer;


    // ============================================================
    // INTERNAL DATA
    // ============================================================

    private readonly Dictionary<UnitBehavior, UnitHealthBar> healthBars =
        new Dictionary<UnitBehavior, UnitHealthBar>();


    // ============================================================
    // UNITY
    // ============================================================

    private void Awake()
    {
        if (Instance != null &&
            Instance != this)
        {
            Destroy(gameObject);
            return;
        }


        Instance = this;
    }


    // ============================================================
    // REGISTER
    // ============================================================

    public void RegisterUnit(UnitBehavior unit)
    {
        if (unit == null)
            return;


        if (healthBars.ContainsKey(unit))
            return;


        if (healthBarPrefab == null)
        {
            Debug.LogWarning(
                "HealthBarManager: No health bar prefab assigned.");

            return;
        }


        // --------------------------------------------------------
        // CREATE
        // --------------------------------------------------------

        GameObject instance;


        if (healthBarContainer != null)
        {
            instance =
                Instantiate(
                    healthBarPrefab,
                    healthBarContainer);
        }
        else
        {
            instance =
                Instantiate(
                    healthBarPrefab);
        }


        // --------------------------------------------------------
        // FIND UNIT HEALTH BAR
        // --------------------------------------------------------

        UnitHealthBar healthBar =
            instance.GetComponent<UnitHealthBar>();


        if (healthBar == null)
        {
            Debug.LogError(
                "HealthBarManager: Health bar prefab does not " +
                "contain a UnitHealthBar component.");


            Destroy(instance);

            return;
        }


        // --------------------------------------------------------
        // INITIALIZE
        // --------------------------------------------------------

        healthBar.Initialize(unit);


        // --------------------------------------------------------
        // STORE
        // --------------------------------------------------------

        healthBars.Add(
            unit,
            healthBar);
    }


    // ============================================================
    // UNREGISTER
    // ============================================================

    public void UnregisterUnit(UnitBehavior unit)
    {
        if (unit == null)
            return;


        if (!healthBars.TryGetValue(
                unit,
                out UnitHealthBar healthBar))
        {
            return;
        }


        if (healthBar != null)
        {
            Destroy(
                healthBar.gameObject);
        }


        healthBars.Remove(unit);
    }


    // ============================================================
    // REFRESH
    // ============================================================

    /// <summary>
    /// Refreshes only the health bar belonging to this Unit.
    /// </summary>
    public void RefreshHealthBar(UnitBehavior unit)
    {
        if (unit == null)
            return;


        if (!healthBars.TryGetValue(
                unit,
                out UnitHealthBar healthBar))
        {
            return;
        }


        if (healthBar == null)
        {
            healthBars.Remove(unit);
            return;
        }


        healthBar.Refresh();
    }


    // ============================================================
    // VISIBILITY
    // ============================================================

    public void SetHealthBarVisible(
        UnitBehavior unit,
        bool visible)
    {
        if (unit == null)
            return;


        if (!healthBars.TryGetValue(
                unit,
                out UnitHealthBar healthBar))
        {
            return;
        }


        if (healthBar != null)
        {
            healthBar.gameObject.SetActive(
                visible);
        }
    }


    // ============================================================
    // CLEANUP
    // ============================================================

    private void OnDestroy()
    {
        foreach (UnitHealthBar healthBar
                 in healthBars.Values)
        {
            if (healthBar != null)
            {
                Destroy(
                    healthBar.gameObject);
            }
        }


        healthBars.Clear();


        if (Instance == this)
        {
            Instance = null;
        }
    }
}