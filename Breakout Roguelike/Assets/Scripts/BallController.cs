using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
public class BallController : MonoBehaviour
{
    [Header("Ball Settings")]
    [SerializeField] private float baseSpeed = 6f;
    [SerializeField] private int baseDamage = 1;

    public int Damage => currentDamage;
    public float CurrentSpeed => currentSpeed;
    public bool IsLaunched => isLaunched;
    public Vector2 CurrentVelocity => rb != null ? rb.linearVelocity : Vector2.zero;
    public float Radius => circleCollider != null ? circleCollider.radius * Mathf.Max(transform.lossyScale.x, transform.lossyScale.y) : 0.2f;

    [Header("Launch Settings")]
    [SerializeField] private Transform paddleTransform;
    [SerializeField] private Vector2 paddleOffset = new Vector2(0f, 0.5f);

    [Header("Bounce Settings")]
    [SerializeField] private float positionInfluence = 0.5f;
    [SerializeField] private float velocityInfluence = 0.05f;
    [SerializeField] private float maxHorizontalBounce = 1.2f;
    [SerializeField] private float minVerticalRatio = 0.2f;

    [Header("Visuals")]
    [SerializeField] private Sprite baseBallSprite;
    [SerializeField] private Sprite heavyBallSprite;
    [SerializeField] private Sprite trailDotSprite;
    [SerializeField] private float trailSpawnInterval = 0.035f;
    [SerializeField] private GameObject launchPromptUI;

    private Rigidbody2D rb;
    private CircleCollider2D circleCollider;
    private SpriteRenderer spriteRenderer;
    private PaddleController paddleController;
    private float currentSpeed;
    private int currentDamage;
    private float trailTimer;
    private bool isLaunched = false;
    private Vector2 lastValidDirection = Vector2.up;
    private int launchLockFrames;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        circleCollider = GetComponent<CircleCollider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        if (paddleTransform != null)
        {
            paddleController = paddleTransform.GetComponent<PaddleController>();
        }
        else
        {
            paddleController = FindFirstObjectByType<PaddleController>();
            if (paddleController != null)
            {
                paddleTransform = paddleController.transform;
            }
        }

        currentSpeed = baseSpeed;
        currentDamage = baseDamage;
        UpdateBallVisual();
    }

    void Update()
    {
        bool isPlaying = GameManager.Instance == null || GameManager.Instance.IsPlaying;
        if (launchPromptUI != null)
        {
            bool shouldShow = isPlaying && !isLaunched;
            if (launchPromptUI.activeSelf != shouldShow)
            {
                launchPromptUI.SetActive(shouldShow);
            }
        }

        if (!isPlaying)
        {
            return;
        }

        if (!isLaunched)
        {
            if (paddleTransform != null)
            {
                transform.position = (Vector2)paddleTransform.position + paddleOffset;
            }

            if (launchLockFrames > 0)
            {
                launchLockFrames--;
            }
            else if (Input.GetKeyDown(KeyCode.Space))
            {
                LaunchBall();
            }
        }
        else if (trailDotSprite != null && currentDamage <= 1)
        {
            trailTimer -= Time.deltaTime;
            if (trailTimer <= 0f)
            {
                trailTimer = trailSpawnInterval;
                SpriteBurstEffect.Spawn(trailDotSprite, transform.position, 0.16f, 0.75f, 0.15f, 2);
            }
        }
    }

    void FixedUpdate()
    {
        if (isLaunched)
        {
            Vector2 vel = rb.linearVelocity;
            Vector2 dir = vel.sqrMagnitude > 0.001f ? vel.normalized : lastValidDirection;

            if (Mathf.Abs(dir.y) < minVerticalRatio)
            {
                float ySign = dir.y >= 0f ? 1f : -1f;
                dir = new Vector2(dir.x, ySign * minVerticalRatio).normalized;
            }

            lastValidDirection = dir;
            rb.linearVelocity = dir * currentSpeed;

            // Orient the Heavy Ball fireball so its flame trail streams behind its velocity
            if (currentDamage > 1 && heavyBallSprite != null)
            {
                float angle = Mathf.Atan2(-dir.y, -dir.x) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.Euler(0f, 0f, angle);
            }
        }
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (isLaunched && paddleTransform != null && collision.transform == paddleTransform)
        {
            float hitOffset = transform.position.x - paddleTransform.position.x;
            float halfWidth = collision.collider.bounds.extents.x;
            float normalizedOffset = Mathf.Clamp(hitOffset / halfWidth, -1f, 1f);

            float paddleVelocity = paddleController != null ? paddleController.CurrentVelocityX : 0f;

            float bounceX = (normalizedOffset * positionInfluence) + (paddleVelocity * velocityInfluence);
            bounceX = Mathf.Clamp(bounceX, -maxHorizontalBounce, maxHorizontalBounce);

            Vector2 bounceDirection = new Vector2(bounceX, 1f).normalized;
            lastValidDirection = bounceDirection;
            rb.linearVelocity = bounceDirection * currentSpeed;
        }
    }

    public void SetSpeedMultiplier(float multiplier)
    {
        currentSpeed = baseSpeed * Mathf.Max(0.1f, multiplier);
    }

    public void AddDamage(int amount)
    {
        currentDamage += Mathf.Max(0, amount);
        UpdateBallVisual();
    }

    public void ResetSpeed()
    {
        currentSpeed = baseSpeed;
    }

    public void ResetUpgrades()
    {
        currentSpeed = baseSpeed;
        currentDamage = baseDamage;
        transform.rotation = Quaternion.identity;
        UpdateBallVisual();
    }

    public void ResetBall()
    {
        isLaunched = false;
        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;
        trailTimer = 0f;
        lastValidDirection = Vector2.up;
        launchLockFrames = 1;
        transform.rotation = Quaternion.identity;

        if (paddleTransform != null)
        {
            transform.position = (Vector2)paddleTransform.position + paddleOffset;
        }
    }

    private void LaunchBall()
    {
        isLaunched = true;
        float randomX = Random.Range(-0.5f, 0.5f);
        Vector2 launchDirection = new Vector2(randomX, 1f).normalized;
        lastValidDirection = launchDirection;
        rb.linearVelocity = launchDirection * currentSpeed;
    }

    private void UpdateBallVisual()
    {
        if (spriteRenderer == null)
        {
            return;
        }

        if (currentDamage > 1 && heavyBallSprite != null)
        {
            spriteRenderer.sprite = heavyBallSprite;
        }
        else if (baseBallSprite != null)
        {
            spriteRenderer.sprite = baseBallSprite;
            transform.rotation = Quaternion.identity;
        }
    }
}
