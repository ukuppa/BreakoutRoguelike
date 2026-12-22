using UnityEngine;

public class Brick : MonoBehaviour
{
    [Header("Brick Settings")]
    [SerializeField] private int maxHealth = 1;
    [SerializeField] private int scoreValue = 100;

    [Header("Visuals (Optional)")]
    [SerializeField] private Color[] healthColors;

    private int currentHealth;
    private bool isDestroyed = false;
    private SpriteRenderer spriteRenderer;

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
            TakeDamage(ball.Damage);
        }
    }

    public void TakeDamage(int amount)
    {
        if (isDestroyed)
        {
            return;
        }

        currentHealth -= amount;

        if (currentHealth <= 0)
        {
            isDestroyed = true;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnBrickDestroyed(scoreValue);
            }

            Destroy(gameObject);
        }
        else
        {
            UpdateVisual();
        }
    }

    private void UpdateVisual()
    {
        if (spriteRenderer == null || healthColors == null || healthColors.Length == 0)
        {
            return;
        }

        int colorIndex = Mathf.Clamp(currentHealth - 1, 0, healthColors.Length - 1);
        spriteRenderer.color = healthColors[colorIndex];
    }
}
