namespace LvBuBiography;

// 旧圆形演武台的截图、输入回放时点与验证阈值。
// 执行这些检查的脚本仍放在 Build/Validation。
public static class LvBuArenaValidation
{
    public const string CaptureArg = "--capture-demo", TestArg = "--test-demo", CaptureDir = "res://Build/LvBu/";
    public const string IdleCapture = "Arena_Idle.png", AttackCapture = "Arena_Thunder.png", TestReport = "Validation.json";
    public const string CaptureDone = "LVBU_CAPTURE_OK", TestDone = "LVBU_TEST_OK";
    public const string HeadCapture = "Arena_Head.png";
    public const float IdleScreenshotTime = 0.8f, AttackScreenshotTime = 0.43f;
    public const float TestEnd = 6.2f, TestMoveStart = 1.2f, TestMoveEnd = 1.8f, TestAttackTime = 2.2f;
    public const float TestSecondAttack = 3.8f, TestZoomTime = 5.15f, TestResetTime = 5.5f;
    public const float TestHeadTime = 4.95f, TestHeadExitTime = 5.1f;
    public const float TestMinRigHeight = 1.2f;
    public const int ScreenshotFrames = 4;
}
