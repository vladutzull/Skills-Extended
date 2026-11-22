using System;
using System.Collections.Generic;
using EFT;
using SkillsExtended.Extensions;

namespace SkillsExtended.Skills.SkillClasses.Physical;

public class HealthSkill(SkillManager skillManager)
    : Skill(
        skillManager,
        ESkillId.Health,
        ESkillClass.Physical,
        GetActions(skillManager),
        GetBuffs(skillManager)
    )
{
    private static readonly ESkillId[] SkillsRelatedToHealth =
    [
        ESkillId.Endurance,
        ESkillId.Strength,
        ESkillId.Vitality,
    ];

    internal static SkillManager.SkillAction[] GetActions(SkillManager skillManager)
    {
        return
        [
            skillManager
                .SkillProgress.Where(IsSkillRelatedToHealth)
                .Factor(skillManager.Settings.Health.SkillProgress),
        ];
    }

    internal static SkillManager.Buff[] GetBuffs(SkillManager skillManager)
    {
        var data = SkillsExtendedPlugin.SkillData.Health;

        var buffs = new List<SkillManager.Buff>
        {
            skillManager.HealthBreakChanceRed.PerLevel(
                data.BreakChanceRedPerLevel.NormalizeToPercentage()
            ),
            skillManager.HealthEnergy.PerLevel(data.EnergyPerLevel.NormalizeToPercentage()),
            skillManager.HealthHydration.PerLevel(data.HydrationPerLevel.NormalizeToPercentage()),
            skillManager.HealthEliteAbsorbDamage,
        };

        // The health bonus is its own elite perk, so it gets its own buff entry instead of
        // being appended to the damage absorption tooltip.
        if (HealthElite.TryGetMaxHealthPercent(out _))
            buffs.Add(HealthElite.CreateMaxHealthBuff());

        return buffs.ToArray();
    }

    private static bool IsSkillRelatedToHealth(Skill skill)
    {
        return Array.IndexOf(SkillsRelatedToHealth, skill.Id) >= 0;
    }
}
