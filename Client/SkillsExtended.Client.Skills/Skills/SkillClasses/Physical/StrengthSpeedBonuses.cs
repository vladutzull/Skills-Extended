using System;
using EFT;
using SkillsExtended.Config.Skills;

namespace SkillsExtended.Skills.SkillClasses.Physical;

/// <summary>
///     Movement and sprint speed bonuses that the 4.1 client declares in one native Strength
///     buff whose tooltip merges both effects. Two synthetic buffs keep the bonuses separate
///     so each one can be displayed, configured and applied on its own.
/// </summary>
internal static class StrengthSpeedBonuses
{
    public const float MaxPercent = 100f;

    /// <summary>
    ///     <see cref="SkillManager.FloatBuff.Max" /> divides its value by 50, so a maximum
    ///     bonus is reached at skill level 50 (the elite level).
    /// </summary>
    public const float LevelsToMaximum = 50f;

    /// <summary>
    ///     Synthetic buff ids for the movement and sprint bonuses. The game's own enum ends at
    ///     128 and Health (129) and Endurance (130) already use the next two values.
    /// </summary>
    public const EBuffId MovementBuffId = (EBuffId)131;

    public const EBuffId SprintBuffId = (EBuffId)132;

    /// <summary>
    ///     Configured movement bonus in percentage points at elite level. Returns
    ///     <see langword="false" /> when Strength is disabled or the configured value is zero.
    /// </summary>
    public static bool TryGetMovementMax(out float percent) =>
        TryGetMax(data => data.BuffMovementSpeedIncMax, out percent);

    /// <summary>
    ///     Configured sprint bonus in percentage points at elite level.
    /// </summary>
    public static bool TryGetSprintMax(out float percent) =>
        TryGetMax(data => data.BuffSprintSpeedIncMax, out percent);

    /// <summary>
    ///     Percentage points gained per level for a maximum bonus.
    /// </summary>
    public static float PerLevelPercent(float maxPercent) => maxPercent / LevelsToMaximum;

    /// <summary>
    ///     Builds the movement buff. <see cref="SkillManager.FloatBuff.Max" /> installs the
    ///     game's own level rule, so the value updates exactly like a native buff.
    /// </summary>
    public static SkillManager.FloatBuff CreateMovementBuff(float maxPercent) =>
        new SkillManager.FloatBuff { Id = MovementBuffId }.Max(maxPercent / 100f);

    /// <summary>
    ///     Builds the sprint buff.
    /// </summary>
    public static SkillManager.FloatBuff CreateSprintBuff(float maxPercent) =>
        new SkillManager.FloatBuff { Id = SprintBuffId }.Max(maxPercent / 100f);

    /// <summary>
    ///     Current movement bonus as a fraction, read from the live buff so it always matches
    ///     the level the skill panel displays.
    /// </summary>
    public static bool TryGetMovementBonus(SkillManager skills, out float bonus) =>
        TryGetBonus(skills, MovementBuffId, out bonus) && TryGetMovementMax(out _);

    /// <summary>
    ///     Current sprint bonus as a fraction.
    /// </summary>
    public static bool TryGetSprintBonus(SkillManager skills, out float bonus) =>
        TryGetBonus(skills, SprintBuffId, out bonus) && TryGetSprintMax(out _);

    /// <summary>
    ///     Multiplier for the root motion of the local player while sprinting. Sprint is the
    ///     only state that uses the sprint perk, and remote actors keep the vanilla motion.
    /// </summary>
    public static bool TryGetSprintMotionScale(Player player, EPlayerState state, out float scale)
    {
        scale = 1f;
        if (player == null || !player.IsYourPlayer) return false;
        if (state != EPlayerState.Sprint) return false;
        if (!TryGetSprintBonus(player.Skills, out var bonus)) return false;

        scale = 1f + bonus;
        return true;
    }

    /// <summary>
    ///     Real sprint speed cap after the configured bonus. Sprint is the only state that
    ///     uses the sprint perk, and remote actors keep the vanilla cap.
    /// </summary>
    public static bool TryGetSprintCap(float baseSpeed, Player player, EPlayerState state, out float speed)
    {
        speed = baseSpeed;
        if (baseSpeed <= 0f || player == null || !player.IsYourPlayer) return false;
        if (state != EPlayerState.Sprint) return false;
        if (!TryGetSprintBonus(player.Skills, out var bonus)) return false;

        speed = baseSpeed * (1f + bonus);
        return true;
    }

    private static bool TryGetMax(Func<StrengthData, float> selector, out float percent)
    {
        var strength = SkillsExtendedPlugin.SkillData?.Strength;
        percent = strength == null || !strength.Enabled
            ? 0f
            : Math.Clamp(selector(strength), 0f, MaxPercent);
        return percent > 0f;
    }

    private static bool TryGetBonus(SkillManager skills, EBuffId id, out float bonus)
    {
        bonus = 0f;
        var buffs = skills?.Strength?.Buffs;
        if (buffs == null) return false;

        foreach (var buff in buffs)
        {
            if (buff.Id != id) continue;
            if (buff is not SkillManager.FloatBuff floatBuff) continue;

            bonus = floatBuff.Value;
            return bonus > 0f;
        }

        return false;
    }
}
