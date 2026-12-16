using UnityEngine;

public class KillZone : MonoBehaviour
{
    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.TryGetComponent(out BallController ball))
        {
            ball.ResetBall();
            // Later: notify GameManager to subtract 1 life here
        }
    }
}
