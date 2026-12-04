using EFT;
using SkillsExtended;
using SkillsExtended.Config;
using SkillsExtended.Skills.SkillClasses.Physical;
using SkillsExtended.Skills.SkillClasses.Physical.Patches;

public static class EnduranceStaminaRegenerationChecks
{
    public static void Run(SkillsConfig config, Action<bool, string> check)
    {
        var endurance = config.Endurance;
        var originalEnabled = endurance.Enabled;
        var originalPerLevel = endurance.StaminaRestorationPerLevel;
        try
        {
            endurance.Enabled = true;
            endurance.StaminaRestorationPerLevel = 1f;

            check(
                EnduranceStaminaRegeneration.TryGetPerLevel(out var perLevel)
                    && Math.Abs(perLevel - 0.01f) < 0.0001f,
                "One percent per level normalizes to the native buff fraction"
            );

            var skills = new SkillManager();
            var buffs = EnduranceSkill.GetBuffs(skills);
            var synthetic = buffs
                .OfType<SkillManager.FloatBuff>()
                .SingleOrDefault(buff => buff.Id == EnduranceStaminaRegeneration.BuffId);
            check(
                buffs.Length == 7 && buffs[^1].Id == EnduranceStaminaRegeneration.BuffId,
                "Stamina regeneration gets its own buff entry"
            );
            check(
                synthetic != null && synthetic.BuffType == SkillManager.EBuffType.Simple,
                "Stamina regeneration is a normal buff"
            );
            check(
                synthetic != null && Math.Abs(synthetic.PerLevelValue - 0.01f) < 0.0001f,
                "Stamina regeneration buff follows the configured per-level value"
            );

            var physical = WithBuff(new SkillManager.FloatBuff
            {
                Id = EnduranceStaminaRegeneration.BuffId,
                Value = 0.5f,
            });
            check(
                Math.Abs(Apply(physical, 10f) - 15f) < 0.0001f,
                "A 50 percent regeneration bonus multiplies restoration by 1.5"
            );

            var fractional = WithBuff(new SkillManager.FloatBuff
            {
                Id = EnduranceStaminaRegeneration.BuffId,
                Value = 0.125f,
            });
            check(
                Math.Abs(Apply(fractional, 80f) - 90f) < 0.0001f,
                "Fractional regeneration bonuses scale restoration"
            );

            var idle = WithBuff(new SkillManager.FloatBuff
            {
                Id = EnduranceStaminaRegeneration.BuffId,
                Value = 0f,
            });
            check(
                Apply(idle, 10f) == 10f,
                "Level zero keeps vanilla stamina restoration"
            );

            check(
                Apply(new Physical(), 10f) == 10f,
                "A missing regeneration buff keeps vanilla stamina restoration"
            );
            check(
                Apply(physical, 0f) == 0f,
                "Zero stamina restoration stays zero"
            );

            endurance.Enabled = false;
            check(
                Apply(physical, 10f) == 10f,
                "Disabled Endurance keeps vanilla stamina restoration"
            );

            endurance.Enabled = true;
            endurance.StaminaRestorationPerLevel = 0f;
            check(
                EnduranceSkill.GetBuffs(skills).Length == 6,
                "Zero stamina regeneration adds no extra buff entry"
            );
            check(
                Apply(physical, 10f) == 10f,
                "Zero stamina regeneration keeps vanilla stamina restoration"
            );

            endurance.StaminaRestorationPerLevel = -5f;
            check(
                EnduranceSkill.GetBuffs(skills).Length == 6,
                "Negative stamina regeneration adds no extra buff entry"
            );

            endurance.StaminaRestorationPerLevel = 250f;
            check(
                EnduranceStaminaRegeneration.TryGetPerLevel(out var capped)
                    && Math.Abs(capped - 1f) < 0.0001f,
                "Stamina regeneration caps at 100 percent per level"
            );
        }
        finally
        {
            endurance.Enabled = originalEnabled;
            endurance.StaminaRestorationPerLevel = originalPerLevel;
        }
    }

    private static Physical WithBuff(SkillManager.FloatBuff buff)
    {
        var physical = new Physical();
        physical._player.Skills.Endurance.Buffs = [buff];
        return physical;
    }

    private static float Apply(Physical physical, float restoration)
    {
        EnduranceStaminaRestorationPatch.Postfix(physical, ref restoration);
        return restoration;
    }
}
