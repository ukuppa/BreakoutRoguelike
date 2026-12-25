using UnityEngine;

public class Brick : MonoBehaviour
{
    [Header("Brick Settings")]
    [SerializeField] private int maxHealth = 1;
    [SerializeField] private int scoreValue = 100;

    [Header("Visuals")]
    [SerializeField] private Sprite[] healthSprites;
    [SerializeField] private Color[] healthColors;

    [Header("Hit & Break FX")]
    [SerializeField] private Sprite hitSparksSprite;
    [SerializeField] private Sprite breakDebrisSprite;
    [SerializeField] private Sprite lightCrackSprite;
    [SerializeField] private Sprite heavyCrackSprite;

    private int currentHealth;
    private bool isDestroyed = false;
    private SpriteRenderer spriteRenderer;
    private SpriteRenderer crackOverlayRenderer;

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        currentHealth = maxHealth;
        UpdateVisual();
    }

    public void SetHealth(int health)
    {
        maxHealth = Mathf.Max(1, health);
        currentHealth = maxHealth;
        UpdateVisual();
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.TryGetComponent(out BallController ball))
        {
            Vector3 hitPos = collision.contactCount > 0
                ? (Vector3)collision.GetContact(0).point
                : transform.position;

            TakeDamage(ball.Damage, hitPos);
        }
    }

    public void TakeDamage(int amount)
    {
        TakeDamage(amount, transform.position);
    }

    public void TakeDamage(int amount, Vector3 hitPosition)
    {
        if (isDestroyed)
        {
            return;
        }

        currentHealth -= amount;

        if (currentHealth <= 0)
        {
            isDestroyed = true;

            SpriteBurstEffect.Spawn(hitSparksSprite, hitPosition, 0.18f, 0.55f, 1.1f, 6);
            SpriteBurstEffect.Spawn(breakDebrisSprite, transform.position, 0.28f, 0.75f, 1.35f, 5);

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnBrickDestroyed(scoreValue);
            }

            Destroy(gameObject);
        }
        else
        {
            SpriteBurstEffect.Spawn(hitSparksSprite, hitPosition, 0.16f, 0.45f, 0.95f, 6);
            UpdateVisual();
        }
    }

    private void UpdateVisual()
    {
        if (spriteRenderer == null)
        {
            return;
        }

        if (healthSprites != null && healthSprites.Length > 0)
        {
            int spriteIndex = Mathf.Clamp(currentHealth - 1, 0, healthSprites.Length - 1);
            if (healthSprites[spriteIndex] != null)
            {
                spriteRenderer.sprite = healthSprites[spriteIndex];
                spriteRenderer.color = Color.white;
                UpdateCrackOverlay();
                return;
            }
        }

        if (healthColors != null && healthColors.Length > 0)
        {
            int colorIndex = Mathf.Clamp(currentHealth - 1, 0, healthColors.Length - 1);
            spriteRenderer.color = healthColors[colorIndex];
        }

        UpdateCrackOverlay();
    }

    private void UpdateCrackOverlay()
    {
        bool isDamaged = currentHealth < maxHealth && currentHealth > 0;
        if (!isDamaged || (lightCrackSprite == null && heavyCrackSprite == null))
        {
            if (crackOverlayRenderer != null)
            {
                crackOverlayRenderer.enabled = false;
            }
            return;
        }

        if (crackOverlayRenderer == null)
        {
            GameObject overlayObj = new GameObject("CrackOverlay");
            overlayObj.transform.SetParent(transform, false);
            crackOverlayRenderer = overlayObj.AddComponent<SpriteRenderer>();
            crackOverlayRenderer.sortingOrder = spriteRenderer.sortingOrder + 1;
            crackOverlayRenderer.color = new Color(1f, 1f, 1f, 0.78f);
        }

        bool useHeavyCrack = maxHealth >= 3 && currentHealth == 1 && heavyCrackSprite != null;
        crackOverlayRenderer.sprite = useHeavyCrack ? heavyCrackSprite : (lightCrackSprite != null ? lightCrackSprite : heavyCrackSprite);
        crackOverlayRenderer.enabled = true;
    }
}
