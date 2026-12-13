using Godot;

namespace LvBuBiography;

// Shared data only. Endurance, exhaustion and contact history belong to the horse instance.
[GlobalClass]
public partial class HorseProfile : Resource
{
    [Export] public PackedScene RidingModel { get; set; }
    [Export] public string DisplayName { get; set; }
    [Export] public float WalkSpeed { get; set; }
    [Export] public float TrotSpeed { get; set; }
    [Export] public float GallopSpeed { get; set; }
    [Export] public float Acceleration { get; set; }
    [Export] public float Braking { get; set; }
    [Export] public float TurnSpeed { get; set; }
    [Export] public float MaxStamina { get; set; }
    [Export] public float StaminaCost { get; set; }
    [Export] public float StaminaRecovery { get; set; }
    [Export] public float ImpactPower { get; set; }
    [Export] public float Stability { get; set; }

    // 校验步态速度区间以及耐力、冲撞和稳定性参数。
    public bool IsValidProfile()=>!string.IsNullOrWhiteSpace(DisplayName) &&
        WalkSpeed>RidingSettings.MovingThreshold && WalkSpeed<RidingSettings.TrotThreshold &&
        TrotSpeed>=RidingSettings.TrotThreshold && TrotSpeed<RidingSettings.GallopThreshold &&
        GallopSpeed>RidingSettings.GallopThreshold && Acceleration>0 && Braking>0 && TurnSpeed>0 &&
        MaxStamina>0 && StaminaCost>0 && StaminaRecovery>0 && ImpactPower>0 && Stability>0 &&
        float.IsFinite(GallopSpeed+Acceleration+Braking+TurnSpeed+MaxStamina+StaminaCost+StaminaRecovery+ImpactPower+Stability);
}
