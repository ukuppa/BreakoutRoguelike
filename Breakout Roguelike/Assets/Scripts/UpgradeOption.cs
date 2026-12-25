using System;
using UnityEngine;

public enum UpgradeType
{
    ScoreMultiplier,
    PaddleSize,
    DashCooldownReduction,
    ExtraLife,
    BallStrength
}

[Serializable]
public class UpgradeOption
{
    public string title;
    public string description;
    public UpgradeType type;
    public float value;
    public Sprite icon;
}
