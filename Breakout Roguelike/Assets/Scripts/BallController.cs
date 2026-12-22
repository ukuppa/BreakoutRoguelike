using UnityEngine;

public class  BallController :MonoBehaviour

{
    [Header("Ball Settings")] 
    [SerializeField] private float speed = 8f;
    [SerializeField] private int damage = 1;

    public int Damage => damage;
    [Header("Launch Settings")]
    [SerializeField] private Transform paddleTransform;
    [SerializeField] private Vector2 paddleOffset = new Vector2(0f, 0.5f);

    [Header("Bounce Settings")]
    [SerializeField] private float positionInfluence = 0.5f;
    [SerializeField] private float velocityInfluence = 0.05f;
    [SerializeField] private float maxHorizontalBounce = 1.2f;

    private Rigidbody2D rb;
    private PaddleController paddleController;
    private bool isLaunched = false;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        paddleController = paddleTransform.GetComponent<PaddleController>();
    }

    void Update()
    {
        if (GameManager.Instance != null && !GameManager.Instance.IsPlaying)
        {
            return;
        }

        if (!isLaunched)
        {
            transform.position = (Vector2)paddleTransform.position + paddleOffset;
            if (Input.GetKeyDown(KeyCode.Space))
            {
                LaunchBall();
            }
        }
    }

     void FixedUpdate()
    {
        if (isLaunched)
        {
            rb.linearVelocity = rb.linearVelocity.normalized * speed;
        }
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (isLaunched && collision.transform == paddleTransform)
        {
            float hitOffset = transform.position.x - paddleTransform.position.x;
            float halfWidth = collision.collider.bounds.extents.x;
            float normalizedOffset = Mathf.Clamp(hitOffset / halfWidth, -1f, 1f);

            float paddleVelocity = paddleController.CurrentVelocityX;

            float bounceX = (normalizedOffset * positionInfluence) + (paddleVelocity * velocityInfluence);
            bounceX = Mathf.Clamp(bounceX, -maxHorizontalBounce, maxHorizontalBounce);

            Vector2 bounceDirection = new Vector2(bounceX, 1f).normalized;
            rb.linearVelocity = bounceDirection * speed;
        }
    }

    public void ResetBall()
    {
        isLaunched = false;
        rb.linearVelocity = Vector2.zero;
        transform.position = (Vector2)paddleTransform.position + paddleOffset;
    }

    private void LaunchBall()
    {
        isLaunched = true;
        float randomX = Random.Range(-0.5f, 0.5f);
        Vector2 launchDirection = new Vector2(randomX, 1f).normalized;
        rb.linearVelocity = launchDirection * speed;
    }
}
