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
        StageConfig fallbackStage = new StageConfig
        {
            pattern = BrickPattern.FullGrid,
            rows = rows,
            columns = columns,
            minBrickHealth = 1,
            maxBrickHealth = scaleHealthByRow ? maxRowHealth : 1
        };

        return SpawnStage(fallbackStage);
    }

    public int SpawnStage(StageConfig stage)
    {
        ClearBricks();

        if (stage == null)
        {
            Debug.LogError("BrickSpawner: StageConfig is null!");
            return 0;
        }

        if (brickPrefab == null)
        {
            Debug.LogError("BrickSpawner: brickPrefab is not assigned in the Inspector!");
            return 0;
        }

        int stageRows = Mathf.Max(1, stage.rows);
        int stageCols = Mathf.Max(1, stage.columns);

        BoxCollider2D brickCol = brickPrefab.GetComponent<BoxCollider2D>();
        Vector2 brickSize = brickCol != null
            ? Vector2.Scale(brickCol.size, brickPrefab.transform.localScale)
            : (Vector2)brickPrefab.transform.localScale;
        float stepX = brickSize.x + spacing.x;
        float stepY = brickSize.y + spacing.y;

        float startX = -((stageCols - 1) * stepX) / 2f;
        int spawnedCount = 0;

        for (int row = 0; row < stageRows; row++)
        {
            float y = topY - (row * stepY);
            int rowHealth = CalculateRowHealth(stage, row, stageRows);

            for (int col = 0; col < stageCols; col++)
            {
                if (!ShouldSpawnBrick(stage.pattern, row, col, stageRows, stageCols))
                {
                    continue;
                }

                float x = startX + (col * stepX);
                Vector3 spawnPos = new Vector3(x, y, 0f);

                int brickHealth = rowHealth;
                if (stage.pattern == BrickPattern.BossWall && IsBossCore(row, col, stageRows, stageCols))
                {
                    brickHealth++;
                }

                Brick newBrick = Instantiate(brickPrefab, spawnPos, Quaternion.identity, transform);
                newBrick.SetHealth(brickHealth);
                spawnedCount++;
            }
        }

        return spawnedCount;
    }

    private int CalculateRowHealth(StageConfig stage, int row, int totalRows)
    {
        int minHp = Mathf.Max(1, stage.minBrickHealth);
        int maxHp = Mathf.Max(minHp, stage.maxBrickHealth);

        if (totalRows <= 1)
        {
            return maxHp;
        }

        // Top row (row 0) gets maxHp, bottom row gets minHp
        float t = 1f - ((float)row / (totalRows - 1));
        return Mathf.RoundToInt(Mathf.Lerp(minHp, maxHp, t));
    }

    private bool ShouldSpawnBrick(BrickPattern pattern, int row, int col, int totalRows, int totalCols)
    {
        switch (pattern)
        {
            case BrickPattern.Checkerboard:
                return (row + col) % 2 == 0;

            case BrickPattern.Pyramid:
                int maxInset = Mathf.Max(0, (totalCols - 2) / 2);
                int inset = Mathf.Min(row, maxInset);
                return col >= inset && col < totalCols - inset;

            case BrickPattern.Fortress:
                bool isInnerRow = row > 0 && row < totalRows - 1;
                bool isGapColumn = col == 1 || col == totalCols - 2;
                return !(isInnerRow && isGapColumn);

            case BrickPattern.BossWall:
            case BrickPattern.FullGrid:
            default:
                return true;
        }
    }

    private bool IsBossCore(int row, int col, int totalRows, int totalCols)
    {
        bool centerRow = row >= 1 && row <= totalRows - 2;
        bool centerCol = col >= 2 && col <= totalCols - 3;
        return centerRow && centerCol;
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
