using System;
using EFT;

namespace SkillsExtended.Skills.SkillClasses.Physical;

/// <summary>
///     Stamina regeneration bonus that the 4.1 client has no native buff for. A synthetic
///     simple buff is appended to Endurance so the bonus shows up as its own perk and its
///     value follows the skill level through the game's regular buff rule update.
/// </summary>
internal static class EnduranceStaminaRegeneration
{
    public const float MaxPerLevelPercent = 100f;

    /// <summary>
    ///     Synthetic buff id for the stamina regeneration bonus. The game's own enum ends at
    ///     128 and Health already uses 129, so the next value is free for us to use.
    /// </summary>
    public const EBuffId BuffId = (EBuffId)130;

    /// <summary>
    ///     Configured bonus in percentage points per level, normalized to the fraction that
    ///     <see cref="SkillManager.FloatBuff.PerLevel" /> expects. Returns
    ///     <see langword="false" /> when the skill is disabled or the configured value is zero.
    /// </summary>
    public static bool TryGetPerLevel(out float perLevel)
    {
        var endurance = SkillsExtendedPlugin.SkillData?.Endurance;
        perLevel = endurance == null || !endurance.Enabled
            ? 0f
            : Math.Clamp(endurance.StaminaRestorationPerLevel, 0f, MaxPerLevelPercent) / 100f;
        return perLevel > 0f;
    }

    /// <summary>
    ///     Builds the synthetic buff. <see cref="SkillManager.FloatBuff.PerLevel" /> installs
    ///     the game's own level rule, so the value updates exactly like a native buff.
    /// </summary>
    public static SkillManager.FloatBuff CreateBuff(float perLevel) =>
        new SkillManager.FloatBuff { Id = BuffId }.PerLevel(perLevel);

    /// <summary>
    ///     Current bonus as a fraction, read from the live buff so it always matches the
    ///     level the skill panel displays.
    /// </summary>
    public static bool TryGetBonus(SkillManager skills, out float bonus)
    {
        bonus = 0f;
        if (!TryGetPerLevel(out _)) return false;

        var buffs = skills?.Endurance?.Buffs;
        if (buffs == null) return false;

        foreach (var buff in buffs)
        {
            if (buff.Id != BuffId) continue;
            if (buff is not SkillManager.FloatBuff floatBuff) continue;

            bonus = floatBuff.Value;
            return bonus > 0f;
        }

        return false;
    }
}
