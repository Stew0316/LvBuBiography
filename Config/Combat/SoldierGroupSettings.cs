using Godot;
using Role = LvBuBiography.SoldierAiSettings.Role;

namespace LvBuBiography;

// 角度从场地正 Z 轴量起。前四项也作为 V 键列队展示的四个原型。
public static class SoldierGroupSettings
{
    public readonly record struct Post(Role Role, float Angle, float Distance);
    public static readonly Post[] Posts = {
        new(Role.Spear, -150, 5.3f), new(Role.Shield, 180, 4.5f),
        new(Role.Archer, -138, 8.4f), new(Role.Rider, 90, 8.5f),
        new(Role.Shield, 150, 4.6f), new(Role.Spear, 120, 5.8f),
        new(Role.Shield, 60, 5.2f), new(Role.Spear, 30, 5.4f),
        new(Role.Shield, 0, 4.6f), new(Role.Shield, -30, 5.1f),
        new(Role.Spear, -60, 5.6f), new(Role.Rider, -60, 9.1f),
        new(Role.Shield, -120, 4.7f), new(Role.Archer, 138, 8.5f),
        new(Role.Archer, -40, 8.4f), new(Role.Archer, 67, 8.2f)
    };
    public static readonly Vector3 Observer = new(13.45f, .03f, -6f), Dummy = new(14.3f, 0, 3.1f);
    public const string UnitName = "Soldier_{0:00}_{1}";
    public const int MeleeLimit = 2, RangedLimit = 1;
    public const float StartSpacing = .26f, ShotSpacing = 1.36f, PostMargin = .19f, OuterMargin = 1.65f;
    public const float MinFrontAngle = .78f, DrillRadius = 10.2f, DrillArcherRadius = 11.75f, DrillRiderRadius = 12.6f;
    public const int FrontLimit = 4;
    public const float WaitRadius = 2.72f, SpearSpacing = .39f, EntryTime = 4.5f, RetryTime = .85f;
    public const float WaitingGap = .47f, RiderLoop = 2.7f, RepositionTime = .78f, Sidestep = .16f;
    public const float OrbitSpeed = .66f, HorseTurn = .82f, RiderArc = .55f, AimSlack = .52f;
    public static readonly Vector3 CameraOffset = new(0, .43f, 0);
    public const float Passage = .88f, HeadRoom = 1.45f, TrotClearance = 1.13f, TrotTime = .3f;
    public const float LaunchTime = .55f, LaunchHeight = 1.18f, LaunchDistance = 2.35f;
    public const float FallHold = .46f, RiseTime = .42f, FallAngle = 87f, BodyLift = .29f;
    public const float LightPush = .24f, LightStun = .26f, LightTime = .16f, BodyCenter = .93f;
    public const float RiderStun = .68f, RiderPush = 1.28f, RiderLean = 31f, RiderSlideTime = .38f;
    public const float DefeatHold = .26f, LandingBounce = .096f, BounceTime = .17f;
    public const float ComboTime = 2.35f, PulseTime = .25f, PulseScale = .19f;
    public const string Stats = "SoldierScore", Kills = "击破   {0} / {1}", Streak = "{0}  连击", Best = "最高   {0} 连击";
    public static readonly Vector2 PanelSize = new(194, 106), PanelMargin = new(24, 20);
    public static readonly Color Panel = new("18201dec"), Gold = new("ffcf77"), Bright = new("fff1ca");
    public const int ScoreSize = 21, StreakSize = 30, Pad = 15, Edge = 3;
}
