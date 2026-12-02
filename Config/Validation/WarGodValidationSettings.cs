namespace LvBuBiography;
public static class WarGodValidationSettings
{
    public const string Argument="--validate-war-god", Capture="--capture-war-god", Output="res://Build/LvBu/WarGod/";
    public const string Report="Validation.json", AuraImage="Aura.png", AttackImage="EmpoweredAttack.png", FinishImage="Finisher.png";
    public const int Settle=12, ActionSteps=100, PauseFrames=12, ExpirySteps=600, SlowSteps=30, MoveSteps=15;
    public const float Delta=1f/60f, Tolerance=0.03f, EnemyDistance=3.35f, SlowRate=0.5f, FinishCapturePhase=0.67f, AttackCapturePhase=0.5f;
    public const float DetailZoom=6f;
    public const string SideImage="AuraSide.png", MoveImage="AuraMoving.png", OverviewImage="AuraOverview.png";
    public const string MotionFrame="MotionFrame{0:000}.png";
    public const int MotionFrames=150,MotionSteps=2;
}
