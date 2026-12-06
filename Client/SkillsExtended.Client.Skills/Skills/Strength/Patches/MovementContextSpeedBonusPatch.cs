using System.Reflection;
using EFT;
using HarmonyLib;
using SkillsExtended.Skills.SkillClasses.Physical;
using SPT.Reflection.Patching;
using UnityEngine;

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
///     Scales the root motion of the local player while sprinting. Sprint speed is driven by
///     the animation delta rather than <see cref="MovementContext.MaxSpeed" />, so the bonus
///     has to be applied to the motion that is handed to the character controller.
/// </summary>
internal class StrengthSprintMotionPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(
            typeof(MovementContext),
            nameof(MovementContext.ApplyMotion),
            [typeof(Vector3), typeof(float)]
        );

    [PatchPrefix]
    public static void Prefix(MovementContext __instance, Player ____player, ref Vector3 motion)
    {
        if (motion.x == 0f && motion.z == 0f) return;
        if (__instance.CurrentState == null) return;

        if (!StrengthSpeedBonuses.TryGetSprintMotionScale(
                ____player,
                __instance.CurrentState.Name,
                out var scale))
        {
            return;
        }

        motion.x *= scale;
        motion.z *= scale;
    }
}

/// <summary>
///     Raises the character controller speed limit while sprinting. The limit is a hard cap
///     on the per-frame displacement, so the scaled sprint motion would otherwise be clipped
///     back to the vanilla sprint speed.
/// </summary>
internal class StrengthSprintSpeedCapPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(
            typeof(MovementContext),
            nameof(MovementContext.OnSpeedLimiterSpeedChanged)
        );

    [PatchPostfix]
    public static void Postfix(
        MovementContext __instance,
        Player ____player,
        SpeedLimiter ____speedLimiter)
    {
        StrengthSprintCap.Apply(__instance, ____player, ____speedLimiter);
    }
}

/// <summary>
///     Re-applies the sprint cap when the state speed limit is rebuilt. The limiter only
///     raises its own event when its speed value changes, which is not guaranteed on every
///     state change, so the boost is also applied here.
/// </summary>
internal class StrengthSprintStateEnterCapPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(
            typeof(MovementContext),
            nameof(MovementContext.UpdateCharacterControllerSpeedLimit)
        );

    [PatchPostfix]
    public static void Postfix(
        MovementContext __instance,
        Player ____player,
        SpeedLimiter ____speedLimiter)
    {
        StrengthSprintCap.Apply(__instance, ____player, ____speedLimiter);
    }
}

internal static class StrengthSprintCap
{
    /// <summary>
    ///     Writes the sprint speed limit as an absolute value derived from the limiter speed,
    ///     so applying it twice in the same frame is harmless.
    /// </summary>
    public static void Apply(MovementContext context, Player player, SpeedLimiter limiter)
    {
        if (limiter == null || limiter.Speed <= 0f) return;
        if (context.CurrentState == null || context._characterControllerGetter == null) return;

        if (!StrengthSpeedBonuses.TryGetSprintCap(
                limiter.Speed,
                player,
                context.CurrentState.Name,
                out var speed))
        {
            return;
        }

        var controller = context.CharacterController;
        if (controller == null) return;

        controller.SpeedLimit = speed;
    }
}
