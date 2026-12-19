using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Manages Start Screen, Gameplay HUD, and Game Over UI panels.
/// Supports both TextMeshPro (TMP_Text) and legacy UnityEngine.UI.Text fields.
/// </summary>
public class UIManager : MonoBehaviour
{
    [Header("Manager References")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private WeaponSystem weaponSystem;

    [Header("Panels")]
    [SerializeField] private GameObject startScreenPanel;
    [SerializeField] private GameObject hudPanel;
    [SerializeField] private GameObject gameOverPanel;

    [Header("Start Screen UI")]
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private Text legacyTitleText;
    [SerializeField] private Button lowDifficultyButton;
    [SerializeField] private Button mediumDifficultyButton;
    [SerializeField] private Button hardDifficultyButton;

    [Header("HUD UI")]
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private Text legacyScoreText;
    [SerializeField] private TMP_Text weaponText;
    [SerializeField] private Text legacyWeaponText;

    [Header("Game Over UI")]
    [SerializeField] private TMP_Text finalScoreText;
    [SerializeField] private Text legacyFinalScoreText;
    [SerializeField] private TMP_Text bestScoreText;
    [SerializeField] private Text legacyBestScoreText;
    [SerializeField] private Button restartButton;

    private void Awake()
    {
        if (gameManager == null)
        {
            gameManager = GameManager.Instance != null
                ? GameManager.Instance
                : FindFirstObjectByType<GameManager>();
        }

        if (weaponSystem == null)
        {
            weaponSystem = FindFirstObjectByType<WeaponSystem>();
        }
    }

    private void Start()
    {
        SetText(titleText, legacyTitleText, "Street Dash");

        if (lowDifficultyButton != null)
        {
            lowDifficultyButton.onClick.AddListener(OnLowClicked);
        }

        if (mediumDifficultyButton != null)
        {
            mediumDifficultyButton.onClick.AddListener(OnMediumClicked);
        }

        if (hardDifficultyButton != null)
        {
            hardDifficultyButton.onClick.AddListener(OnHardClicked);
        }

        if (restartButton != null)
        {
            restartButton.onClick.AddListener(OnRestartClicked);
        }

        if (gameManager != null)
        {
            gameManager.OnStateChanged += HandleStateChanged;
            gameManager.OnScoreChanged += HandleScoreChanged;
            HandleStateChanged(gameManager.State);
            HandleScoreChanged(gameManager.CurrentScore);
        }

        if (weaponSystem != null)
        {
            weaponSystem.OnWeaponStateChanged += HandleWeaponStateChanged;
            RefreshWeaponText();
        }
        else
        {
            SetText(weaponText, legacyWeaponText, "Weapon: None");
        }
    }

    private void OnDestroy()
    {
        if (lowDifficultyButton != null)
        {
            lowDifficultyButton.onClick.RemoveListener(OnLowClicked);
        }

        if (mediumDifficultyButton != null)
        {
            mediumDifficultyButton.onClick.RemoveListener(OnMediumClicked);
        }

        if (hardDifficultyButton != null)
        {
            hardDifficultyButton.onClick.RemoveListener(OnHardClicked);
        }

        if (restartButton != null)
        {
            restartButton.onClick.RemoveListener(OnRestartClicked);
        }

        if (gameManager != null)
        {
            gameManager.OnStateChanged -= HandleStateChanged;
            gameManager.OnScoreChanged -= HandleScoreChanged;
        }

        if (weaponSystem != null)
        {
            weaponSystem.OnWeaponStateChanged -= HandleWeaponStateChanged;
        }
    }

    private void OnLowClicked()
    {
        if (gameManager != null)
        {
            gameManager.StartLow();
        }
    }

    private void OnMediumClicked()
    {
        if (gameManager != null)
        {
            gameManager.StartMedium();
        }
    }

    private void OnHardClicked()
    {
        if (gameManager != null)
        {
            gameManager.StartHard();
        }
    }

    private void OnRestartClicked()
    {
        if (gameManager != null)
        {
            gameManager.RestartGame();
        }
    }

    private void HandleStateChanged(GameManager.GameState state)
    {
        if (startScreenPanel != null)
        {
            startScreenPanel.SetActive(state == GameManager.GameState.MainMenu);
        }

        if (hudPanel != null)
        {
            hudPanel.SetActive(state == GameManager.GameState.Playing);
        }

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(state == GameManager.GameState.GameOver);
        }

        if (state == GameManager.GameState.GameOver && gameManager != null)
        {
            SetText(finalScoreText, legacyFinalScoreText, $"Final Score: {gameManager.CurrentScore}");
            SetText(bestScoreText, legacyBestScoreText, $"Best Score: {gameManager.BestScore}");
        }
        else if (state == GameManager.GameState.Playing)
        {
            RefreshWeaponText();
        }
    }

    private void HandleScoreChanged(int score)
    {
        SetText(scoreText, legacyScoreText, $"Score: {score}");
    }

    private void HandleWeaponStateChanged(WeaponType weaponType, bool isActive)
    {
        RefreshWeaponText();
    }

    private void RefreshWeaponText()
    {
        string status = weaponSystem != null ? weaponSystem.GetWeaponHUDText() : "None";
        SetText(weaponText, legacyWeaponText, $"Weapon: {status}");
    }

    private static void SetText(TMP_Text tmp, Text legacy, string value)
    {
        if (tmp != null)
        {
            tmp.text = value;
        }

        if (legacy != null)
        {
            legacy.text = value;
        }
    }
}
