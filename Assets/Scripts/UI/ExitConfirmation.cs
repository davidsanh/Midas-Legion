using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class ExitConfirmation : MonoBehaviour
{
    [SerializeField] private TMP_Text message;
    [SerializeField] private string mainMenuUnavailableMessage =
        "Main Menu is unavailable. Add MainMenu to the build scene list.";

    private string originalMessage;

    private void OnEnable()
    {
        if (message != null)
            originalMessage = message.text;
    }

    private void OnDisable()
    {
        if (message != null)
            message.text = originalMessage;
    }

    public void ReturnToMainMenu()
    {
        if (!Application.CanStreamedLevelBeLoaded("MainMenu"))
        {
            if (message != null)
                message.text = mainMenuUnavailableMessage;
            return;
        }
        GameOptions.Save();
        UIManager.Instance?.CloseUI();
        Time.timeScale = 1f;
        if (GameSceneManager.Instance != null) GameSceneManager.Instance.LoadScene("MainMenu");
        else SceneManager.LoadScene("MainMenu");
    }

    public void ExitToDesktop()
    {
        GameOptions.Save();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
