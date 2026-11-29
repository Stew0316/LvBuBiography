using Godot;

namespace LvBuBiography;

// 演武院的场景、灯光、镜头和演示节奏。
public static class LvBuCourtyard
{
    public const string StagePath = "res://Config/Scenes/Courtyard/LvBuCourtyard.tscn";
    public const string EditorPreviewPath = "res://Config/Scenes/Courtyard/LvBuCourtyardPreview.tscn";
    public const string ScenePath = "res://Scene/LvBu3DPreview.tscn";
    public const string CharacterPath = "res://Config/Characters/LvBu.tres";
    public const string SlashSkill = "halberd_slash", ThunderSkill = "thunder_slash";
    public const string WindowTitle = "吕布 · 三维演武院 · 雷霆斩";
    public const string CaptureArg = "--capture-classic", BakeArg = "--bake-courtyard";
    public const string Output = "res://Build/LvBu/ClassicMigration/";
    public const string WindParameter = "wind_time", PreviewNode = "EditorPreview";
    public static readonly Vector2I Window = new(1440,900);
    public static readonly Vector3 Start = new(-1.1f,0.03f,1.2f);
    public const float Heading = 0.3f, SlowRate = 0.35f;
    public const float CameraYaw = 22f, CameraPitch = 39f, CameraSize = 15f;
    public const float NearSize = 10.2f, FollowThreshold = 11.7f, MinZoom = 8.5f, MaxZoom = 22f, ZoomStep = 0.85f;
    public const float CameraDistance = 24f, CameraNear = 0.1f, CameraFar = 100f, CameraQuarterTurn = 90f;
    public static readonly Vector3 CameraFocus = new(0,0.65f,-0.5f), CloseFocus = new(0,1,0);
    public const float DemoLength = 21f, DemoMoveStart = 1.7f, DemoMoveEnd = 6.2f;
    public const float DemoReturnStart = 11f, DemoReturnEnd = 15.5f;
    public static readonly float[] DemoAttackTimes = {6.8f,7.56f,8.28f,9.02f,17f};
    public static readonly float[] DemoHeadings = {0.3f,0.3f,0.3f,0.3f,0.1f};
    public static readonly float[] SingleDemoAttackTimes = {6.8f,17f};
    public static readonly float[] SingleDemoHeadings = {1.15f,0.1f};
    public static readonly Vector3 DemoDirection = new Vector3(1,0,-0.15f).Normalized();
    public const float Half = 0.5f;
    public const float GlowIntensity = 0.35f;
    public static readonly Vector2 TitlePosition = new(24,20), ButtonMinimum = new(100,34);
    public const float PanelSide = 24f, PanelBottom = 20f, PanelHeight = 130f;
    public const int TitleSize = 30, BodySize = 16, HelpSize = 14;
    public const int Margin = 20, MarginY = 12, RowGap = 8, ButtonGap = 10, Corner = 5, Border = 1;
    public static readonly Color Panel = new(0.055f,0.075f,0.07f,0.94f), TitlePanel = new(0.055f,0.075f,0.07f,0.83f);
    public static readonly Color TitleColor = new("e4d6b9"), SubtitleColor = new("b9c2bb"), BorderColor = new("665b42"), StatusColor = new("d8c69c"), HelpColor = new("9caea5");
    public static readonly string[] Fonts = {"Microsoft YaHei","Noto Sans CJK SC"};
    public const string Title = "演 武 院", Subtitle = "吕布  /  旧版原貌 · 雷霆演武";
    public const string DemoOn = "停止演示", DemoOff = "演示动作", Slash = CharacterCombat.ButtonLabel, Thunder = "雷霆斩  K";
    public const string Pause = "暂停  P", Resume = "继续  P", Slow = "慢放", Normal = "正常速度";
    public const string Zoom = "近看 / 全景", Orbit = "换观察方向", Reset = "复位  R";
    public const string IdleStatus = "待机 · 呼吸与衣饰", WalkStatus = "持戟行走", AttackStatus = "挥戟 · 起势 / 出手 / 收势", ThunderStatus = "雷霆斩 · 引雷 / 挥戟 / 收势";
    public const string RunStatus = "持武器跑步";
    public const string PausedStatus = "已暂停", ManualStatus = "自由操作", DemoStatus = "自动演示", SlowStatus = "0.35 倍慢放", StatusSeparator = "  ·  ";
    public const string Help = "WASD / 方向键 移动  ·  Shift 跑步  ·  J / 左键 挥戟  ·  空格 闪避  ·  K 雷霆斩  ·  P 暂停  ·  Tab 演示  ·  滚轮 缩放";
    public const string FontSizeKey = "font_size", PanelStyle = "panel", Separation = "separation";
}
