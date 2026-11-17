using UnityEngine;
using UnityEngine.InputSystem;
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

    private RectTransform sharedContainer;
    private Canvas sharedCanvas;
    private CanvasGroup visibilityGroup;
    public bool HealthBarsVisible { get; private set; }
    private Camera mainCamera;
    private readonly List<UnitBehavior> staleUnits = new();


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
        GameOptions.Initialize();
        CreateSharedCanvas();
        SetHealthBarsVisible(GameOptions.Current.alwaysShowHealthbars);
    }

    private void CreateSharedCanvas()
    {
        Canvas parentCanvas = healthBarContainer != null
            ? healthBarContainer.GetComponentInParent<Canvas>() : null;
        GameObject container = new GameObject("Unit Health Bars", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
        visibilityGroup = container.GetComponent<CanvasGroup>();
        visibilityGroup.interactable = false;
        visibilityGroup.blocksRaycasts = false;
        sharedContainer = (RectTransform)container.transform;
        sharedContainer.SetParent(healthBarContainer, false);
        sharedContainer.anchorMin = Vector2.zero;
        sharedContainer.anchorMax = Vector2.one;
        sharedContainer.offsetMin = Vector2.zero;
        sharedContainer.offsetMax = Vector2.zero;

        Canvas canvas = container.GetComponent<Canvas>();
        sharedCanvas = canvas;
        if (parentCanvas == null)
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingLayerID = parentCanvas != null ? parentCanvas.sortingLayerID : 0;
        canvas.sortingOrder = parentCanvas != null
            ? Mathf.Max(short.MinValue, parentCanvas.sortingOrder - 1) : -100;
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame)
            ToggleHealthBars();
    }

    public void ToggleHealthBars()
    {
        SetHealthBarsVisible(!HealthBarsVisible);
    }

    public void SetHealthBarsVisible(bool visible)
    {
        HealthBarsVisible = visible;
        if (visibilityGroup != null)
            visibilityGroup.alpha = HealthBarsVisible ? 1f : 0f;
    }

    private void LateUpdate()
    {
        if (sharedCanvas == null)
            return;
        if (mainCamera == null)
            mainCamera = Camera.main;

        Canvas rootCanvas = sharedCanvas.rootCanvas;
        Camera uiCamera = rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null : rootCanvas.worldCamera;
        staleUnits.Clear();
        foreach (var entry in healthBars)
        {
            if (entry.Key == null || entry.Value == null)
            {
                if (entry.Value != null)
                    Destroy(entry.Value.gameObject);
                staleUnits.Add(entry.Key);
                continue;
            }
            entry.Value.Tick(mainCamera, sharedContainer, uiCamera);
        }
        foreach (UnitBehavior unit in staleUnits)
            healthBars.Remove(unit);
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


        if (sharedContainer != null)
        {
            instance =
                Instantiate(
                    healthBarPrefab,
                    sharedContainer);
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

        if (sharedContainer != null)
            Destroy(sharedContainer.gameObject);


        if (Instance == this)
        {
            Instance = null;
        }
    }
}
