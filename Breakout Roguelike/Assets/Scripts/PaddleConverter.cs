using UnityEngine;

public class PaddleController : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 12f;
    [SerializeField] private float boundaryX = 7.5f;

    public float CurrentVelocityX { get; private set; }

    void Update()
    {
        float previousX = transform.position.x;

        float horizontalInput = Input.GetAxisRaw("Horizontal");
        transform.Translate(Vector3.right * horizontalInput * moveSpeed * Time.deltaTime);

        float clampedX = Mathf.Clamp(transform.position.x, -boundaryX, boundaryX);
        transform.position = new Vector3(clampedX, transform.position.y, transform.position.z);

        if (Time.deltaTime > 0f)
        {
            CurrentVelocityX = (transform.position.x - previousX) / Time.deltaTime;
        }
    }
}