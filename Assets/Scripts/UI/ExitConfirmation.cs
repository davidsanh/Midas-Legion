using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Modal exit choices for the persistent top bar.</summary>
public class ExitConfirmation : MonoBehaviour
{
    private UIManager owner;
    private TMP_Text message;
    private Button desktop;
    private Button mainMenu;
    private Button cancel;
    private static readonly Color Gold = new Color(1f, .8f, .5f);

    public static ExitConfirmation Create(Transform parent, UIManager owner)
    {
        var root = Rect("Exit Confirmation", parent, Vector2.zero, Vector2.one);
        root.gameObject.SetActive(false);
        var dialog = root.gameObject.AddComponent<ExitConfirmation>();
        dialog.owner = owner;
        root.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, .65f);
        var window = Rect("Dialog", root, new Vector2(.25f, .33f), new Vector2(.75f, .67f));
        window.gameObject.AddComponent<Image>().color = new Color(.09f, .08f, .065f);
        dialog.message = Label("", window, new Vector2(.05f, .4f), new Vector2(.95f, .93f), 26);
        dialog.desktop = dialog.MakeButton("Desktop", window, .04f, .33f, dialog.ExitToDesktop);
        dialog.mainMenu = dialog.MakeButton("Main Menu", window, .355f, .645f, dialog.ReturnToMainMenu);
        dialog.cancel = dialog.MakeButton("Cancel", window, .67f, .96f, owner.ClosePopup);
        return dialog;
    }

    public void Show(bool inMainMenu)
    {
        message.text = inMainMenu ? "Exit to desktop?" :
            "Where would you like to exit?\n\nAll progress on this level will be lost.";
        desktop.GetComponentInChildren<TMP_Text>().text = inMainMenu ? "Yes" : "Desktop";
        cancel.GetComponentInChildren<TMP_Text>().text = inMainMenu ? "No" : "Cancel";
        mainMenu.gameObject.SetActive(!inMainMenu);
        SetHorizontal(desktop, inMainMenu ? .1f : .04f, inMainMenu ? .46f : .33f);
        SetHorizontal(cancel, inMainMenu ? .54f : .67f, inMainMenu ? .9f : .96f);
        transform.SetAsLastSibling();
        gameObject.SetActive(true);
        // Select the non-destructive action for keyboard/controller navigation.
        cancel.Select();
    }

    private void ReturnToMainMenu()
    {
        if (!Application.CanStreamedLevelBeLoaded("MainMenu"))
        {
            message.text = "Main Menu is unavailable. Add MainMenu to the build scene list.";
            return;
        }
        GameSettings.Save();
        owner.CloseUI();
        Time.timeScale = 1f;
        if (GameSceneManager.Instance != null) GameSceneManager.Instance.LoadScene("MainMenu");
        else SceneManager.LoadScene("MainMenu");
    }

    private void ExitToDesktop()
    {
        GameSettings.Save();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private static void SetHorizontal(Button button, float min, float max)
    {
        var rect = (RectTransform)button.transform;
        rect.anchorMin = new Vector2(min, .1f);
        rect.anchorMax = new Vector2(max, .28f);
    }

    private Button MakeButton(string title, Transform parent, float min, float max,
        UnityEngine.Events.UnityAction action)
    {
        var rect = Rect(title, parent, new Vector2(min, .1f), new Vector2(max, .28f));
        var image = rect.gameObject.AddComponent<Image>();
        image.color = new Color(.25f, .2f, .13f);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);
        Label(title, rect, Vector2.zero, Vector2.one, 22);
        return button;
    }

    private static TMP_Text Label(string text, Transform parent, Vector2 min, Vector2 max, float size)
    {
        var rect = Rect("Label", parent, min, max);
        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = size;
        label.color = Gold;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        return label;
    }

    private static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = 5;
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }
}
