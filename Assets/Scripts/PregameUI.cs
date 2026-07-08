using UnityEngine;

public class PregameUI : MonoBehaviour
{
    private void OnEnable()
    {
        GameStateManager.OnGameStateChanged += GameStateChanged;
    }


    private void OnDisable()
    {
        GameStateManager.OnGameStateChanged -= GameStateChanged;
    }


    private void GameStateChanged(GameState state)
    {
        if (state == GameState.Battle)
        {
            gameObject.SetActive(false);
        }
    }
}