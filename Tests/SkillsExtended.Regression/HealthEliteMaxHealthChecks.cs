using EFT;
using EFT.HealthSystem;
using SkillsExtended;
using SkillsExtended.Config;
using SkillsExtended.Skills.SkillClasses.Physical;
using SkillsExtended.Skills.SkillClasses.Physical.Patches;

public static class HealthEliteMaxHealthChecks
{
    public static void Run(SkillsConfig config, Action<bool, string> check)
    {
        var health = config.Health;
        var originalEnabled = health.Enabled;
        var originalPercent = health.EliteMaxHealthPercent;
        try
        {
            health.Enabled = true;
            health.EliteMaxHealthPercent = 30f;

            var idle = Controller(elite: false);
            HealthEliteMaxHealthPatch.Postfix(idle);
            check(
                Maximum(idle, EBodyPart.Head) == 35f
                    && Current(idle, EBodyPart.Head) == 35f,
                "Non-elite Health keeps vanilla body part health"
            );

            var elite = Controller(elite: true);
            HealthEliteMaxHealthPatch.Postfix(elite);
            check(
                Maximum(elite, EBodyPart.Head) == 46f,
                "Elite Health rounds a 35 HP head to 46"
            );
            check(
                Maximum(elite, EBodyPart.Thorax) == 111f,
                "Elite Health rounds an 85 HP thorax to 111"
            );
            check(
                Maximum(elite, EBodyPart.Stomach) == 91f
                    && Maximum(elite, EBodyPart.LeftArm) == 78f
                    && Maximum(elite, EBodyPart.LeftLeg) == 85f,
                "Elite Health scales every hitbox and rounds halves up"
            );
            check(
                Current(elite, EBodyPart.Head) == 46f
                    && Current(elite, EBodyPart.LeftLeg) == 85f,
                "Elite Health raises current health with the new maximum"
            );
            check(
                AllWhole(elite),
                "Elite Health never leaves fractional hitbox health"
            );

            var wounded = Controller(elite: true);
            wounded.BodyState[EBodyPart.Head].Health.Current = 20f;
            HealthEliteMaxHealthPatch.Postfix(wounded);
            check(
                Maximum(wounded, EBodyPart.Head) == 46f && Current(wounded, EBodyPart.Head) == 31f,
                "Elite Health keeps the damage a hitbox already carries"
            );

            var destroyed = Controller(elite: true);
            destroyed.BodyState[EBodyPart.Thorax].Health.Current = 0f;
            HealthEliteMaxHealthPatch.Postfix(destroyed);
            check(
                Maximum(destroyed, EBodyPart.Thorax) == 111f
                    && Current(destroyed, EBodyPart.Thorax) == 0f,
                "Elite Health never revives a destroyed hitbox"
            );

            health.EliteMaxHealthPercent = 100f;
            var doubled = Controller(elite: true);
            HealthEliteMaxHealthPatch.Postfix(doubled);
            check(
                Maximum(doubled, EBodyPart.Head) == 70f,
                "Full elite health bonus doubles hitbox health"
            );

            health.EliteMaxHealthPercent = 250f;
            var capped = Controller(elite: true);
            HealthEliteMaxHealthPatch.Postfix(capped);
            check(
                Maximum(capped, EBodyPart.Head) == 105f,
                "Elite health bonus caps at 200 percent"
            );

            health.EliteMaxHealthPercent = 0f;
            var zero = Controller(elite: true);
            HealthEliteMaxHealthPatch.Postfix(zero);
            check(
                Maximum(zero, EBodyPart.Head) == 35f,
                "Zero elite health bonus keeps vanilla hitbox health"
            );

            health.EliteMaxHealthPercent = -5f;
            var negative = Controller(elite: true);
            HealthEliteMaxHealthPatch.Postfix(negative);
            check(
                Maximum(negative, EBodyPart.Head) == 35f,
                "Negative elite health bonus is ignored"
            );

            health.Enabled = false;
            health.EliteMaxHealthPercent = 30f;
            var disabled = Controller(elite: true);
            HealthEliteMaxHealthPatch.Postfix(disabled);
            check(
                Maximum(disabled, EBodyPart.Head) == 35f,
                "Disabled Health skill keeps vanilla hitbox health"
            );

            health.Enabled = true;
            var stored = Controller(elite: true);
            HealthEliteMaxHealthPatch.Postfix(stored);
            var profile = StoredProfile(stored.BodyState);
            HealthEliteMaxHealthStorePatch.Postfix(stored, profile);
            check(
                profile.BodyParts[EBodyPart.Head].Health.Maximum == 35f
                    && profile.BodyParts[EBodyPart.Head].Health.Current == 35f,
                "Storing raid health restores the unmodified profile maximums"
            );
            check(
                profile.BodyParts[EBodyPart.Thorax].Health.Maximum == 85f
                    && profile.BodyParts[EBodyPart.Head].Health.Maximum == 35f,
                "Storing raid health cannot persist the elite bonus"
            );

            var damaged = Controller(elite: true);
            damaged.BodyState[EBodyPart.Head].Health.Current = 20f;
            HealthEliteMaxHealthPatch.Postfix(damaged);
            var damagedProfile = StoredProfile(damaged.BodyState);
            HealthEliteMaxHealthStorePatch.Postfix(damaged, damagedProfile);
            check(
                damagedProfile.BodyParts[EBodyPart.Head].Health.Maximum == 35f
                    && damagedProfile.BodyParts[EBodyPart.Head].Health.Current == 20f,
                "Storing raid health preserves damage taken inside the base maximum"
            );

            RunMenuChecks(check);
            RunBuffSplitChecks(check);
        }
        finally
        {
            health.Enabled = originalEnabled;
            health.EliteMaxHealthPercent = originalPercent;
        }
    }

    private static void RunMenuChecks(Action<bool, string> check)
    {
        var menu = Menu(elite: true);
        HealthEliteMaxHealthMenuPatch.Postfix(menu);
        check(
            Maximum(menu, EBodyPart.Head) == 46f
                && Maximum(menu, EBodyPart.Thorax) == 111f,
            "Elite Health raises body part health in the menu too"
        );

        var idleMenu = Menu(elite: false);
        HealthEliteMaxHealthMenuPatch.Postfix(idleMenu);
        check(
            Maximum(idleMenu, EBodyPart.Head) == 35f,
            "Non-elite Health keeps vanilla body part health in the menu"
        );

        var woundedMenu = Menu(elite: true);
        woundedMenu.BodyState[EBodyPart.Head].Health.Current = 20f;
        HealthEliteMaxHealthMenuPatch.Postfix(woundedMenu);
        var woundedProfile = new Profile { Health = woundedMenu.Store(null) };
        woundedMenu._inventory.Profile = woundedProfile;
        HealthEliteMaxHealthMenuApplyItemPatch.Postfix(woundedMenu);
        check(
            woundedProfile.Health.BodyParts[EBodyPart.Head].Health.Maximum == 35f
                && woundedProfile.Health.BodyParts[EBodyPart.Head].Health.Current == 20f,
            "Menu treatment restores the base maximum and keeps the damage"
        );

        var destroyedMenu = Menu(elite: true);
        destroyedMenu.BodyState[EBodyPart.Thorax].Health.Current = 0f;
        HealthEliteMaxHealthMenuPatch.Postfix(destroyedMenu);
        var destroyedProfile = new Profile { Health = destroyedMenu.Store(null) };
        destroyedMenu._inventory.Profile = destroyedProfile;
        HealthEliteMaxHealthMenuApplyItemPatch.Postfix(destroyedMenu);
        check(
            destroyedProfile.Health.BodyParts[EBodyPart.Thorax].Health.Maximum == 85f
                && destroyedProfile.Health.BodyParts[EBodyPart.Thorax].Health.Current == 0f,
            "Menu treatment never revives a destroyed hitbox"
        );

        var nearZeroMenu = Menu(elite: true);
        nearZeroMenu.BodyState[EBodyPart.Head].Health.Current = 1f;
        HealthEliteMaxHealthMenuPatch.Postfix(nearZeroMenu);
        var nearZeroProfile = new Profile { Health = nearZeroMenu.Store(null) };
        nearZeroMenu._inventory.Profile = nearZeroProfile;
        HealthEliteMaxHealthMenuApplyItemPatch.Postfix(nearZeroMenu);
        check(
            nearZeroProfile.Health.BodyParts[EBodyPart.Head].Health.Maximum == 35f
                && nearZeroProfile.Health.BodyParts[EBodyPart.Head].Health.Current == 1f,
            "Menu treatment never marks a damaged hitbox as destroyed"
        );

        var unrelatedMenu = Menu(elite: true);
        HealthEliteMaxHealthMenuPatch.Postfix(unrelatedMenu);
        unrelatedMenu._inventory.Profile = new EFT.InventoryLogic.InventoryProfile();
        HealthEliteMaxHealthMenuApplyItemPatch.Postfix(unrelatedMenu);
        check(true, "Menu treatment ignores non-profile inventory owners");
    }

    private static void RunBuffSplitChecks(Action<bool, string> check)
    {
        var skills = new SkillManager();

        var buffs = HealthSkill.GetBuffs(skills);
        check(
            buffs.Length == 5 && buffs[^1].Id == HealthElite.MaxHealthBuffId,
            "Elite body part health gets its own buff entry"
        );
        check(
            buffs[^1].BuffType == SkillManager.EBuffType.Elite,
            "Body part health buff is an elite buff"
        );
        check(
            buffs.Count(buff => ReferenceEquals(buff, skills.HealthEliteAbsorbDamage)) == 1,
            "Damage absorption keeps its own separate buff entry"
        );

        var previousPercent = SkillsExtendedPlugin.SkillData.Health.EliteMaxHealthPercent;
        try
        {
            SkillsExtendedPlugin.SkillData.Health.EliteMaxHealthPercent = 0f;
            check(
                HealthSkill.GetBuffs(skills).Length == 4,
                "Zero body part health bonus adds no extra buff entry"
            );
        }
        finally
        {
            SkillsExtendedPlugin.SkillData.Health.EliteMaxHealthPercent = previousPercent;
        }
    }

    private static ActiveHealthController Controller(bool elite)
    {
        var controller = new ActiveHealthController();
        controller._skills.Health.IsEliteLevel = elite;
        Add(controller.BodyState);
        return controller;
    }

    private static OfflineHealthController Menu(bool elite)
    {
        var controller = new OfflineHealthController();
        controller._skills.Health.IsEliteLevel = elite;
        Add(controller.BodyState);
        return controller;
    }

    private static void Add(Dictionary<EBodyPart, BodyPartState> bodyState)
    {
        Add(bodyState, EBodyPart.Head, 35f);
        Add(bodyState, EBodyPart.Thorax, 85f);
        Add(bodyState, EBodyPart.Stomach, 70f);
        Add(bodyState, EBodyPart.LeftArm, 60f);
        Add(bodyState, EBodyPart.RightArm, 60f);
        Add(bodyState, EBodyPart.LeftLeg, 65f);
        Add(bodyState, EBodyPart.RightLeg, 65f);
    }

    private static void Add(
        Dictionary<EBodyPart, BodyPartState> bodyState,
        EBodyPart part,
        float maximum
    ) =>
        bodyState[part] = new BodyPartState
        {
            Health = new HealthValue(
                new Profile.HealthInfo.ValueInfo { Current = maximum, Maximum = maximum }
            ),
        };

    private static Profile.HealthInfo StoredProfile(
        Dictionary<EBodyPart, BodyPartState> bodyState
    )
    {
        var profile = new Profile.HealthInfo();
        foreach (var pair in bodyState)
        {
            profile.BodyParts[pair.Key] = new Profile.HealthInfo.BodyPartInfo
            {
                Health = new Profile.HealthInfo.ValueInfo
                {
                    Current = pair.Value.Health.Current,
                    Maximum = pair.Value.Health.Maximum,
                },
            };
        }

        return profile;
    }

    private static float Maximum(object controller, EBodyPart part) =>
        BodyState(controller)[part].Health.Maximum;

    private static float Current(object controller, EBodyPart part) =>
        BodyState(controller)[part].Health.Current;

    private static Dictionary<EBodyPart, BodyPartState> BodyState(object controller) =>
        controller switch
        {
            ActiveHealthController active => active.BodyState,
            OfflineHealthController offline => offline.BodyState,
            _ => throw new ArgumentException("Unknown health controller", nameof(controller)),
        };

    private static bool AllWhole(ActiveHealthController controller) =>
        controller.BodyState.Values.All(state => state.Health.Maximum % 1f == 0f);
}
