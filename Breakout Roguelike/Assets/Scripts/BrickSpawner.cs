using UnityEngine;

public class BrickSpawner : MonoBehaviour
{
    [Header("Prefab")]
    [SerializeField] private Brick brickPrefab;

    [Header("Grid Layout")]
    [SerializeField] private int rows = 4;
    [SerializeField] private int columns = 8;
    [SerializeField] private Vector2 spacing = new Vector2(0.2f, 0.2f);
    [SerializeField] private float topY = 3.8f;

    [Header("Difficulty")]
    [SerializeField] private bool scaleHealthByRow = true;
    [SerializeField] private int maxRowHealth = 3;

    void Start()
    {
        if (GameManager.Instance == null)
        {
            SpawnWave();
        }
    }

    public int SpawnWave()
    {
        ClearBricks();

        Vector2 brickSize = brickPrefab.transform.localScale;
        float stepX = brickSize.x + spacing.x;
        float stepY = brickSize.y + spacing.y;

        float startX = -((columns - 1) * stepX) / 2f;
        int spawnedCount = 0;

        for (int row = 0; row < rows; row++)
        {
            float y = topY - (row * stepY);
            int rowHealth = scaleHealthByRow ? Mathf.Clamp(rows - row, 1, maxRowHealth) : 1;

            for (int col = 0; col < columns; col++)
            {
                float x = startX + (col * stepX);
                Vector3 spawnPos = new Vector3(x, y, 0f);

                Brick newBrick = Instantiate(brickPrefab, spawnPos, Quaternion.identity, transform);
                newBrick.SetHealth(rowHealth);
                spawnedCount++;
            }
        }

        return spawnedCount;
    }

    private void ClearBricks()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            GameObject child = transform.GetChild(i).gameObject;
            child.SetActive(false);
            Destroy(child);
        }
    }
}
