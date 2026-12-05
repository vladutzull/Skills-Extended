using System.Reflection;
using System.Text.RegularExpressions;
using EFT;
using EFT.UI;
using HarmonyLib;
using SkillsExtended.Skills.Core;
using SkillsExtended.Skills.SkillClasses.Physical;
using SPT.Reflection.Patching;

namespace SkillsExtended.Skills.UI.Patches;

/// <summary>
///     Shows the configured values in buff descriptions that the game stores without a
///     numeric placeholder: the elite repair-wear chance, the Health damage absorption, the
///     Health body part health bonus, the Endurance stamina regeneration bonus and the two
///     Strength speed bonuses.
/// </summary>
internal class BuffDescriptionPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(typeof(BuffIcon), nameof(BuffIcon.GetBuffDescription));

    [PatchPrefix]
    public static bool Prefix(SkillManager.Buff buff, ref string __result)
    {
        if (buff.Id == EBuffId.HealthEliteAbsorbDamage)
        {
            // Absorption and body part health are separate elite perks, so this tooltip only
            // carries the absorption value.
            if (!HealthElite.TryGetAbsorbPercent(out var absorb)) return true;

            var description = buff.Id.ToString().Localized();
            var value = "[" + HealthElite.Format(absorb) + "%]";
            description = Regex.IsMatch(description, @"\[[^\]]*\]")
                ? Regex.Replace(description, @"\[[^\]]*\]", value)
                : description + " " + value;

            __result = description.Replace("[", "<color=#54c1ff>").Replace("]", "</color>");
            return false;
        }

        if (buff.Id == HealthElite.MaxHealthBuffId)
        {
            HealthElite.TryGetMaxHealthPercent(out var maxHealth);
            var text = LocalizedText.Get(
                "SkillsExtended.HealthEliteMaxHealth",
                HealthElite.Format(maxHealth)
            );

            __result = text.Replace("[", "<color=#54c1ff>").Replace("]", "</color>");
            return false;
        }

        if (buff.Id == EnduranceStaminaRegeneration.BuffId)
        {
            var text = LocalizedText.Get(
                "SkillsExtended.EnduranceStaminaRegeneration",
                buff.ValueObj
            );

            __result = text.Replace("[", "<color=#54c1ff>").Replace("]", "</color>");
            return false;
        }

        if (buff.Id == StrengthSpeedBonuses.MovementBuffId)
        {
            StrengthSpeedBonuses.TryGetMovementMax(out var movementMax);
            var text = LocalizedText.Get(
                "SkillsExtended.StrengthMovementSpeed",
                buff.ValueObj,
                StrengthSpeedBonuses.PerLevelPercent(movementMax),
                movementMax
            );

            __result = text.Replace("[", "<color=#54c1ff>").Replace("]", "</color>");
            return false;
        }

        if (buff.Id == StrengthSpeedBonuses.SprintBuffId)
        {
            StrengthSpeedBonuses.TryGetSprintMax(out var sprintMax);
            var text = LocalizedText.Get(
                "SkillsExtended.StrengthSprintSpeed",
                buff.ValueObj,
                StrengthSpeedBonuses.PerLevelPercent(sprintMax),
                sprintMax
            );

            __result = text.Replace("[", "<color=#54c1ff>").Replace("]", "</color>");
            return false;
        }

        if (!NativeRepairWear.TryGetBuffField(buff.Id, out var field)) return true;

        var nativeValue = NativeRepairWear.GetValue(field);
        var nativeText = buff.Id.ToString().Localized();
        nativeText = Regex.Replace(
            nativeText,
            @"\[[^\]]*\]",
            "[" + NativeRepairWear.Format(nativeValue) + "%]"
        );
        nativeText = nativeText.Replace("[", "<color=#54c1ff>").Replace("]", "</color>");
        __result = nativeText.Contains("{0")
            ? string.Format(nativeText, buff.ValueObj)
            : nativeText;
        return false;
    }
}
