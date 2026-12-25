using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PaddleController : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 12f;
    [SerializeField] private float boundaryX = 7.5f;

    [Header("Auto-Save Dash & Slow-Mo QTE")]
    [SerializeField] private KeyCode dashTriggerKey = KeyCode.LeftShift;
    [SerializeField] private KeyCode[] qteKeys = { KeyCode.Z, KeyCode.X, KeyCode.C };
    [SerializeField] private float qteDuration = 0.75f;
    [SerializeField] private float slowMoTimeScale = 0.2f;
    [SerializeField] private int startingDashCharges = 1;
    [SerializeField] private int maxDashesPerStage = 1;
    [SerializeField] private float dashFlashDuration = 0.22f;
    [SerializeField] private Color dashTintColor = new Color(0.3f, 0.9f, 1f, 1f);

    [Header("Visuals")]
    [SerializeField] private Sprite basePaddleSprite;
    [SerializeField] private Sprite electricPaddleSprite;
    [SerializeField] private Sprite dashPaddleSprite;

    [Header("References (Auto-Found if Empty)")]
    [SerializeField] private BallController ballController;

    [Header("Dash & QTE UI (Optional)")]
    [SerializeField] private TMP_Text dashStatusText;
    [SerializeField] private Image dashProgressFill;
    [SerializeField] private TMP_Text dashProgressText;
    [SerializeField] private GameObject slowMoVignette;
    [SerializeField] private GameObject qtePromptPanel;
    [SerializeField] private TMP_Text qteKeyText;
    [SerializeField] private Image qteKeyIcon;
    [SerializeField] private Sprite[] qteKeySprites;
    [SerializeField] private Image qteTimerFill;

    [Header("Upgrade Limits")]
    [SerializeField] private float maxPaddleWidth = 4.5f;
    [SerializeField] private float minDashCostMultiplier = 0.35f;

    public float CurrentVelocityX { get; private set; }
    public float DashCostMultiplier { get; private set; } = 1f;
    public int DashCharges => dashCharges;

    private Vector3 baseScale;
    private float baseColliderWidth = 1f;
    private float arenaHalfWidth;
    private float currentBoundaryX;
    private float defaultFixedDeltaTime;

    private SpriteRenderer spriteRenderer;
    private BoxCollider2D boxCollider;
    private Color baseColor = Color.white;

    private bool isQteActive;
    private float qteTimeRemaining;
    private KeyCode activeQteKey;

    private int dashCharges;
    private int dashesUsedThisStage;
    private int dashProgressCurrent;
    private int dashProgressTarget = 1500;
    private float dashFlashTimer;

    void Awake()
    {
        baseScale = transform.localScale;
        spriteRenderer = GetComponent<SpriteRenderer>();
        boxCollider = GetComponent<BoxCollider2D>();

        baseColliderWidth = boxCollider != null ? boxCollider.size.x : 1f;
        float initialWorldWidth = baseColliderWidth * baseScale.x;
        arenaHalfWidth = boundaryX + (initialWorldWidth * 0.5f);
        currentBoundaryX = boundaryX;
        defaultFixedDeltaTime = Time.fixedDeltaTime;

        if (spriteRenderer != null)
        {
            baseColor = spriteRenderer.color;
            if (basePaddleSprite == null)
            {
                basePaddleSprite = spriteRenderer.sprite;
            }
            else
            {
                spriteRenderer.sprite = basePaddleSprite;
            }
        }

        if (ballController == null)
        {
            ballController = FindFirstObjectByType<BallController>();
        }

        dashCharges = startingDashCharges;
        dashesUsedThisStage = 0;

        if (qtePromptPanel != null)
        {
            qtePromptPanel.SetActive(false);
        }

        if (slowMoVignette != null)
        {
            slowMoVignette.SetActive(false);
        }

        UpdateDashUI();
    }

    void OnDestroy()
    {
        if (isQteActive)
        {
            Time.timeScale = 1f;
            Time.fixedDeltaTime = defaultFixedDeltaTime;
        }
    }

    void Update()
    {
        if (GameManager.Instance != null && !GameManager.Instance.IsPlaying)
        {
            return;
        }

        if (dashFlashTimer > 0f)
        {
            dashFlashTimer -= Time.deltaTime;
            if (dashFlashTimer <= 0f)
            {
                RestoreBasePaddleVisual();
            }
        }

        float previousX = transform.position.x;
        bool teleportedThisFrame = false;

        if (isQteActive)
        {
            teleportedThisFrame = UpdateDashQte();
            if (!teleportedThisFrame)
            {
                MoveWithKeyboard();
            }
        }
        else
        {
            MoveWithKeyboard();

            if (Input.GetKeyDown(dashTriggerKey) && CanStartDash())
            {
                BeginDashQte();
            }
        }

        if (teleportedThisFrame)
        {
            CurrentVelocityX = 0f;
        }
        else if (Time.deltaTime > 0f)
        {
            CurrentVelocityX = (transform.position.x - previousX) / Time.deltaTime;
        }
    }

    private bool CanStartDash()
    {
        if (dashCharges <= 0 || dashesUsedThisStage >= maxDashesPerStage)
        {
            return false;
        }

        return ballController != null && ballController.IsLaunched;
    }

    private void MoveWithKeyboard()
    {
        float horizontalInput = Input.GetAxisRaw("Horizontal");
        transform.Translate(Vector3.right * horizontalInput * moveSpeed * Time.deltaTime);

        float clampedX = Mathf.Clamp(transform.position.x, -currentBoundaryX, currentBoundaryX);
        transform.position = new Vector3(clampedX, transform.position.y, transform.position.z);
    }

    private void BeginDashQte()
    {
        isQteActive = true;
        qteTimeRemaining = qteDuration;

        int keyIndex = 0;
        if (qteKeys != null && qteKeys.Length > 0)
        {
            keyIndex = Random.Range(0, qteKeys.Length);
            activeQteKey = qteKeys[keyIndex];
        }
        else
        {
            activeQteKey = KeyCode.X;
        }

        Time.timeScale = slowMoTimeScale;
        Time.fixedDeltaTime = defaultFixedDeltaTime * slowMoTimeScale;

        if (spriteRenderer != null && electricPaddleSprite != null)
        {
            spriteRenderer.sprite = electricPaddleSprite;
            spriteRenderer.color = Color.white;
        }

        if (qtePromptPanel != null)
        {
            qtePromptPanel.SetActive(true);
        }

        if (slowMoVignette != null)
        {
            slowMoVignette.SetActive(true);
        }

        bool hasKeySprite = qteKeyIcon != null && qteKeySprites != null && keyIndex < qteKeySprites.Length && qteKeySprites[keyIndex] != null;
        if (qteKeyIcon != null)
        {
            qteKeyIcon.enabled = hasKeySprite;
            if (hasKeySprite)
            {
                qteKeyIcon.sprite = qteKeySprites[keyIndex];
                qteKeyIcon.preserveAspect = true;
            }
        }

        if (qteKeyText != null)
        {
            qteKeyText.text = hasKeySprite ? "PRESS!" : $"PRESS [{activeQteKey}]!";
        }

        if (qteTimerFill != null)
        {
            qteTimerFill.fillAmount = 1f;
        }

        UpdateDashUI();
    }

    private bool UpdateDashQte()
    {
        qteTimeRemaining -= Time.unscaledDeltaTime;

        if (qteTimerFill != null && qteDuration > 0f)
        {
            qteTimerFill.fillAmount = Mathf.Clamp01(qteTimeRemaining / qteDuration);
        }

        if (Input.GetKeyDown(activeQteKey))
        {
            CompleteDashQte(true);
            return true;
        }

        if (qteKeys != null)
        {
            for (int i = 0; i < qteKeys.Length; i++)
            {
                if (qteKeys[i] != activeQteKey && Input.GetKeyDown(qteKeys[i]))
                {
                    CompleteDashQte(false);
                    return false;
                }
            }
        }

        if (qteTimeRemaining <= 0f)
        {
            CompleteDashQte(false);
        }

        return false;
    }

    private void CompleteDashQte(bool succeeded)
    {
        isQteActive = false;
        Time.timeScale = 1f;
        Time.fixedDeltaTime = defaultFixedDeltaTime;

        if (qtePromptPanel != null)
        {
            qtePromptPanel.SetActive(false);
        }

        if (slowMoVignette != null)
        {
            slowMoVignette.SetActive(false);
        }

        dashCharges = Mathf.Max(0, dashCharges - 1);
        dashesUsedThisStage++;

        if (succeeded)
        {
            TeleportToBallIntercept();
        }
        else
        {
            RestoreBasePaddleVisual();
        }

        UpdateDashUI();
    }

    private void TeleportToBallIntercept()
    {
        if (ballController == null)
        {
            RestoreBasePaddleVisual();
            return;
        }

        float targetX = PredictBallInterceptX();
        float clampedX = Mathf.Clamp(targetX, -currentBoundaryX, currentBoundaryX);
        float deltaX = clampedX - transform.position.x;

        transform.position = new Vector3(clampedX, transform.position.y, transform.position.z);

        if (spriteRenderer != null)
        {
            if (dashPaddleSprite != null)
            {
                spriteRenderer.sprite = dashPaddleSprite;
                spriteRenderer.color = Color.white;
                spriteRenderer.flipX = deltaX < -0.05f;
            }
            else
            {
                spriteRenderer.color = dashTintColor;
            }

            dashFlashTimer = dashFlashDuration;
        }
    }

    private void RestoreBasePaddleVisual()
    {
        if (spriteRenderer == null)
        {
            return;
        }

        if (basePaddleSprite != null)
        {
            spriteRenderer.sprite = basePaddleSprite;
        }

        spriteRenderer.flipX = false;
        spriteRenderer.color = baseColor;
    }

    private float PredictBallInterceptX()
    {
        Vector2 ballPos = ballController.transform.position;
        Vector2 ballVel = ballController.CurrentVelocity;
        float ballRadius = ballController.Radius;

        float paddleHalfHeight = boxCollider != null
            ? boxCollider.bounds.extents.y
            : transform.localScale.y * 0.5f;

        float interceptY = transform.position.y + paddleHalfHeight + ballRadius;

        if (ballVel.y >= -0.05f || ballPos.y <= interceptY)
        {
            return ballPos.x;
        }

        float timeToPaddle = (interceptY - ballPos.y) / ballVel.y;
        float predictedX = ballPos.x + (ballVel.x * timeToPaddle);

        float minWallX = -arenaHalfWidth + ballRadius;
        float maxWallX = arenaHalfWidth - ballRadius;

        int maxBounces = 8;
        while ((predictedX < minWallX || predictedX > maxWallX) && maxBounces > 0)
        {
            if (predictedX < minWallX)
            {
                predictedX = minWallX + (minWallX - predictedX);
            }
            else if (predictedX > maxWallX)
            {
                predictedX = maxWallX - (predictedX - maxWallX);
            }

            maxBounces--;
        }

        return predictedX;
    }

    public void AddDashCharge(int amount)
    {
        dashCharges += Mathf.Max(0, amount);
        UpdateDashUI();
    }

    public void SetDashProgress(int currentPoints, int targetPoints)
    {
        dashProgressCurrent = Mathf.Max(0, currentPoints);
        dashProgressTarget = Mathf.Max(1, targetPoints);
        UpdateDashUI();
    }

    public void CancelDashQte(bool restoreTimeScale)
    {
        isQteActive = false;
        dashFlashTimer = 0f;
        Time.fixedDeltaTime = defaultFixedDeltaTime;

        if (restoreTimeScale)
        {
            Time.timeScale = 1f;
        }

        if (qtePromptPanel != null)
        {
            qtePromptPanel.SetActive(false);
        }

        if (slowMoVignette != null)
        {
            slowMoVignette.SetActive(false);
        }

        RestoreBasePaddleVisual();
        UpdateDashUI();
    }

    public void ResetDashForWave()
    {
        CancelDashQte(restoreTimeScale: false);
        dashesUsedThisStage = 0;
        UpdateDashUI();
    }

    public void IncreaseWidth(float extraWidth)
    {
        float currentWidth = baseColliderWidth * transform.localScale.x;
        float newWidth = Mathf.Min(currentWidth + extraWidth, maxPaddleWidth);
        float newScaleX = baseColliderWidth > 0f ? newWidth / baseColliderWidth : newWidth;
        transform.localScale = new Vector3(newScaleX, transform.localScale.y, transform.localScale.z);

        currentBoundaryX = Mathf.Max(0.5f, arenaHalfWidth - (newWidth * 0.5f));

        float clampedX = Mathf.Clamp(transform.position.x, -currentBoundaryX, currentBoundaryX);
        transform.position = new Vector3(clampedX, transform.position.y, transform.position.z);
    }

    public void ReduceDashCost(float reductionFraction)
    {
        DashCostMultiplier = Mathf.Max(minDashCostMultiplier, DashCostMultiplier * (1f - reductionFraction));
    }

    public void ResetUpgrades()
    {
        CancelDashQte(restoreTimeScale: false);
        transform.localScale = baseScale;
        currentBoundaryX = boundaryX;
        DashCostMultiplier = 1f;
        dashCharges = startingDashCharges;
        dashesUsedThisStage = 0;
        transform.position = new Vector3(0f, transform.position.y, transform.position.z);
        UpdateDashUI();
    }

    private void UpdateDashUI()
    {
        if (dashStatusText != null)
        {
            if (isQteActive)
            {
                dashStatusText.text = $"Dashes: {dashCharges} (QTE!)";
            }
            else if (dashesUsedThisStage >= maxDashesPerStage)
            {
                dashStatusText.text = $"Dashes: {dashCharges} (Used)";
            }
            else if (dashCharges > 0)
            {
                dashStatusText.text = $"Dashes: {dashCharges} [Shift]";
            }
            else
            {
                dashStatusText.text = "Dashes: 0";
            }
        }

        if (dashProgressFill != null)
        {
            dashProgressFill.fillAmount = Mathf.Clamp01((float)dashProgressCurrent / dashProgressTarget);
        }

        if (dashProgressText != null)
        {
            dashProgressText.text = $"{dashProgressCurrent} / {dashProgressTarget}";
        }
    }
}
