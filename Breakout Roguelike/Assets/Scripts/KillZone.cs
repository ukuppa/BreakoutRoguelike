using UnityEngine;

public class KillZone : MonoBehaviour
{
    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.TryGetComponent(out BallController ball))
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnBallLost(ball);
            }
            else
            {
                ball.ResetBall();
            }
        }
    }
}
