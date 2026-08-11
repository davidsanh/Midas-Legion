using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections;

public class PlacementUIManager : MonoBehaviour
{
    public static PlacementUIManager Instance { get; private set; }

    [Header("Placement Panels")]
    [SerializeField] private GameObject boneguardPlacementPanel;
    [SerializeField] private GameObject gravebowPlacementPanel;
    [SerializeField] private GameObject soulweaverPlacementPanel;

    [Header("Notification Set Up")]
    [SerializeField] private GameObject notificationPopup;
    [SerializeField] private TMP_Text notificationText;
    [SerializeField] private CanvasGroup notificationCanvas;

    [Header("Notification Icon")]
    [SerializeField] private Image notificationImage;
    [SerializeField] private Sprite successSprite;
    [SerializeField] private Sprite errorSprite;
    [SerializeField] private Color successTextColor = Color.green;
    [SerializeField] private Color errorTextColor = Color.red;

    [SerializeField] private float showDuration = 2f;
    [SerializeField] private float fadeSpeed = 5f;

    private Coroutine notificationRoutine;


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

        if (notificationPopup != null)
            notificationPopup.SetActive(false);
    }


    public void ShowPlacement(PlacementState placementState)
    {
        HideAllPanels();

        switch (placementState)
        {
            case PlacementState.PlacingBoneguard:

                if (boneguardPlacementPanel != null)
                    boneguardPlacementPanel.SetActive(true);

                break;

            case PlacementState.PlacingGravebow:

                if (gravebowPlacementPanel != null)
                    gravebowPlacementPanel.SetActive(true);

                break;

            case PlacementState.PlacingSoulweaver:

                if (soulweaverPlacementPanel != null)
                    soulweaverPlacementPanel.SetActive(true);

                break;
        }
    }


    public void HidePlacementUI()
    {
        HideAllPanels();
    }


    private void HideAllPanels()
    {
        if (boneguardPlacementPanel != null)
            boneguardPlacementPanel.SetActive(false);

        if (gravebowPlacementPanel != null)
            gravebowPlacementPanel.SetActive(false);

        if (soulweaverPlacementPanel != null)
            soulweaverPlacementPanel.SetActive(false);
    }


    #region Notifications


    public void ShowSkeletonCreated(string unitName, int cost)
    {
        ShowNotification(
            $"Spent {cost} bones on {unitName}",
            true
        );
    }


    public void ShowInvalidPlacement()
    {
        ShowNotification(
            "Cannot place here",
            false
        );
    }


    public void ShowNotEnoughBones()
    {
        ShowNotification(
            "Not enough bones",
            false
        );
    }


    public void ShowNotification(string message, bool success)
    {
        if (notificationRoutine != null)
            StopCoroutine(notificationRoutine);

        notificationRoutine = StartCoroutine(
            NotificationRoutine(message, success)
        );
    }


    private IEnumerator NotificationRoutine(string message, bool success)
    {
        notificationText.text = message;

        // Change text color based on result
        if (notificationText != null)
        {
            notificationText.color = success ? successTextColor : errorTextColor;
        }

        // Change icon based on result
        if (notificationImage != null)
        {
            notificationImage.sprite = success ? successSprite : errorSprite;
        }


        notificationPopup.SetActive(true);

        notificationCanvas.alpha = 0f;


        while (notificationCanvas.alpha < 1f)
        {
            notificationCanvas.alpha += Time.unscaledDeltaTime * fadeSpeed;
            yield return null;
        }


        yield return new WaitForSecondsRealtime(showDuration);


        while (notificationCanvas.alpha > 0f)
        {
            notificationCanvas.alpha -= Time.unscaledDeltaTime * fadeSpeed;
            yield return null;
        }


        notificationPopup.SetActive(false);
    }


    #endregion
}