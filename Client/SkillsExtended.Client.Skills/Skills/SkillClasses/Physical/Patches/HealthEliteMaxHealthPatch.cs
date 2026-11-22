using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using EFT;
using EFT.HealthSystem;
using EFT.InventoryLogic;
using EFT.NetworkPackets;
using HarmonyLib;
using SPT.Reflection.Patching;

namespace SkillsExtended.Skills.SkillClasses.Physical.Patches;

/// <summary>
///     Applies the Health elite body part health bonus by scaling the maximums of a health
///     controller. The profile keeps its unmodified values, so the bonus is re-applied every
///     time a controller is built and never stacks across raids or menu visits.
/// </summary>
internal class HealthEliteMaxHealthPatch : ModulePatch
{
    /// <summary>Unmodified maximum per body part, kept per controller for the profile restore.</summary>
    private static readonly ConditionalWeakTable<object, Dictionary<EBodyPart, float>> Baselines =
        new();

    protected override MethodBase GetTargetMethod() =>
        AccessTools.Constructor(
            typeof(ActiveHealthController),
            [typeof(Player), typeof(Profile.HealthInfo), typeof(InventoryController),
                typeof(SkillManager)]
        );

    [PatchPostfix]
    public static void Postfix(ActiveHealthController __instance) =>
        Scale(__instance, __instance.BodyState, state => state.Health, __instance._skills);

    /// <summary>
    ///     Raises every hitbox maximum on a controller. Shared by the raid controller and the
    ///     menu/hideout controller so both show the same elite health.
    /// </summary>
    public static void Scale<TState>(
        object controller,
        IEnumerable<KeyValuePair<EBodyPart, TState>> bodyState,
        Func<TState, HealthValue> healthOf,
        SkillManager skills
    )
    {
        if (controller == null || bodyState == null || healthOf == null) return;
        if (!HealthElite.TryGetMaxHealthPercent(out var percent)) return;
        if (!HealthElite.IsElite(skills)) return;

        var baselines = Baselines.GetOrCreateValue(controller);
        foreach (var pair in bodyState)
        {
            var health = healthOf(pair.Value);
            var baseMaximum = health.Maximum;
            if (baseMaximum <= 0f) continue;

            var maximum = HealthElite.ScaleHealth(baseMaximum, percent);
            if (maximum <= baseMaximum) continue;

            baselines[pair.Key] = baseMaximum;
            health.Value.Maximum = maximum;

            // Keep the damage a part already carries instead of healing it for free.
            if (health.Current > 0f)
                health.Current = Math.Min(health.Current + (maximum - baseMaximum), maximum);
        }
    }

    /// <summary>
    ///     Writes the unmodified maximums back before the game stores the profile, preserving
    ///     the damage a hitbox carries so a menu reload or a raid transition never heals.
    /// </summary>
    public static void RestoreProfileHealth(object controller, Profile.HealthInfo health)
    {
        if (controller == null || health?.BodyParts == null) return;
        if (!Baselines.TryGetValue(controller, out var baselines)) return;

        foreach (var pair in health.BodyParts)
        {
            if (!baselines.TryGetValue(pair.Key, out var baseMaximum)) continue;

            var value = pair.Value.Health;
            var bonus = value.Maximum - baseMaximum;
            if (bonus <= 0f)
            {
                // Already restored, or never scaled: just make sure no stale maximum is kept.
                if (value.Maximum > baseMaximum) value.Maximum = baseMaximum;
                continue;
            }

            var current = value.Current <= 0f
                ? 0f
                : Math.Max(1f, value.Current - bonus);

            value.Maximum = baseMaximum;
            value.Current = Math.Min(current, baseMaximum);
        }
    }
}

/// <summary>
///     Restores the profile maximums when raid health is stored. The game calls the base
///     controller store directly at raid end, so the patch targets that base implementation
///     instead of the derived convenience overload, which has no callers.
/// </summary>
internal class HealthEliteMaxHealthStorePatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(
            typeof(ActiveHealthController).BaseType,
            "Store",
            [typeof(Profile.HealthInfo)]
        );

    [PatchPostfix]
    public static void Postfix(object __instance, Profile.HealthInfo __result) =>
        HealthEliteMaxHealthPatch.RestoreProfileHealth(__instance, __result);
}

/// <summary>
///     Scales the menu/hideout controller as soon as it is built from the profile, so the
///     character and inventory health panels show the elite bonus outside of raids too. The
///     game builds this controller with the profile's own skill manager, so the elite check
///     works exactly like it does in raid.
/// </summary>
internal class HealthEliteMaxHealthMenuPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.Constructor(
            typeof(OfflineHealthController),
            [typeof(Profile.HealthInfo), typeof(InventoryController), typeof(SkillManager),
                typeof(bool)]
        );

    [PatchPostfix]
    public static void Postfix(OfflineHealthController __instance) =>
        HealthEliteMaxHealthPatch.Scale(
            __instance,
            __instance.BodyState,
            state => state.Health,
            __instance._skills
        );
}

/// <summary>
///     Using a medical item in the menu stores health straight into the profile through the
///     inventory controller. Restore that stored copy so treatment cannot persist the elite
///     maximums either.
/// </summary>
internal class HealthEliteMaxHealthMenuApplyItemPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(
            typeof(OfflineHealthController),
            "ApplyItem",
            [typeof(Item), typeof(OneAndList<EBodyPart>), typeof(float?)]
        );

    [PatchPostfix]
    public static void Postfix(OfflineHealthController __instance)
    {
        if (__instance._inventory?.Profile is not Profile profile) return;
        HealthEliteMaxHealthPatch.RestoreProfileHealth(__instance, profile.Health);
    }
}
