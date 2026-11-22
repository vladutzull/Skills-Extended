using System.Reflection;
using EFT;
using HarmonyLib;
using SPT.Reflection.Patching;

namespace SkillsExtended.Skills.SkillClasses.Physical.Patches;

/// <summary>
///     The main menu saves its health controller through this operation rather than through
///     the derived health controller methods. Restore the profile maximums here so the elite
///     bonus can never be written back into the save.
/// </summary>
internal class HealthEliteMaxHealthMenuProfilePatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(typeof(MainMenuShowOperation), nameof(MainMenuShowOperation.StoreProfile));

    [PatchPostfix]
    public static void Postfix(MainMenuShowOperation __instance) =>
        HealthEliteMaxHealthPatch.RestoreProfileHealth(
            __instance?._healthController,
            __instance?.iEftSession?.Profile?.Health
        );
}
