using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    public enum GameState
    {
        Playing,
        WaveCleared,
        Victory,
        GameOver
    }

    public static GameManager Instance { get; private set; }

    [Header("Run Settings")]
    [SerializeField] private int startingLives = 3;
    [SerializeField] private float baseScoreMultiplier = 1f;
    [SerializeField] private int baseScorePerDash = 1500;

    [Header("Stages (4 Stages + Boss Stage)")]
    [SerializeField] private StageConfig[] stages = CreateDefaultStages();

    [Header("Upgrades (Draft 1 of 3 Between Waves)")]
    [SerializeField] private UpgradeOption[] availableUpgrades = CreateDefaultUpgrades();
    [SerializeField] private int upgradeChoicesCount = 3;

    [Header("Scene References")]
    [SerializeField] private BrickSpawner brickSpawner;
    [SerializeField] private BallController ballController;
    [SerializeField] private PaddleController paddleController;

    [Header("HUD UI")]
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text livesText;
    [SerializeField] private TMP_Text stageText;
    [SerializeField] private Image[] lifeHeartIcons;
    [SerializeField] private Sprite fullHeartSprite;
    [SerializeField] private Sprite emptyHeartSprite;

    [Header("End Screen UI")]
    [SerializeField] private GameObject endScreenPanel;
    [SerializeField] private TMP_Text endTitleText;
    [SerializeField] private TMP_Text endScoreText;
    [SerializeField] private TMP_Text endButtonText;
    [SerializeField] private Image endBannerImage;
    [SerializeField] private Image endBadgeImage;
    [SerializeField] private Sprite victoryBannerSprite;
    [SerializeField] private Sprite victoryBadgeSprite;
    [SerializeField] private Sprite gameOverBannerSprite;
    [SerializeField] private Sprite gameOverBadgeSprite;

    [Header("Upgrade Draft UI")]
    [SerializeField] private UpgradeDraftUI upgradeDraftUI;

    public GameState CurrentState { get; private set; } = GameState.Playing;
    public bool IsPlaying => CurrentState == GameState.Playing;
    public int CurrentStageNumber => currentStageIndex + 1;

    private int score;
    private int lastDashScoreMilestone;
    private int nextDashScoreTarget;
    private int lives;
    private int maxLivesPerWave;
    private float scoreMultiplier;
    private int currentStageIndex;
    private int remainingBricks;
    private float defaultFixedDeltaTime;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        defaultFixedDeltaTime = Time.fixedDeltaTime;

        if (stages == null || stages.Length == 0)
        {
            stages = CreateDefaultStages();
        }

        if (availableUpgrades == null || availableUpgrades.Length == 0)
        {
            availableUpgrades = CreateDefaultUpgrades();
        }

        if (paddleController == null)
        {
            paddleController = FindFirstObjectByType<PaddleController>();
        }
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
            Time.fixedDeltaTime = defaultFixedDeltaTime;
        }
    }

    public void StartNewRun()
    {
        score = 0;
        scoreMultiplier = baseScoreMultiplier;
        maxLivesPerWave = startingLives;
        currentStageIndex = 0;

        if (ballController != null)
        {
            ballController.ResetUpgrades();
        }

        if (paddleController != null)
        {
            paddleController.ResetUpgrades();
        }

        lastDashScoreMilestone = 0;
        nextDashScoreTarget = GetCurrentScorePerDash();
        SyncDashProgressUI();

        if (upgradeDraftUI != null)
        {
            upgradeDraftUI.Hide();
        }

        LoadCurrentStage();
    }

    public void AdvanceToNextStage()
    {
        if (stages == null || currentStageIndex >= stages.Length - 1)
        {
            return;
        }

        currentStageIndex++;
        LoadCurrentStage();
    }

    public void OnBrickDestroyed(int points)
    {
        if (!IsPlaying)
        {
            return;
        }

        score += Mathf.RoundToInt(points * scoreMultiplier);
        CheckDashScoreReward();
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
            if (paddleController != null)
            {
                paddleController.CancelDashQte(restoreTimeScale: true);
            }

            ball.ResetBall();
        }
    }

    // Hooked up to the End Screen button's OnClick()
    public void OnEndScreenButtonClicked()
    {
        if (CurrentState == GameState.WaveCleared)
        {
            AdvanceToNextStage();
        }
        else
        {
            StartNewRun();
        }
    }

    // Kept for direct restarts (e.g. a dedicated Restart button)
    public void RestartGame()
    {
        StartNewRun();
    }

    [ContextMenu("Debug: Clear Current Stage")]
    private void DebugClearCurrentStage()
    {
        if (!Application.isPlaying || !IsPlaying)
        {
            return;
        }

        remainingBricks = 0;
        HandleWaveCleared();
    }

    private void LoadCurrentStage()
    {
        if (stages == null || stages.Length == 0)
        {
            Debug.LogError("GameManager: No stages configured!");
            return;
        }

        currentStageIndex = Mathf.Clamp(currentStageIndex, 0, stages.Length - 1);

        Time.timeScale = 1f;
        Time.fixedDeltaTime = defaultFixedDeltaTime;
        CurrentState = GameState.Playing;

        StageConfig stage = stages[currentStageIndex];
        lives = maxLivesPerWave;

        if (endScreenPanel != null)
        {
            endScreenPanel.SetActive(false);
        }

        if (upgradeDraftUI != null)
        {
            upgradeDraftUI.Hide();
        }

        if (brickSpawner != null)
        {
            remainingBricks = brickSpawner.SpawnStage(stage);
        }
        else
        {
            Debug.LogWarning("GameManager: BrickSpawner is not assigned in the Inspector!");
        }

        if (ballController != null)
        {
            ballController.SetSpeedMultiplier(stage.ballSpeedMultiplier);
            ballController.ResetBall();
        }
        else
        {
            Debug.LogWarning("GameManager: BallController is not assigned in the Inspector!");
        }

        if (paddleController != null)
        {
            paddleController.ResetDashForWave();
            SyncDashProgressUI();
        }

        UpdateHUD();
    }

    private void HandleWaveCleared()
    {
        if (paddleController != null)
        {
            paddleController.CancelDashQte(restoreTimeScale: false);
        }

        Time.timeScale = 0f;

        bool hasMoreStages = currentStageIndex < stages.Length - 1;
        if (hasMoreStages)
        {
            CurrentState = GameState.WaveCleared;
            StageConfig clearedStage = stages[currentStageIndex];

            if (upgradeDraftUI != null)
            {
                UpgradeOption[] choices = PickRandomUpgrades(upgradeChoicesCount);
                upgradeDraftUI.ShowChoices(
                    $"{clearedStage.stageName.ToUpper()} CLEARED! CHOOSE AN UPGRADE",
                    choices,
                    OnUpgradeChosen
                );
            }
            else
            {
                StageConfig nextStage = stages[currentStageIndex + 1];
                ShowEndScreen(
                    $"{clearedStage.stageName.ToUpper()} CLEARED!",
                    $"Score: {score}\nNext: {nextStage.stageName}",
                    "Next Stage"
                );
            }
        }
        else
        {
            CurrentState = GameState.Victory;
            ShowEndScreen(
                "RUN COMPLETE!",
                $"Final Score: {score}",
                "Play Again",
                victoryBannerSprite,
                victoryBadgeSprite
            );
        }
    }

    private void OnUpgradeChosen(UpgradeOption chosen)
    {
        ApplyUpgrade(chosen);
        AdvanceToNextStage();
    }

    private void ApplyUpgrade(UpgradeOption upgrade)
    {
        switch (upgrade.type)
        {
            case UpgradeType.ScoreMultiplier:
                scoreMultiplier += upgrade.value;
                Debug.Log($"Upgrade applied: Score Multiplier is now {scoreMultiplier:0.0}x");
                break;

            case UpgradeType.PaddleSize:
                if (paddleController != null)
                {
                    paddleController.IncreaseWidth(upgrade.value);
                    Debug.Log($"Upgrade applied: Paddle Width increased by {upgrade.value}");
                }
                break;

            case UpgradeType.DashCooldownReduction:
                if (paddleController != null)
                {
                    paddleController.ReduceDashCost(upgrade.value);
                    nextDashScoreTarget = Mathf.Min(nextDashScoreTarget, lastDashScoreMilestone + GetCurrentScorePerDash());
                    CheckDashScoreReward();
                    Debug.Log($"Upgrade applied: Score per Dash is now {GetCurrentScorePerDash()} pts");
                }
                break;

            case UpgradeType.ExtraLife:
                maxLivesPerWave += Mathf.RoundToInt(upgrade.value);
                Debug.Log($"Upgrade applied: Max Lives per Wave is now {maxLivesPerWave}");
                break;

            case UpgradeType.BallStrength:
                if (ballController != null)
                {
                    ballController.AddDamage(Mathf.RoundToInt(upgrade.value));
                    Debug.Log($"Upgrade applied: Ball Damage is now {ballController.Damage}");
                }
                break;
        }
    }

    private UpgradeOption[] PickRandomUpgrades(int count)
    {
        List<UpgradeOption> pool = new List<UpgradeOption>(availableUpgrades);
        int pickCount = Mathf.Min(count, pool.Count);
        UpgradeOption[] picked = new UpgradeOption[pickCount];

        for (int i = 0; i < pickCount; i++)
        {
            int randomIndex = Random.Range(0, pool.Count);
            picked[i] = pool[randomIndex];
            pool.RemoveAt(randomIndex);
        }

        return picked;
    }

    private int GetCurrentScorePerDash()
    {
        float multiplier = paddleController != null ? paddleController.DashCostMultiplier : 1f;
        return Mathf.Max(300, Mathf.RoundToInt(baseScorePerDash * multiplier));
    }

    private void CheckDashScoreReward()
    {
        if (paddleController == null)
        {
            return;
        }

        while (score >= nextDashScoreTarget)
        {
            paddleController.AddDashCharge(1);
            lastDashScoreMilestone = nextDashScoreTarget;
            nextDashScoreTarget += GetCurrentScorePerDash();
        }

        SyncDashProgressUI();
    }

    private void SyncDashProgressUI()
    {
        if (paddleController != null)
        {
            int segmentTarget = Mathf.Max(1, nextDashScoreTarget - lastDashScoreMilestone);
            int currentProgress = Mathf.Clamp(score - lastDashScoreMilestone, 0, segmentTarget);
            paddleController.SetDashProgress(currentProgress, segmentTarget);
        }
    }

    private void HandleGameOver()
    {
        if (paddleController != null)
        {
            paddleController.CancelDashQte(restoreTimeScale: false);
        }

        CurrentState = GameState.GameOver;
        Time.timeScale = 0f;

        ShowEndScreen(
            "GAME OVER",
            $"Final Score: {score}",
            "Play Again",
            gameOverBannerSprite,
            gameOverBadgeSprite
        );
    }

    private void ShowEndScreen(
        string title,
        string scoreSummary,
        string buttonLabel,
        Sprite bannerSprite = null,
        Sprite badgeSprite = null)
    {
        bool hasBanner = endBannerImage != null && bannerSprite != null;
        if (endBannerImage != null)
        {
            endBannerImage.gameObject.SetActive(hasBanner);
            if (hasBanner)
            {
                endBannerImage.sprite = bannerSprite;
                endBannerImage.preserveAspect = true;
            }
        }

        bool hasBadge = endBadgeImage != null && badgeSprite != null;
        if (endBadgeImage != null)
        {
            endBadgeImage.gameObject.SetActive(hasBadge);
            if (hasBadge)
            {
                endBadgeImage.sprite = badgeSprite;
                endBadgeImage.preserveAspect = true;
            }
        }

        if (endTitleText != null)
        {
            endTitleText.gameObject.SetActive(!hasBanner);
            endTitleText.text = title;
        }

        if (endScoreText != null)
        {
            endScoreText.text = scoreSummary;
        }

        if (endButtonText != null)
        {
            endButtonText.text = buttonLabel;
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
            bool usingHearts = lifeHeartIcons != null && lifeHeartIcons.Length > 0 && fullHeartSprite != null;
            livesText.gameObject.SetActive(!usingHearts);
            if (!usingHearts)
            {
                livesText.text = $"Lives: {lives}";
            }
        }

        if (lifeHeartIcons != null && lifeHeartIcons.Length > 0 && fullHeartSprite != null)
        {
            int visibleHearts = Mathf.Min(maxLivesPerWave, lifeHeartIcons.Length);
            for (int i = 0; i < lifeHeartIcons.Length; i++)
            {
                Image heart = lifeHeartIcons[i];
                if (heart == null)
                {
                    continue;
                }

                bool shouldShow = i < visibleHearts;
                heart.gameObject.SetActive(shouldShow);
                if (shouldShow)
                {
                    bool isFull = i < lives;
                    heart.sprite = isFull ? fullHeartSprite : (emptyHeartSprite != null ? emptyHeartSprite : fullHeartSprite);
                    heart.color = (!isFull && emptyHeartSprite == null) ? new Color(1f, 1f, 1f, 0.25f) : Color.white;
                    heart.preserveAspect = true;
                }
            }
        }

        if (stageText != null && stages != null && currentStageIndex < stages.Length)
        {
            StageConfig stage = stages[currentStageIndex];
            stageText.text = stage.isBossStage
                ? "BOSS STAGE"
                : $"Stage: {CurrentStageNumber}";
        }
    }

    private static StageConfig[] CreateDefaultStages()
    {
        return new[]
        {
            new StageConfig
            {
                stageName = "Stage 1",
                isBossStage = false,
                pattern = BrickPattern.FullGrid,
                rows = 3,
                columns = 7,
                minBrickHealth = 1,
                maxBrickHealth = 2,
                ballSpeedMultiplier = 1.0f
            },
            new StageConfig
            {
                stageName = "Stage 2",
                isBossStage = false,
                pattern = BrickPattern.Checkerboard,
                rows = 4,
                columns = 8,
                minBrickHealth = 1,
                maxBrickHealth = 2,
                ballSpeedMultiplier = 1.15f
            },
            new StageConfig
            {
                stageName = "Stage 3",
                isBossStage = false,
                pattern = BrickPattern.Pyramid,
                rows = 4,
                columns = 8,
                minBrickHealth = 1,
                maxBrickHealth = 3,
                ballSpeedMultiplier = 1.3f
            },
            new StageConfig
            {
                stageName = "Stage 4",
                isBossStage = false,
                pattern = BrickPattern.Fortress,
                rows = 5,
                columns = 8,
                minBrickHealth = 2,
                maxBrickHealth = 3,
                ballSpeedMultiplier = 1.45f
            },
            new StageConfig
            {
                stageName = "Boss Stage",
                isBossStage = true,
                pattern = BrickPattern.BossWall,
                rows = 5,
                columns = 8,
                minBrickHealth = 2,
                maxBrickHealth = 3,
                ballSpeedMultiplier = 1.6f
            }
        };
    }

    private static UpgradeOption[] CreateDefaultUpgrades()
    {
        return new[]
        {
            new UpgradeOption
            {
                title = "Score Multiplier",
                description = "+0.5x Score Multiplier on all bricks",
                type = UpgradeType.ScoreMultiplier,
                value = 0.5f
            },
            new UpgradeOption
            {
                title = "Wider Paddle",
                description = "Increase paddle width by +0.4",
                type = UpgradeType.PaddleSize,
                value = 0.4f
            },
            new UpgradeOption
            {
                title = "Quick Dash",
                description = "Earn dash charges 20% faster (less score needed)",
                type = UpgradeType.DashCooldownReduction,
                value = 0.2f
            },
            new UpgradeOption
            {
                title = "Extra Life",
                description = "+1 Max Life at the start of every wave",
                type = UpgradeType.ExtraLife,
                value = 1f
            },
            new UpgradeOption
            {
                title = "Heavy Ball",
                description = "+1 Ball Damage to smash tough bricks faster",
                type = UpgradeType.BallStrength,
                value = 1f
            }
        };
    }
}
