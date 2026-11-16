using System.Collections.Generic;
using UnityEngine;

public class DamageTextManager : MonoBehaviour
{
    // ============================================================
    // SINGLETON
    // ============================================================

    public static DamageTextManager Instance { get; private set; }


    // ============================================================
    // SETTINGS
    // ============================================================

    [Header("Damage Text")]

    [Tooltip("Prefab containing the DamageText component.")]
    [SerializeField]
    private GameObject damageTextPrefab;


    [Tooltip("UI container where damage numbers are spawned.")]
    [SerializeField]
    private Transform damageTextContainer;


    [Tooltip("Number of damage texts created when the game starts.")]
    [SerializeField]
    private int initialPoolSize = 20;


    [Tooltip(
        "Maximum number of damage texts allowed at once. " +
        "Set to 0 for unlimited expansion."
    )]
    [SerializeField]
    private int maximumPoolSize = 150;

    private struct PendingDamage
    {
        public Vector3 position;
        public Vector3 direction;
        public int amount;
    }
    private readonly Dictionary<Vector3Int, PendingDamage> pendingDamage = new();

    private void LateUpdate()
    {
        foreach (PendingDamage damage in pendingDamage.Values)
            SpawnDamage(damage.position, damage.direction, damage.amount);
        pendingDamage.Clear();
    }


    // ============================================================
    // CAMERA
    // ============================================================

    private Camera mainCamera;


    public Camera MainCamera => mainCamera;


    // ============================================================
    // CONTAINER
    // ============================================================

    private RectTransform damageTextContainerRect;


    public RectTransform DamageTextContainerRect =>
        damageTextContainerRect;


    // ============================================================
    // CANVAS
    // ============================================================

    private Canvas canvas;


    /// <summary>
    /// Camera used for converting screen coordinates into
    /// Canvas local coordinates.
    ///
    /// Screen Space Overlay canvases use null.
    /// Screen Space Camera / World Space canvases use
    /// their assigned world camera.
    /// </summary>
    public Camera CanvasCamera
    {
        get
        {
            if (canvas == null)
                return null;

            if (canvas.renderMode ==
                RenderMode.ScreenSpaceOverlay)
            {
                return null;
            }

            return canvas.worldCamera;
        }
    }


    // ============================================================
    // POOL
    // ============================================================

    private readonly Queue<DamageText> availableDamageTexts =
        new Queue<DamageText>();


    private readonly HashSet<DamageText> activeDamageTexts =
        new HashSet<DamageText>();


    // ============================================================
    // UNITY
    // ============================================================

    private void Awake()
    {
        // --------------------------------------------------------
        // SINGLETON
        // --------------------------------------------------------

        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }


        Instance = this;


        // --------------------------------------------------------
        // CAMERA
        // --------------------------------------------------------

        mainCamera = Camera.main;


        // --------------------------------------------------------
        // CONTAINER
        // --------------------------------------------------------

        if (damageTextContainer != null)
        {
            damageTextContainerRect =
                damageTextContainer.GetComponent<RectTransform>();


            if (damageTextContainerRect == null)
            {
                Debug.LogWarning(
                    "DamageTextManager: Damage Text Container " +
                    "does not have a RectTransform."
                );
            }


            // ----------------------------------------------------
            // FIND CANVAS
            // ----------------------------------------------------

            canvas =
                damageTextContainer.GetComponentInParent<Canvas>();


            if (canvas == null)
            {
                Debug.LogWarning(
                    "DamageTextManager: Damage Text Container " +
                    "is not inside a Canvas."
                );
            }
        }


        // --------------------------------------------------------
        // POOL
        // --------------------------------------------------------

        CreateInitialPool();
    }


    // ============================================================
    // INITIAL POOL
    // ============================================================

    private void CreateInitialPool()
    {
        if (damageTextPrefab == null)
        {
            Debug.LogError(
                "DamageTextManager: No damage text prefab assigned."
            );

            return;
        }


        initialPoolSize =
            Mathf.Max(0, initialPoolSize);


        for (int i = 0; i < initialPoolSize; i++)
        {
            DamageText damageText =
                CreateDamageText();


            if (damageText == null)
                break;


            ReturnToPool(damageText);
        }
    }


    // ============================================================
    // CREATE DAMAGE TEXT
    // ============================================================

    private DamageText CreateDamageText()
    {
        if (damageTextPrefab == null)
            return null;


        GameObject instance;


        if (damageTextContainer != null)
        {
            instance =
                Instantiate(
                    damageTextPrefab,
                    damageTextContainer
                );
        }
        else
        {
            instance =
                Instantiate(
                    damageTextPrefab
                );
        }


        DamageText damageText =
            instance.GetComponent<DamageText>();


        if (damageText == null)
        {
            Debug.LogError(
                "DamageTextManager: Damage text prefab does not " +
                "contain a DamageText component."
            );

            Destroy(instance);

            return null;
        }


        damageText.Initialize(this);


        return damageText;
    }


    // ============================================================
    // SHOW DAMAGE
    // ============================================================

    /// <summary>
    /// Spawns a pooled damage number at a world-space position.
    /// </summary>
    public void ShowDamage(
        Vector3 worldPosition,
        Vector3 hitDirection,
        int damage)
    {
        if (damage <= 0) return;
        if (mainCamera == null) mainCamera = Camera.main;
        if (mainCamera == null) return;
        Vector3 viewport = mainCamera.WorldToViewportPoint(worldPosition);
        if (viewport.z < mainCamera.nearClipPlane || viewport.z > mainCamera.farClipPlane ||
            viewport.x < 0 || viewport.x > 1 || viewport.y < 0 || viewport.y > 1) return;
        Vector3Int key = Vector3Int.FloorToInt(worldPosition * 2f);
        if (pendingDamage.TryGetValue(key, out PendingDamage pending))
        {
            pending.amount += damage;
            pendingDamage[key] = pending;
        }
        else if (pendingDamage.Count < 150)
            pendingDamage.Add(key, new PendingDamage
                { position = worldPosition, direction = hitDirection, amount = damage });
    }

    private void SpawnDamage(Vector3 worldPosition, Vector3 hitDirection, int damage)
    {
        if (damage <= 0)
            return;

        DamageText damageText =
            GetDamageText();

        if (damageText == null)
            return;

        damageText.gameObject.SetActive(true);

        damageText.Play(
            damage,
            worldPosition,
            hitDirection);
    }


    // ============================================================
    // GET FROM POOL
    // ============================================================

    private DamageText GetDamageText()
    {
        if (maximumPoolSize > 0 && activeDamageTexts.Count >= maximumPoolSize)
            return null;
        // --------------------------------------------------------
        // REUSE
        // --------------------------------------------------------

        while (availableDamageTexts.Count > 0)
        {
            DamageText damageText =
                availableDamageTexts.Dequeue();


            if (damageText == null)
                continue;


            activeDamageTexts.Add(damageText);


            return damageText;
        }


        // --------------------------------------------------------
        // MAXIMUM POOL SIZE
        // --------------------------------------------------------

        if (maximumPoolSize > 0 &&
            activeDamageTexts.Count >= maximumPoolSize)
        {
            // ----------------------------------------------------
            // Pool is full.
            //
            // We simply skip this damage number.
            // ----------------------------------------------------

            return null;
        }


        // --------------------------------------------------------
        // EXPAND
        // --------------------------------------------------------

        DamageText newDamageText =
            CreateDamageText();


        if (newDamageText == null)
            return null;


        activeDamageTexts.Add(newDamageText);


        return newDamageText;
    }


    // ============================================================
    // RETURN TO POOL
    // ============================================================

    public void ReturnToPool(
        DamageText damageText)
    {
        if (damageText == null)
            return;


        // --------------------------------------------------------
        // Remove from active collection.
        // --------------------------------------------------------

        activeDamageTexts.Remove(
            damageText
        );


        // --------------------------------------------------------
        // Reset the damage text.
        // --------------------------------------------------------

        damageText.ResetForPool();


        // --------------------------------------------------------
        // Disable.
        // --------------------------------------------------------

        damageText.gameObject.SetActive(false);


        // --------------------------------------------------------
        // Store for reuse.
        // --------------------------------------------------------

        availableDamageTexts.Enqueue(
            damageText
        );
    }


    // ============================================================
    // COUNTERS
    // ============================================================

    public int ActiveDamageTextCount =>
        activeDamageTexts.Count;


    public int AvailableDamageTextCount =>
        availableDamageTexts.Count;


    // ============================================================
    // CLEANUP
    // ============================================================

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}
