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

    [Header("Chapter Progress")]
    [SerializeField] private int chapterNumber = -1;
    [SerializeField, Min(0)] private int chapterPartNumber;

    [Header("Battle Settings")]
    [SerializeField] private bool winOnLastEnemyDeath;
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
        if (chapterNumber >= 0)
            ChapterProgress.RecordCurrentLevel(chapterNumber, chapterPartNumber);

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

    public void OnEnemyKilled()
    {
        if (!winOnLastEnemyDeath || CurrentState != GameState.Battle || UnitManager.Instance == null)
            return;

        foreach (var unit in UnitManager.Instance.AllUnits)
        {
            if (unit != null && unit.Faction == Faction.Enemy && unit.CurrentState != UnitState.Dead)
                return;
        }

        CompleteBattle();
    }

    public void CompleteBattle()
    {
        if (CurrentState != GameState.Battle)
            return;

        if (chapterNumber >= 0)
            ChapterProgress.RecordCompletedLevel(chapterNumber, chapterPartNumber);

        CurrentState = GameState.Victory;
        OnGameStateChanged?.Invoke(CurrentState);
    }
}
