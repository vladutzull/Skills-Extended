using System.Reflection;
using EFT;
using HarmonyLib;
using SPT.Reflection.Patching;

namespace SkillsExtended.Skills.SkillClasses.Physical.Patches;

/// <summary>
///     Applies the Endurance stamina regeneration bonus. The game's base restoration
///     function feeds both normal and hands stamina, so a single postfix covers both without
///     touching oxygen recovery, which uses its own function.
/// </summary>
internal class EnduranceStaminaRestorationPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(typeof(global::Physical), nameof(global::Physical.BaseStaminaRestorationFunc));

    [PatchPostfix]
    public static void Postfix(global::Physical __instance, ref float __result)
    {
        if (__result <= 0f) return;
        if (!EnduranceStaminaRegeneration.TryGetBonus(__instance._player?.Skills, out var bonus))
            return;

        __result *= 1f + bonus;
    }
}
