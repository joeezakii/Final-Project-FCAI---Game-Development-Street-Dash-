using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Central coordinator for Street Dash game states, difficulty scaling,
/// survival + enemy-kill scoring, and scene restarts.
/// </summary>
public class GameManager : MonoBehaviour
{
    public enum GameState
    {
        MainMenu,
        Playing,
        GameOver
    }

    public enum Difficulty
    {
        Low,
        Medium,
        Hard
    }

    [Serializable]
    public struct DifficultySettings
    {
        [Tooltip("Multiplier applied to SpawnManager base interval (higher = fewer enemies/obstacles).")]
        public float spawnIntervalMultiplier;

        [Tooltip("Base probability (0-1) that a spawned hazard is a moving enemy rather than a static obstacle.")]
        [Range(0f, 1f)]
        public float enemyChance;

        [Tooltip("Multiplier applied to PlayerController acceleration rate.")]
        public float speedRateMultiplier;

        [Tooltip("Multiplier applied to PlayerController max forward speed.")]
        public float maxSpeedMultiplier;
    }

    private const string BestScorePrefsKey = "StreetDash_BestScore";

    public static GameManager Instance { get; private set; }

    [Header("Scene References")]
    [SerializeField] private PlayerController playerController;
    [SerializeField] private WeaponSystem weaponSystem;
    [SerializeField] private SpawnManager spawnManager;

    [Header("Scoring")]
    [SerializeField] private float pointsPerMeter = 1f;

    [Header("Difficulty Presets")]
    [SerializeField] private DifficultySettings lowSettings = new DifficultySettings
    {
        spawnIntervalMultiplier = 1.4f,
        enemyChance = 0.30f,
        speedRateMultiplier = 0.8f,
        maxSpeedMultiplier = 0.9f
    };

    [SerializeField] private DifficultySettings mediumSettings = new DifficultySettings
    {
        spawnIntervalMultiplier = 1.0f,
        enemyChance = 0.45f,
        speedRateMultiplier = 1.0f,
        maxSpeedMultiplier = 1.0f
    };

    [SerializeField] private DifficultySettings hardSettings = new DifficultySettings
    {
        spawnIntervalMultiplier = 0.65f,
        enemyChance = 0.60f,
        speedRateMultiplier = 1.3f,
        maxSpeedMultiplier = 1.15f
    };

    private float startZ;
    private int killBonusScore;

    public GameState State { get; private set; } = GameState.MainMenu;
    public Difficulty SelectedDifficulty { get; private set; } = Difficulty.Medium;
    public int CurrentScore { get; private set; }
    public int BestScore { get; private set; }

    public event Action<GameState> OnStateChanged;
    public event Action<int> OnScoreChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        BestScore = PlayerPrefs.GetInt(BestScorePrefsKey, 0);

        ResolveReferences();

        if (playerController != null)
        {
            playerController.OnGameOver += HandlePlayerGameOver;
        }
    }

    private void OnEnable()
    {
        EnemyBehavior.OnEnemyDefeated += HandleEnemyDefeated;
    }

    private void OnDisable()
    {
        EnemyBehavior.OnEnemyDefeated -= HandleEnemyDefeated;
    }

    private void OnDestroy()
    {
        if (playerController != null)
        {
            playerController.OnGameOver -= HandlePlayerGameOver;
        }

        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Start()
    {
        Time.timeScale = 1f;
        startZ = playerController != null ? playerController.transform.position.z : 0f;
        killBonusScore = 0;
        CurrentScore = 0;

        SetGameplayComponentsEnabled(false);
        if (spawnManager != null)
        {
            spawnManager.StopSpawning();
        }

        SetState(GameState.MainMenu);
        OnScoreChanged?.Invoke(CurrentScore);
    }

    private void Update()
    {
        if (State != GameState.Playing || playerController == null)
        {
            return;
        }

        UpdateScore();
    }

    public void StartLow() => StartGame(Difficulty.Low);
    public void StartMedium() => StartGame(Difficulty.Medium);
    public void StartHard() => StartGame(Difficulty.Hard);

    public void StartGame(int difficultyIndex)
    {
        Difficulty clamped = (Difficulty)Mathf.Clamp(difficultyIndex, 0, 2);
        StartGame(clamped);
    }

    public void StartGame(Difficulty difficulty)
    {
        if (State != GameState.MainMenu)
        {
            return;
        }

        ResolveReferences();
        SelectedDifficulty = difficulty;
        DifficultySettings settings = GetSettings(difficulty);

        if (playerController != null)
        {
            startZ = playerController.transform.position.z;
            playerController.SetDifficultyScaling(settings.speedRateMultiplier, settings.maxSpeedMultiplier);
        }

        killBonusScore = 0;
        CurrentScore = 0;

        SetGameplayComponentsEnabled(true);

        if (spawnManager != null)
        {
            spawnManager.BeginSpawning(settings.spawnIntervalMultiplier, settings.enemyChance);
        }

        SetState(GameState.Playing);
        OnScoreChanged?.Invoke(CurrentScore);
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void ResolveReferences()
    {
        if (playerController == null)
        {
            playerController = FindFirstObjectByType<PlayerController>();
        }

        if (weaponSystem == null)
        {
            weaponSystem = playerController != null
                ? playerController.GetComponent<WeaponSystem>()
                : FindFirstObjectByType<WeaponSystem>();
        }

        if (spawnManager == null)
        {
            spawnManager = FindFirstObjectByType<SpawnManager>();
        }
    }

    private DifficultySettings GetSettings(Difficulty difficulty)
    {
        switch (difficulty)
        {
            case Difficulty.Low:
                return lowSettings;
            case Difficulty.Hard:
                return hardSettings;
            default:
                return mediumSettings;
        }
    }

    private void SetGameplayComponentsEnabled(bool active)
    {
        if (playerController != null)
        {
            playerController.enabled = active;
        }

        if (weaponSystem != null)
        {
            weaponSystem.enabled = active;
        }

        if (spawnManager != null)
        {
            spawnManager.enabled = active;
        }
    }

    private void UpdateScore()
    {
        float distance = Mathf.Max(0f, playerController.transform.position.z - startZ);
        int distanceScore = Mathf.FloorToInt(distance * pointsPerMeter);
        int totalScore = distanceScore + killBonusScore;

        if (totalScore != CurrentScore)
        {
            CurrentScore = totalScore;
            OnScoreChanged?.Invoke(CurrentScore);
        }
    }

    private void HandleEnemyDefeated(int points)
    {
        if (State != GameState.Playing)
        {
            return;
        }

        killBonusScore += Mathf.Max(0, points);
        if (playerController != null)
        {
            UpdateScore();
        }
        else
        {
            CurrentScore += Mathf.Max(0, points);
            OnScoreChanged?.Invoke(CurrentScore);
        }
    }

    private void HandlePlayerGameOver()
    {
        if (State == GameState.GameOver)
        {
            return;
        }

        if (weaponSystem != null)
        {
            weaponSystem.enabled = false;
        }

        if (spawnManager != null)
        {
            spawnManager.StopSpawning();
        }

        if (CurrentScore > BestScore)
        {
            BestScore = CurrentScore;
            PlayerPrefs.SetInt(BestScorePrefsKey, BestScore);
            PlayerPrefs.Save();
        }

        SetState(GameState.GameOver);
    }

    private void SetState(GameState newState)
    {
        State = newState;
        OnStateChanged?.Invoke(State);
    }
}
