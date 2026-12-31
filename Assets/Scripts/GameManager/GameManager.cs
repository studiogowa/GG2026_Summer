using UnityEngine;
using System.Collections;

public class GameManager : MonoBehaviour
{
    public GameObject player;

    [Header("Game Progression Variables")]
    [SerializeField] private ShiftData[] shiftData;
    [SerializeField, Range(0, 8)] private int currShift= 0;
    public ShiftData currShiftData { get { return shiftData[currShift]; } }

    [SerializeField] private int strikes = 1;
    public bool isFired { get { if (strikes < 0) return true; else return false; } }
    public bool goToNextShift { get { if (currShift < shiftData.Length) return true; else return false; } }
    public bool hasClearedAllShifts { get { if (currShift >= shiftData.Length) return true; else return false; } }

    [Header("Game State Variables")]
    [field: SerializeField] public GameState gameState = GameState.Dusk;
    public float gameStartTime { get; private set; } = 0.0f;
    public float gameEndTime { get; private set; } = 0.0f;
    public float gameRoundTime { get { return Time.time - gameStartTime; } }
    public float gameTimeRemaining { get { return gameEndTime - Time.time; } }

    public GameEventsStruct gameEvents;
    public static GameManager instance;

    [HideInInspector] public PlayerManager playerManager;
    [HideInInspector] public ResourceGenerator resourceGenerator;
    [HideInInspector] public ChestSpawner chestSpawner;
    [HideInInspector] public ExplorerSpawner explorerSpawner;
    [HideInInspector] public DungeonManager dungeonManager;
    [HideInInspector] public PlayerFunds playerFunds;
    [HideInInspector] public DroppedItems droppedItems;

    private void Awake()
    {   // Establish static reference
        if (GameManager.instance != null && GameManager.instance != this)
        {
            Debug.LogError("Another GameManager tried to Instantiate! Deleting!");
            Destroy(this.gameObject);
        }
        else GameManager.instance = this;

        if (!TryGetComponent<PlayerManager>(out playerManager)) Debug.LogError("Game Manager is missing a Player Manager Component!");
        if (!TryGetComponent<ResourceGenerator>(out resourceGenerator)) Debug.LogError("Game Manager is missing a Resource Generator Component!");
        if (!TryGetComponent<ChestSpawner>(out chestSpawner)) Debug.LogError("Game Manager is missing a Chest Spawner Component!");
        if (!TryGetComponent<ExplorerSpawner>(out explorerSpawner)) Debug.LogError("Game Manager is missing a Explorer Spawner Component!");
        if (!TryGetComponent<DungeonManager>(out dungeonManager)) Debug.LogError("Game Manager is missing a Dungeon Manager Component!");
        if (!TryGetComponent<PlayerFunds>(out playerFunds)) Debug.LogError("Game Manager is missing a Player Funds Component!");
        if (!TryGetComponent<DroppedItems>(out droppedItems)) Debug.LogError("Game Manager is missing a Dropped Items Component!");
    }
    private void OnDestroy()
    {   // Remove static reference
        if (GameManager.instance != null && GameManager.instance == this) GameManager.instance = null;
    }

    public void StartGame()
    {
        StopAllCoroutines();
        StartPreGameSetup();
    }
    private void StartPreGameSetup()
    {
        gameState = GameState.PreGame;

        gameStartTime = Time.time;
        gameEndTime = gameStartTime + shiftData[currShift].preGameTime;

        gameEvents.preGameStarts?.Invoke();
        trackRoundProgressCoroutine = StartCoroutine(TrackRoundProgress());
    }
    private void StartDuskRound()
    {
        gameState = GameState.Dusk;

        gameStartTime = Time.time;
        gameEndTime = gameStartTime + shiftData[currShift].duskRoundTime;

        gameEvents.duskStarts?.Invoke();
        trackRoundProgressCoroutine = StartCoroutine(TrackRoundProgress());
    }
    private void StartDawnRound()
    {
        gameState = GameState.Dawn;

        gameStartTime = Time.time;
        gameEndTime = gameStartTime + shiftData[currShift].dawnRoundTime;

        gameEvents.dawnStarts?.Invoke();
        trackRoundProgressCoroutine = StartCoroutine(TrackRoundProgress());
    }
    private void StartDayRound()
    {
        gameState = GameState.Day;

        gameStartTime = Time.time;
        gameEndTime = gameStartTime + shiftData[currShift].dayRoundTime;

        gameEvents.dayStarts?.Invoke();
        trackRoundProgressCoroutine = StartCoroutine(TrackRoundProgress());
    }
    private void DayEnd()
    {
        gameState = GameState.DayEnd;

        if (dungeonManager.IsInExtractionArea(player.transform.position)) Debug.Log("PLAYER IS IN EXTRACTION");
        else Debug.Log("PLAYER IS NOT IN EXTRACTION");

        gameEvents.dayEnds?.Invoke();
    }
    private Coroutine trackRoundProgressCoroutine;
    private IEnumerator TrackRoundProgress()
    {
        // Track round time progress
        while (Time.time < gameEndTime) // Time.time is affected by Time.timescale!
        {
            yield return null;
        }
        // Round Ends
        StartCoroutine(EndRound());
    }
    private IEnumerator EndRound()
    {
        switch (gameState)
        {
            case GameState.PreGame:
                StartDuskRound();
                break;
            case GameState.Dusk:
                gameEvents.duskEnds?.Invoke();
                yield return new WaitForSeconds(shiftData[currShift].preDawnTime);
                StartDawnRound();
                break;
            case GameState.Dawn:
                gameEvents.dawnEnds?.Invoke();
                yield return new WaitForSeconds(shiftData[currShift].preDayTime);
                StartDayRound();
                break;
            case GameState.Day:
                DayEnd();
                yield return new WaitForSeconds(shiftData[currShift].dayEndPause);
                gameEvents.performanceReviewStarts?.Invoke();
                break;
        }

        yield break;
    }
    /// <summary>
    /// Tallies the number of Chests that are filled by the Player
    /// </summary>
    /// <returns>The number of non-empty Chests</returns>
    public int GetChestsFilledCount()
    {
        int count = 0;
        foreach (Transform currTransform in chestSpawner.chestCollection.transform)
        {
            if (currTransform.TryGetComponent<ChestInventory>(out ChestInventory currChestInventory) && !currChestInventory.IsEmpty()) count++;
        }

        return count;
    }
    /// <summary>
    /// Calculates the mean average of the chest quality of all chests
    /// </summary>
    /// <returns>A percentage representing overall chest quality</returns>
    public float CalculateChestQuality(int strategy)
    {
        float qualitySum = 0;
        foreach (Transform currTransform in GameManager.instance.chestSpawner.chestCollection.transform)
        {
            if (currTransform.TryGetComponent<ChestInventory>(out ChestInventory currChestInventory))
            {
                qualitySum += currChestInventory.CalculateChestQuality(strategy);
            }
        }

        return qualitySum / GameManager.instance.chestSpawner.chestSpawnCount;
    }
    public bool DeterminePassOrFail(int score)
    {
        playerFunds.AddFunds(currShiftData.basePayout);
        if (score >= currShiftData.passingGrade)
        {
            // Maybe add bonus funds if player performs better?
            float percentageBonus = (score - currShiftData.passingGrade) / (float)(1 - currShiftData.passingGrade);
            int bonusFunds = Mathf.RoundToInt(Mathf.Lerp(0.0f, currShiftData.bonusPayout, percentageBonus));
            playerFunds.AddFunds(bonusFunds);
            // Progress to next day
            currShift = Mathf.Clamp(currShift + 1, 0, shiftData.Length);

            // Recover Strikes
            strikes = 1;
            return true;
        }
        else
        {
            strikes--;
            return false;
        }
    }
}

public enum GameState { PreGame, Dusk, Dawn, Day, DayEnd }