using System.Reflection;
using EFT;
using EFT.UI;
using HarmonyLib;
using SkillsExtended.Skills.SkillClasses.Physical;
using SPT.Reflection.Patching;
using UnityEngine;

namespace SkillsExtended.Skills.UI.Patches;

/// <summary>
///     Gives the synthetic Strength movement and sprint buffs icons. The game resolves icons
///     by <see cref="EBuffId" />, and no sprite exists for our ids, so borrow the closest
///     native movement and sprint icons instead of leaving the tiles blank.
/// </summary>
internal class StrengthSpeedBonusBuffIconPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(typeof(BuffIcon), nameof(BuffIcon.LoadBuffIcon));

    [PatchPrefix]
    public static bool Prefix(SkillManager.Buff buff, ref Sprite __result)
    {
        EBuffId? icon =
            buff.Id == StrengthSpeedBonuses.MovementBuffId ? EBuffId.CovertMovementSpeed
            : buff.Id == StrengthSpeedBonuses.SprintBuffId ? EBuffId.StrengthBuffSprintSpeedInc
            : null;
        if (icon is null) return true;

        var sprite = EFTHardSettings
            .Instance?.StaticIcons?.BuffIdSprites?.GetValueOrDefault(icon.Value);
        if (sprite is null) return true;

        __result = sprite;
        return false;
    }
}
