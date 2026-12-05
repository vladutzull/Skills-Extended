namespace SkillsExtended.Config.Skills;

public class StrengthData
{
    public bool Enabled { get; set; }
    public bool AlwaysLevelStrength { get; set; }
    public float BuffJumpHeightIncMax { get; set; }
    public float BuffLiftWeightIncMax { get; set; }
    public float BuffMeleePowerIncMax { get; set; }

    /// <summary>
    ///     Movement speed bonus in percentage points at elite level. The native
    ///     <c>StrengthBuffSprintSpeedInc</c> merges movement and sprint, so each effect gets
    ///     its own setting and synthetic buff.
    /// </summary>
    public float BuffMovementSpeedIncMax { get; set; } = 20f;

    public float BuffSprintSpeedIncMax { get; set; } = 20f;
    public float BuffThrowDistanceIncMax { get; set; }
    public float BuffAimFatigueMax { get; set; }
    public float BuffMeleeCritsPerLevel { get; set; }
    public float BuffMeleeCritsEliteBonus { get; set; }
    public float ColliderSpeedBuffMax { get; set; }
}