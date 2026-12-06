// Minimal external API substitutes for running the production patch bodies without
// starting Unity or an SPT server. Full solution builds validate the real API surface.
using System.Reflection;

public class ObjectInHandsAnimator
{
    public void SetMeleeSpeed(float speed) { }
}

namespace SkillsExtended.Utils
{
    public static class GameUtils
    {
        public static EFT.SkillManager SkillManager;
        public static EFT.SkillManager GetSkillManager() => SkillManager;
        public static bool IsScav() => false;
        public static EFT.Profile GetProfile(EFT.EPlayerSide side) => new();
    }
}

namespace HarmonyLib
{
    public static class AccessTools
    {
        public static FieldInfo Field(Type type, string name) => type.GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static);
        public static MethodInfo Method(Type type, string name) => type.GetMethod(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static);
        public static MethodInfo Method(Type type, string name, Type[] parameters) => type.GetMethod(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static, null, parameters, null);
        public static ConstructorInfo Constructor(Type type, Type[] parameters) => type.GetConstructor(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, null, parameters, null);
        public static MethodInfo PropertyGetter(Type type, string name) => type.GetProperty(name)?.GetMethod;
    }
    public class HarmonyAfterAttribute(string[] ids) : Attribute { public string[] Ids { get; } = ids; }
}
namespace SPT.Reflection.Patching
{
    public abstract class ModulePatch
    {
        protected abstract MethodBase GetTargetMethod();
        protected static TestLogger Logger = new();
    }
    public class PatchPrefixAttribute : Attribute;
    public class PatchPostfixAttribute : Attribute;
    public class TestLogger { public void LogDebug(string message) { } }
}
namespace SPTarkov.Reflection.Patching
{
    public abstract class AbstractPatch { protected abstract MethodBase GetTargetMethod(); }
    public class PatchPrefixAttribute : Attribute;
    public class PatchPostfixAttribute : Attribute;
}
namespace SPTarkov.DI.Annotations { public class Injectable : Attribute; }
namespace UnityEngine
{
    public static class Mathf
    {
        public static float Clamp(float value, float min, float max) => Math.Clamp(value, min, max);
        public static float Clamp01(float value) => Clamp(value, 0, 1);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static int CeilToInt(float value) => (int)Math.Ceiling(value);
    }
    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
    }
}
namespace EFT
{
    public enum EPlayerState
    {
        Idle = 1,
        ProneIdle = 2,
        ProneMove = 3,
        Run = 4,
        Sprint = 5,
        Jump = 6,
        FallDown = 7,
        Transition = 8,
        Sidestep = 15,
    }
    public class BaseMovementState
    {
        public EPlayerState Name;
    }
    public interface ICharacterController
    {
        float SpeedLimit { get; set; }
    }
    public class TestCharacterController : ICharacterController
    {
        public float SpeedLimit { get; set; }
    }
    public class SpeedLimiter
    {
        public float Speed;
    }
}
namespace SkillsExtended
{
    public static class SkillsExtendedPlugin { public static Config.SkillsConfig SkillData; }
}
namespace JsonType
{
    public sealed class DamageEffectSpecification
    {
        public int Cost, HealthPenaltyMin, HealthPenaltyMax;
        public float Delay, Duration, FadeOut;
    }
}
namespace EFT.HealthSystem
{
    public interface IHealthEffect;
    public interface IBleeding : IHealthEffect;
    public interface IPain : IHealthEffect;
    public interface IIntoxication : IHealthEffect;
    public struct ValueStruct { public float Current, Maximum, Minimum; }
    public class HealthValue
    {
        public ValueStruct Value = new();
        public HealthValue() { }
        public HealthValue(EFT.Profile.HealthInfo.ValueInfo info)
        {
            Value = new ValueStruct { Current = info.Current, Maximum = info.Maximum, Minimum = info.Minimum };
        }
        public float Current
        {
            get => Value.Current;
            set => Value.Current = Math.Clamp(value, Value.Minimum, Value.Maximum);
        }
        public float Minimum => Value.Minimum;
        public float Maximum => Value.Maximum;
    }
    public class BodyPartState { public HealthValue Health = new(); }
    public class ActiveHealthController
    {
        public EFT.Player Player = new();
        public EFT.SkillManager _skills = new();
        public Dictionary<EFT.EBodyPart, BodyPartState> BodyState { get; } = new();
        public float ApplyDamage(EFT.EBodyPart bodyPart, float damage, EFT.Ballistics.DamageInfo damageInfo) => damage;
        public EFT.Profile.HealthInfo Store(EFT.Profile.HealthInfo health) => health;
    }
    public class OfflineHealthController
    {
        public EFT.SkillManager _skills = new();
        public EFT.InventoryLogic.InventoryController _inventory = new();
        public Dictionary<EFT.EBodyPart, BodyPartState> BodyState { get; } = new();
        public EFT.Profile.HealthInfo Store(EFT.Profile.HealthInfo health)
        {
            health ??= new EFT.Profile.HealthInfo();
            foreach (var pair in BodyState)
            {
                health.BodyParts[pair.Key] = new EFT.Profile.HealthInfo.BodyPartInfo
                {
                    Health = new EFT.Profile.HealthInfo.ValueInfo
                    {
                        Current = pair.Value.Health.Current,
                        Maximum = pair.Value.Health.Maximum,
                        Minimum = pair.Value.Health.Minimum,
                    },
                };
            }

            return health;
        }
        public bool ApplyItem(
            EFT.InventoryLogic.Item item,
            EFT.NetworkPackets.OneAndList<EFT.EBodyPart> bodyParts,
            float? amount
        ) => true;
    }
    public static class DamageHelper
    {
        public static EFT.EDamageType SelfInflictedDamage = EFT.EDamageType.LightBleeding;
        public static bool IsSelfInflicted(EFT.EDamageType damageType) =>
            (damageType & SelfInflictedDamage) != 0;
    }
    public class EffectsSettings
    {
        public class StimulatorSettings
        {
            public class StimulatorBuffSettings
            {
                public bool IsBuff = true;
                public float Duration, Chance;
                public object Clone() => MemberwiseClone();
            }
            public void GetPersonalBuffSettings() { }
        }
    }
}
namespace EFT.Ballistics
{
    public struct DamageInfo { public EFT.EDamageType DamageType; }
}
namespace EFT.InventoryLogic
{
    public enum EDamageEffectType { LightBleeding, HeavyBleeding, Fracture, DestroyedPart }
    public class MedKitComponent;
    public class Item
    {
        public object Owner;
        public bool IsMedKit = true;
        public T GetItemComponent<T>() where T : class, new() => IsMedKit ? new T() : null;
    }
    public interface IInventoryProfileInfo { object SkillsInfo { get; } }
    public class InventoryController { public IInventoryProfileInfo Profile; }
    public class InventoryProfile : IInventoryProfileInfo { public object SkillsInfo { get; set; } }
    public class HealthEffectsComponent
    {
        public Item Item = new();
        public float UseTime { get; set; }
        public Dictionary<EDamageEffectType, JsonType.DamageEffectSpecification> DamageEffects { get; set; }
    }
}
namespace EFT.NetworkPackets
{
    public class OneAndList<T>
    {
        public int Length => 1;
        public T this[int index] => default;
    }
}
namespace EFT.Interactive
{
    public class WorldInteractiveObject
    {
        public string Id;
        public string KeyId;
        public bool Destroyed;
        public static implicit operator bool(WorldInteractiveObject value) => value is not null && !value.Destroyed;
        public object InteractingPlayer;
        public void PlaySound() { }
    }
}
public class Physical
{
    public EFT.Player _player = new();
    public float BaseStaminaRestorationFunc(float baseValue) => baseValue;
}
namespace EFT
{
    public static class FloatExtensions { public static bool ApproxEquals(this float a, float b) => Math.Abs(a - b) < 0.00001f; }
    public enum EBodyPart { Head, Thorax, Stomach, LeftArm, RightArm, LeftLeg, RightLeg }
    [Flags]
    public enum EDamageType { Undefined = 1, Bullet = 512, LightBleeding = 16384, HeavyBleeding = 32768 }
    [Flags]
    public enum EPhysicalCondition { None = 0, ProneDisabled = 1, ProneMovementDisabled = 2, SprintDisabled = 4, JumpDisabled = 8 }
    public enum ESkillClass { Physical }
    public class BaseSkill { public virtual void OnTrigger(SkillManager.SkillAction skillAction, float val) { } }
    public class Mastering : BaseSkill;
    public partial class Profile : InventoryLogic.IInventoryProfileInfo
    {
        public object BonusController = new();
        public object SkillsInfo { get; set; }
        public HealthInfo Health;
        public class HealthInfo
        {
            public Dictionary<EBodyPart, BodyPartInfo> BodyParts = new();
            public ValueInfo Energy = new(), Hydration = new(), Temperature = new(), Poison = new();
            public class ValueInfo { public float Current, Minimum, Maximum; }
            public class BodyPartInfo { public ValueInfo Health = new(); }
        }
    }
    public enum EPlayerSide { Savage, Usec }
    public class Skill : BaseSkill
    {
        public ESkillId Id;
        public bool IsEliteLevel;
        public int Level;
        public SkillManager.Buff[] Buffs = [];
        public SkillManager SkillManager;
        public Skill() { }
        public Skill(SkillManager manager, ESkillId id, ESkillClass cls, SkillManager.SkillAction[] actions, SkillManager.Buff[] buffs) { Id = id; Buffs = buffs; }
    }
    public class Player
    {
        public class MedsController
        {
            public InventoryLogic.Item Item = new();
            public void Spawn(float animationSpeed, Action callback) { }
        }
        public enum ESpeedLimit { Swamp }
        public bool IsYourPlayer;
        public SkillManager Skills = new();
        public void ExecuteSkill(Action action) => action();
    }
    public class ProneMovePlayerState : BaseMovementState;
    public class ObstacleCollider
    {
        public EPhysicalCondition ConditionsMask;
        public bool HasSwampSpeedLimit;
    }
    public class MovementContext
    {
        public Player _player;
        public BaseMovementState CurrentState;
        public Func<ICharacterController> _characterControllerGetter;
        public SpeedLimiter _speedLimiter;
        public ICharacterController CharacterController => _characterControllerGetter?.Invoke();
        public float MaxSpeed => 0f;
        public float SprintingSpeed => 0f;
        public float CovertMovementVolume => 0.8f;
        public float StateSpeedLimit = 1f;
        public float? SwampLimit;
        public bool Sprint = true;
        public EPhysicalCondition Conditions;
        public List<ObstacleCollider> _enteredObstacles = [];
        public void ClampSpeed() { }
        public void RefreshObstacleRestrictions() { }
        public void ApplyMotion(UnityEngine.Vector3 motion, float deltaTime) { }
        public void UpdateCharacterControllerSpeedLimit() { }
        public void OnSpeedLimiterSpeedChanged(float maxSpeed) { }
        public bool PhysicalConditionIs(EPhysicalCondition condition) => (Conditions & condition) != 0;
        public void SetPhysicalCondition(EPhysicalCondition condition, bool value) => Conditions = value ? Conditions | condition : Conditions & ~condition;
        public void EnableSprint(bool value) => Sprint = value;
        public void AddStateSpeedLimit(float limit, Player.ESpeedLimit type) => SwampLimit = limit;
        public void RemoveStateSpeedLimit(Player.ESpeedLimit type) => SwampLimit = null;
    }
    public partial class SkillManager
    {
        public SkillsExtended.SkillsExtendedManager SkillsExtendedManager;
        public enum EBuffType { Simple = 0, Elite = 1, Switching = 2, Plebian = 3 }
        public class Buff { public EBuffId Id; public EBuffType BuffType; public bool HidenForPlayers; }
        public class FloatBuff : Buff
        {
            public float Value, PerLevelValue, MaxValue, EliteValue;
            public static implicit operator float(FloatBuff buff) => buff.Value;
            public FloatBuff PerLevel(float value) { PerLevelValue = value; return this; }
            public FloatBuff Max(float value) { MaxValue = value; return this; }
            public FloatBuff Elite(float value) { EliteValue = value; return this; }
            public FloatBuff Default(float value) { Value = value; return this; }
        }
        public class LossBuff : FloatBuff;
        public class BooleanBuff : Buff { public bool Value; }
        public class SkillAction
        {
            public SkillAction Factor(float value) => this;
            public SkillAction Factor(Func<MovementParams, float> factor) => this;
            public void Complete(float value) { }
        }
        public class SkillAction<T> : SkillAction
        {
            public SkillAction<T> Where(Func<T, bool> predicate) => this;
        }
        public class MovementParams { public float Overweight, Fatigue; }
        public class SkillSettings
        {
            public float SprintAction, MovementAction, GainPerFatigueStack;
            public float SprintActionMin, SprintActionMax, MovementActionMin, MovementActionMax, PushUpMin, PushUpMax;
            public float SkillProgress, HealthNegativeEffect, StimulatorNegativeBuff, HydrationRecoveryRate, EnergyRecoveryRate, LowHPDuration, DamageTakenAction;
        }
        public class SettingsData
        {
            public SkillSettings Endurance = new(), Strength = new(), Health = new(), Vitality = new(), Metabolism = new(), Immunity = new(), StressResistance = new();
        }
        public SettingsData Settings = new();
        public Skill ProneMovement = new();
    }
}
