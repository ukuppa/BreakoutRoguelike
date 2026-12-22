using TMPro;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public enum GameState
    {
        Playing,
        WaveCleared,
        GameOver
    }

    public static GameManager Instance { get; private set; }

    [Header("Run Settings")]
    [SerializeField] private int startingLives = 3;
    [SerializeField] private float scoreMultiplier = 1f;

    [Header("Scene References")]
    [SerializeField] private BrickSpawner brickSpawner;
    [SerializeField] private BallController ballController;

    [Header("HUD UI")]
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text livesText;

    [Header("End Screen UI")]
    [SerializeField] private GameObject endScreenPanel;
    [SerializeField] private TMP_Text endTitleText;
    [SerializeField] private TMP_Text endScoreText;

    public GameState CurrentState { get; private set; } = GameState.Playing;
    public bool IsPlaying => CurrentState == GameState.Playing;

    private int score;
    private int lives;
    private int remainingBricks;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    void Start()
    {
        StartNewRun();
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
            Time.timeScale = 1f;
        }
    }

    public void StartNewRun()
    {
        Time.timeScale = 1f;
        CurrentState = GameState.Playing;

        score = 0;
        lives = startingLives;

        if (endScreenPanel != null)
        {
            endScreenPanel.SetActive(false);
        }

        if (brickSpawner != null)
        {
            remainingBricks = brickSpawner.SpawnWave();
        }
        else
        {
            Debug.LogWarning("GameManager: BrickSpawner is not assigned in the Inspector!");
        }

        if (ballController != null)
        {
            ballController.ResetBall();
        }
        else
        {
            Debug.LogWarning("GameManager: BallController is not assigned in the Inspector!");
        }

        UpdateHUD();
    }

    public void OnBrickDestroyed(int points)
    {
        if (!IsPlaying)
        {
            return;
        }

        score += Mathf.RoundToInt(points * scoreMultiplier);
        remainingBricks--;
        UpdateHUD();

        if (remainingBricks <= 0)
        {
            HandleWaveCleared();
        }
    }

    public void OnBallLost(BallController ball)
    {
        if (!IsPlaying)
        {
            return;
        }

        lives--;
        UpdateHUD();

        if (lives <= 0)
        {
            HandleGameOver();
        }
        else
        {
            ball.ResetBall();
        }
    }

    // Hooked up to the UI Restart button's OnClick()
    public void RestartGame()
    {
        StartNewRun();
    }

    private void HandleWaveCleared()
    {
        CurrentState = GameState.WaveCleared;
        Time.timeScale = 0f;

        // Later: evolve this into the 1-of-3 Upgrade Draft -> Next Stage flow!
        ShowEndScreen("VICTORY!");
    }

    private void HandleGameOver()
    {
        CurrentState = GameState.GameOver;
        Time.timeScale = 0f;

        ShowEndScreen("GAME OVER");
    }

    private void ShowEndScreen(string title)
    {
        if (endTitleText != null)
        {
            endTitleText.text = title;
        }

        if (endScoreText != null)
        {
            endScoreText.text = $"Final Score: {score}";
        }

        if (endScreenPanel != null)
        {
            endScreenPanel.SetActive(true);
        }
    }

    private void UpdateHUD()
    {
        if (scoreText != null)
        {
            scoreText.text = $"Score: {score}";
        }

        if (livesText != null)
        {
            livesText.text = $"Lives: {lives}";
        }
    }
}
