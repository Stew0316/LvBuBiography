namespace LvBuBiography;

public static class AttackSettings
{
    public const uint TargetLayer = 4;
    public const int MaxTargets = 64;
    public const string ColliderKey = "collider";
    public const float Range = 2.2f, ArcDegrees = 120f, Height = 3f;
    public const string InvalidHitShape = "Attack range and height must be positive; arc must be within 0..360: ";
}
