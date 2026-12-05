using System.Reflection;
using EFT;
using HarmonyLib;
using SkillsExtended.Skills.SkillClasses.Physical;
using SPT.Reflection.Patching;

namespace SkillsExtended.Skills.Strength.Patches;

/// <summary>
///     Applies the Strength movement speed bonus on top of the native walk/run speed. The
///     getter is the single source for the base movement speed, so a postfix keeps the
///     vanilla Strength scaling intact and only adds the configured perk.
/// </summary>
internal class StrengthMovementSpeedPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.PropertyGetter(typeof(MovementContext), nameof(MovementContext.MaxSpeed));

    [PatchPostfix]
    public static void Postfix(MovementContext __instance, Player ____player, ref float __result)
    {
        if (__result <= 0f || ____player == null || !____player.IsYourPlayer) return;
        if (!StrengthSpeedBonuses.TryGetMovementBonus(____player.Skills, out var bonus)) return;

        __result *= 1f + bonus;
    }
}

/// <summary>
///     Applies the Strength sprint speed bonus on top of the native sprint speed used by
///     sprint acceleration. Movement and sprint are separate getters in 4.1, so the two
///     bonuses never stack on each other.
/// </summary>
internal class StrengthSprintSpeedPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.PropertyGetter(typeof(MovementContext), nameof(MovementContext.SprintingSpeed));

    [PatchPostfix]
    public static void Postfix(MovementContext __instance, Player ____player, ref float __result)
    {
        if (__result <= 0f || ____player == null || !____player.IsYourPlayer) return;
        if (!StrengthSpeedBonuses.TryGetSprintBonus(____player.Skills, out var bonus)) return;

        __result *= 1f + bonus;
    }
}
