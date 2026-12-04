using System.Reflection;
using EFT;
using EFT.UI;
using HarmonyLib;
using SkillsExtended.Skills.SkillClasses.Physical;
using SPT.Reflection.Patching;
using UnityEngine;

namespace SkillsExtended.Skills.UI.Patches;

/// <summary>
///     Gives the synthetic stamina regeneration buff an icon. The game resolves icons by
///     <see cref="EBuffId" />, and no sprite exists for our id, so borrow the stamina
///     restoration icon instead of leaving the tile blank.
/// </summary>
internal class EnduranceStaminaRegenerationBuffIconPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(typeof(BuffIcon), nameof(BuffIcon.LoadBuffIcon));

    [PatchPrefix]
    public static bool Prefix(SkillManager.Buff buff, ref Sprite __result)
    {
        if (buff.Id != EnduranceStaminaRegeneration.BuffId) return true;

        __result = EFTHardSettings
            .Instance?.StaticIcons?.BuffIdSprites?.GetValueOrDefault(
                EBuffId.EnduranceBuffRestorationTimeRed
            );
        return false;
    }
}
