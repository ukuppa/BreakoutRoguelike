using System;

public enum BrickPattern
{
    FullGrid,
    Checkerboard,
    Pyramid,
    Fortress,
    BossWall
}

[Serializable]
public class StageConfig
{
    public string stageName = "Stage 1";
    public bool isBossStage = false;
    public BrickPattern pattern = BrickPattern.FullGrid;
    public int rows = 3;
    public int columns = 7;
    public int minBrickHealth = 1;
    public int maxBrickHealth = 2;
    public float ballSpeedMultiplier = 1f;
}
