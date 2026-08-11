using System;
using UnityEngine;

public enum GameState
{
    Preparation,
    Battle,
    Victory,
    Defeat
}

public class GameStateManager : MonoBehaviour
{
    public static GameStateManager Instance { get; private set; }

    public GameState CurrentState { get; private set; }

    public static event Action<GameState> OnGameStateChanged;


    [Header("Battle Settings")]
    public Transform objectivePoint;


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
        StartPreparation();
    }



    public void StartPreparation()
    {
        CurrentState = GameState.Preparation;


        OnGameStateChanged?.Invoke(CurrentState);
    }



    public void StartBattle()
    {
        CurrentState = GameState.Battle;


        OnGameStateChanged?.Invoke(CurrentState);


        UnitManager.Instance.SetPreparationMode(false);
    }
}