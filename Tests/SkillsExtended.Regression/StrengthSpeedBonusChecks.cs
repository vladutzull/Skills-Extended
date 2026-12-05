using EFT;
using SkillsExtended;
using SkillsExtended.Config;
using SkillsExtended.Config.Skills;
using SkillsExtended.Skills.SkillClasses.Physical;
using SkillsExtended.Skills.Strength.Patches;

public static class StrengthSpeedBonusChecks
{
    public static void Run(SkillsConfig config, Action<bool, string> check)
    {
        var strength = config.Strength;
        var originalEnabled = strength.Enabled;
        var originalMovement = strength.BuffMovementSpeedIncMax;
        var originalSprint = strength.BuffSprintSpeedIncMax;
        try
        {
            var defaults = new StrengthData();
            check(
                Math.Abs(defaults.BuffMovementSpeedIncMax - 20f) < 0.0001f
                    && Math.Abs(defaults.BuffSprintSpeedIncMax - 20f) < 0.0001f,
                "Missing settings default to a twenty percent elite cap"
            );

            strength.Enabled = true;
            strength.BuffMovementSpeedIncMax = 20f;
            strength.BuffSprintSpeedIncMax = 20f;
            check(
                StrengthSpeedBonuses.TryGetMovementMax(out var movementMax)
                    && Math.Abs(movementMax - 20f) < 0.0001f,
                "Movement cap reads the configured percentage"
            );
            check(
                StrengthSpeedBonuses.TryGetSprintMax(out var sprintMax)
                    && Math.Abs(sprintMax - 20f) < 0.0001f,
                "Sprint cap reads the configured percentage"
            );
            check(
                Math.Abs(StrengthSpeedBonuses.PerLevelPercent(20f) - 0.4f) < 0.0001f,
                "A twenty percent elite cap is 0.4 percent per level"
            );

            var skills = new SkillManager();
            skills.SkillsExtendedManager = new(skills, config);
            var buffs = StrengthSkill.GetBuffs(skills);
            var movement = buffs
                .OfType<SkillManager.FloatBuff>()
                .SingleOrDefault(buff => buff.Id == StrengthSpeedBonuses.MovementBuffId);
            var sprint = buffs
                .OfType<SkillManager.FloatBuff>()
                .SingleOrDefault(buff => buff.Id == StrengthSpeedBonuses.SprintBuffId);
            check(
                buffs.Length == 11
                    && buffs[^2].Id == StrengthSpeedBonuses.MovementBuffId
                    && buffs[^1].Id == StrengthSpeedBonuses.SprintBuffId,
                "Movement and sprint get separate buff entries"
            );
            check(
                movement != null && Math.Abs(movement.MaxValue - 0.2f) < 0.0001f,
                "Movement buff caps at the configured twenty percent"
            );
            check(
                sprint != null && Math.Abs(sprint.MaxValue - 0.2f) < 0.0001f,
                "Sprint buff caps at the configured twenty percent"
            );
            check(
                movement != null
                    && sprint != null
                    && movement.BuffType == SkillManager.EBuffType.Simple
                    && sprint.BuffType == SkillManager.EBuffType.Simple,
                "Both speed bonuses are normal perks"
            );

            var context = new MovementContext
            {
                _player = new Player { IsYourPlayer = true, Skills = skills },
            };
            skills.Strength.Buffs =
            [
                new SkillManager.FloatBuff
                {
                    Id = StrengthSpeedBonuses.MovementBuffId,
                    Value = 0.2f,
                },
                new SkillManager.FloatBuff
                {
                    Id = StrengthSpeedBonuses.SprintBuffId,
                    Value = 0.2f,
                },
            ];

            var movementSpeed = 5f;
            StrengthMovementSpeedPatch.Postfix(context, context._player, ref movementSpeed);
            check(
                Math.Abs(movementSpeed - 6f) < 0.0001f,
                "A twenty percent movement bonus multiplies walk speed by 1.2"
            );

            var sprintSpeed = 5f;
            StrengthSprintSpeedPatch.Postfix(context, context._player, ref sprintSpeed);
            check(
                Math.Abs(sprintSpeed - 6f) < 0.0001f,
                "A twenty percent sprint bonus multiplies sprint speed by 1.2"
            );

            skills.Strength.Buffs =
            [
                new SkillManager.FloatBuff
                {
                    Id = StrengthSpeedBonuses.MovementBuffId,
                    Value = 0.2f,
                },
            ];
            sprintSpeed = 5f;
            StrengthSprintSpeedPatch.Postfix(context, context._player, ref sprintSpeed);
            check(
                Math.Abs(sprintSpeed - 5f) < 0.0001f,
                "The movement bonus leaves sprint speed alone"
            );

            skills.Strength.Buffs =
            [
                new SkillManager.FloatBuff
                {
                    Id = StrengthSpeedBonuses.SprintBuffId,
                    Value = 0.2f,
                },
            ];
            movementSpeed = 5f;
            StrengthMovementSpeedPatch.Postfix(context, context._player, ref movementSpeed);
            check(
                Math.Abs(movementSpeed - 5f) < 0.0001f,
                "The sprint bonus leaves movement speed alone"
            );

            skills.Strength.Buffs =
            [
                new SkillManager.FloatBuff
                {
                    Id = StrengthSpeedBonuses.MovementBuffId,
                    Value = 0.125f,
                },
            ];
            movementSpeed = 80f;
            StrengthMovementSpeedPatch.Postfix(context, context._player, ref movementSpeed);
            check(
                Math.Abs(movementSpeed - 90f) < 0.0001f,
                "Fractional movement bonuses scale walk speed"
            );

            skills.Strength.Buffs =
            [
                new SkillManager.FloatBuff
                {
                    Id = StrengthSpeedBonuses.MovementBuffId,
                    Value = 0f,
                },
            ];
            movementSpeed = 10f;
            StrengthMovementSpeedPatch.Postfix(context, context._player, ref movementSpeed);
            check(
                movementSpeed == 10f,
                "Level zero keeps vanilla walk speed"
            );

            skills.Strength.Buffs = [];
            movementSpeed = 10f;
            StrengthMovementSpeedPatch.Postfix(context, context._player, ref movementSpeed);
            check(
                movementSpeed == 10f,
                "A missing movement buff keeps vanilla walk speed"
            );

            skills.Strength.Buffs =
            [
                new SkillManager.FloatBuff
                {
                    Id = StrengthSpeedBonuses.MovementBuffId,
                    Value = 0.2f,
                },
            ];
            context._player.IsYourPlayer = false;
            movementSpeed = 10f;
            StrengthMovementSpeedPatch.Postfix(context, context._player, ref movementSpeed);
            check(
                movementSpeed == 10f,
                "Remote actors keep vanilla walk speed"
            );
            context._player.IsYourPlayer = true;

            strength.Enabled = false;
            movementSpeed = 10f;
            StrengthMovementSpeedPatch.Postfix(context, context._player, ref movementSpeed);
            check(
                movementSpeed == 10f,
                "Disabled Strength keeps vanilla walk speed"
            );
            strength.Enabled = true;

            movementSpeed = 0f;
            StrengthMovementSpeedPatch.Postfix(context, context._player, ref movementSpeed);
            check(
                movementSpeed == 0f,
                "Zero walk speed stays zero"
            );

            strength.BuffMovementSpeedIncMax = 250f;
            check(
                StrengthSpeedBonuses.TryGetMovementMax(out var capped)
                    && Math.Abs(capped - 100f) < 0.0001f,
                "Movement caps at one hundred percent"
            );

            strength.BuffMovementSpeedIncMax = -5f;
            strength.BuffSprintSpeedIncMax = 0f;
            check(
                !StrengthSpeedBonuses.TryGetMovementMax(out _),
                "Negative movement caps add no buff"
            );
            check(
                !StrengthSpeedBonuses.TryGetSprintMax(out _),
                "Zero sprint caps add no buff"
            );
            check(
                StrengthSkill.GetBuffs(skills).Length == 9,
                "Zero or negative caps keep the native buff list"
            );
        }
        finally
        {
            strength.Enabled = originalEnabled;
            strength.BuffMovementSpeedIncMax = originalMovement;
            strength.BuffSprintSpeedIncMax = originalSprint;
        }
    }
}
