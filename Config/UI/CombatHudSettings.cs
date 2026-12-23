using Godot;

namespace LvBuBiography;

// 城池/关卡地域与中心地标（如「并州 · 太守府」或「演武院 · 中庭」）定位配置，供左下角小地图按八方位实时显示所在位置。
public readonly record struct MapRegionSpec(
    string RegionNameKey,
    string CenterNameKey,
    Vector3 CenterPoint,
    float CenterRadius)
{
    // 根据角色世界坐标相对中心地标的距离与八方位角，格式化输出「城池 - 太守府」或「城池 - 西南侧」。
    public string FormatLocation(Vector3 worldPosition)
    {
        string region = Localization.Tr(RegionNameKey);
        Vector2 delta = new(worldPosition.X - CenterPoint.X, worldPosition.Z - CenterPoint.Z);
        if (delta.Length() <= CenterRadius)
            return Localization.Format(LocalizationKeys.HudLocationFormat, region, Localization.Tr(CenterNameKey));

        // 世界坐标系约定：+X 为东、-X 为西、-Z 为北、+Z 为南；按 45° 扇区划分为八方位。
        float deg = Mathf.RadToDeg(Mathf.Atan2(delta.Y, delta.X));
        if (deg < 0f) deg += 360f;
        int sector = Mathf.FloorToInt((deg + 22.5f) / 45f) % 8;
        string dirKey = sector switch
        {
            0 => LocalizationKeys.HudDirEast,
            1 => LocalizationKeys.HudDirSouthEast,
            2 => LocalizationKeys.HudDirSouth,
            3 => LocalizationKeys.HudDirSouthWest,
            4 => LocalizationKeys.HudDirWest,
            5 => LocalizationKeys.HudDirNorthWest,
            6 => LocalizationKeys.HudDirNorth,
            _ => LocalizationKeys.HudDirNorthEast
        };
        return Localization.Format(LocalizationKeys.HudLocationFormat, region, Localization.Tr(dirKey));
    }
}

// 单个快捷消耗品槽位的静态配置（用于左下/底部快捷物品栏，后续与背包系统直接共用）。
public readonly record struct QuickItemSpec(
    string Id,
    string NameKey,
    string DescKey,
    Key Hotkey,
    string KeyLabel,
    int MaxCharges,
    float Cooldown,
    float RestorePosture,
    float RestoreRage,
    Color LiquidColor,
    Color RimColor);

// 可复用 PC 端游实战战斗 HUD（Components/UI/）的全部布局、配色与快捷消耗品静态常量。
public static class CombatHudSettings
{
    public const string HudScenePath = "res://Components/UI/CombatHud.tscn";
    public const string HudNodeName = "CombatHud";
    public const string DebugDrawerNodeName = "ArenaDebugDrawer";
    public const Key MenuToggleKey = Key.Escape;
    public const Key ItemsToggleKey = Key.O;
    public const Key DebugDrawerToggleKey = Key.F8;

    // 1:1 效果图级写实美术贴图路径（Resource/UI/CombatHud/）。
    public const string TexPortraitLvBu = "res://Resource/UI/CombatHud/Portrait_LvBu.png";
    public const string TexMinimapFrame = "res://Resource/UI/CombatHud/Minimap_Frame.png";
    public const string TexConsolePlate = "res://Resource/UI/CombatHud/Console_Plate.png";
    public const string TexUltimateWarGod = "res://Resource/UI/CombatHud/Ultimate_WarGod.png";
    public const string TexComboInkBrush = "res://Resource/UI/CombatHud/Combo_InkBrush.png";
    public const string TexSkillSweep = "res://Resource/UI/CombatHud/Skill_Sweep.png";
    public const string TexSkillDash = "res://Resource/UI/CombatHud/Skill_Dash.png";
    public const string TexSkillEarthshaker = "res://Resource/UI/CombatHud/Skill_Earthshaker.png";
    public const string TexSkillThunder = "res://Resource/UI/CombatHud/Skill_Thunder.png";
    public const string TexSkillWeiYan = "res://Resource/UI/CombatHud/Skill_WeiYan.png";
    public const string TexSkillZhaoYun = "res://Resource/UI/CombatHud/Skill_ZhaoYun.png";
    public const string TexItemTonic = "res://Resource/UI/CombatHud/Item_Tonic.png";
    public const string TexItemWine = "res://Resource/UI/CombatHud/Item_Wine.png";
    public const string TexParchmentScroll = "res://Resource/UI/CombatHud/Parchment_Scroll.png";
    public const string TexItemTonicRound = "res://Resource/UI/CombatHud/Item_Tonic_Round.png";
    public const string TexItemWineRound = "res://Resource/UI/CombatHud/Item_Wine_Round.png";
    public const string TexSkillSweepRound = "res://Resource/UI/CombatHud/Skill_Sweep_Round.png";
    public const string TexSkillDashRound = "res://Resource/UI/CombatHud/Skill_Dash_Round.png";
    public const string TexSkillEarthshakerRound = "res://Resource/UI/CombatHud/Skill_Earthshaker_Round.png";
    public const string TexSkillThunderRound = "res://Resource/UI/CombatHud/Skill_Thunder_Round.png";
    public const string TexSkillWeiYanRound = "res://Resource/UI/CombatHud/Skill_WeiYan_Round.png";
    public const string TexSkillZhaoYunRound = "res://Resource/UI/CombatHud/Skill_ZhaoYun_Round.png";

    // 默认演武院地理定位（中心地标为中庭，半径 12m；离开后按东侧/东北侧/东南侧等实时切换）。
    public static readonly MapRegionSpec CourtyardRegion = new(
        RegionNameKey: LocalizationKeys.HudRegionCourtyard,
        CenterNameKey: LocalizationKeys.HudCenterCourtyard,
        CenterPoint: Vector3.Zero,
        CenterRadius: 12.0f);

    // 羊皮卷操作台古籍墨字与朱砂小印配色。
    public static readonly Color ParchmentInkDark = new(0.14f, 0.085f, 0.048f, 1.0f);
    public static readonly Color ParchmentInkMuted = new(0.26f, 0.165f, 0.098f, 0.92f);
    public static readonly Color ParchmentInkCrimson = new(0.56f, 0.11f, 0.08f, 1.0f);
    public static readonly Color ParchmentDividerInk = new(0.45f, 0.17f, 0.11f, 0.62f);
    public static readonly Color SealVermilionBg = new(0.58f, 0.14f, 0.11f, 0.94f);
    public static readonly Color SealInkBg = new(0.16f, 0.115f, 0.085f, 0.92f);

    private static readonly System.Collections.Generic.Dictionary<string, Texture2D> TextureCache = new();

    // 加载并缓存 HUD 贴图，兼容未经过 Godot 编辑器预导入的 PNG 资产。
    public static Texture2D LoadHudTexture(string resPath)
    {
        if (string.IsNullOrEmpty(resPath)) return null;
        if (TextureCache.TryGetValue(resPath, out var cached) && cached != null)
            return cached;
        Texture2D tex = null;
        if (ResourceLoader.Exists(resPath))
            tex = GD.Load<Texture2D>(resPath);
        if (tex == null)
        {
            string abs = ProjectSettings.GlobalizePath(resPath);
            if (System.IO.File.Exists(abs))
            {
                var img = new Image();
                if (img.Load(abs) == Error.Ok)
                    tex = ImageTexture.CreateFromImage(img);
            }
        }
        if (tex != null) TextureCache[resPath] = tex;
        return tex;
    }

    // 统一三国玄黑暗金朱红端游配色。
    public static readonly Color ObsidianBg = new(0.055f, 0.067f, 0.086f, 0.86f);
    public static readonly Color ObsidianDeep = new(0.038f, 0.045f, 0.058f, 0.92f);
    public static readonly Color BronzeBorder = new(0.76f, 0.62f, 0.36f, 0.78f);
    public static readonly Color BronzeDim = new(0.76f, 0.62f, 0.36f, 0.34f);
    public static readonly Color BronzeBright = new(0.95f, 0.82f, 0.52f, 1.0f);
    public static readonly Color IvoryText = new(0.95f, 0.92f, 0.84f, 1.0f);
    public static readonly Color MutedText = new(0.78f, 0.75f, 0.68f, 0.86f);
    public static readonly Color CrimsonFill = new(0.78f, 0.19f, 0.14f, 1.0f);
    public static readonly Color CrimsonGlow = new(0.96f, 0.36f, 0.22f, 1.0f);
    public static readonly Color GoldPosture = new(0.87f, 0.69f, 0.28f, 1.0f);
    public static readonly Color GoldHighlight = new(0.99f, 0.89f, 0.56f, 1.0f);
    public static readonly Color CooldownMask = new(0.03f, 0.04f, 0.06f, 0.76f);
    public static readonly Color SlotBg = new(0.07f, 0.085f, 0.11f, 0.92f);
    public static readonly Color SlotDisabledBg = new(0.05f, 0.06f, 0.075f, 0.72f);

    // 左上角：武将双翎破框头像 + 红血条 + 金架势条 + 战意红珠尺寸。
    public const float HeroLeft = 16f;
    public const float HeroTop = 16f;
    public const float HeroWidth = 356f;
    public const float HeroHeight = 128f;
    public const float PortraitRadius = 40f;
    public const float PortraitCenterX = 76f;
    public const float PortraitCenterY = 74f;
    public const float BarStartX = 114f;
    public const float BarWidth = 224f;
    public const float HpBarHeight = 18f;
    public const float PostureBarHeight = 14f;
    public const float PipSize = 11f;
    public const float PipGap = 15f;
    public const int HeroNameFont = 16;
    public const int HeroNumFont = 12;
    public const int HeroLevelFont = 12;

    // 左下角：八角古风青铜回纹战场小地图 + 顶沿极简环境文字。
    public const float MinimapLeft = 18f;
    public const float MinimapBottom = 16f;
    public const float MinimapSize = 186f;
    public const float MinimapCaptionHeight = 24f;
    public const float MinimapBevel = 30f;
    public const int MinimapCaptionFont = 12;
    public static readonly Color MinimapBgDay = new(0.18f, 0.24f, 0.16f, 0.84f);
    public static readonly Color MinimapBgDesert = new(0.38f, 0.28f, 0.16f, 0.86f);
    public static readonly Color MinimapBgSnow = new(0.46f, 0.54f, 0.62f, 0.86f);
    public static readonly Color MinimapBgStone = new(0.19f, 0.21f, 0.20f, 0.86f);
    public static readonly Color MinimapHighlandTint = new(0.95f, 0.90f, 0.74f, 0.20f);
    public static readonly Color MinimapValleyTint = new(0.05f, 0.09f, 0.14f, 0.34f);
    public static readonly Color MinimapFogOverlay = new(0.03f, 0.05f, 0.09f, 0.64f);
    public static readonly Color MinimapWallColor = new(0.84f, 0.78f, 0.64f, 0.86f);
    public static readonly Color MinimapLightDot = new(1.0f, 0.64f, 0.22f, 0.95f);
    public static readonly Color MinimapEnemyDot = new(0.92f, 0.24f, 0.19f, 1.0f);
    public static readonly Color MinimapSoldierDot = new(0.86f, 0.35f, 0.28f, 0.72f);
    public static readonly Color MinimapPlayerArrow = new(1.0f, 0.89f, 0.50f, 1.0f);

    // 中下方：方案 8「汉弓弧形战阵阵盘」尺寸与弧线几何常量。
    public const float ActionBarBottom = 14f;
    public const float ActionBarWidth = 604f;
    public const float ActionBarHeight = 148f;
    public const float BowArcBaseY = 82f;
    public const float BowArcDrop = 26f;
    public const float BowArcPeakT = 0.54f;
    public const float GourdOrbRadius = 27f;
    public const float ItemOrbRadius = 26f;
    public const float SkillOrbRadius = 30f;
    public const float SkillApexOrbRadius = 32f;
    public const float UltimateOrbRadius = 38f;
    public const int SlotKeyFont = 12;
    public const int SlotNameFont = 12;
    public const int CooldownFont = 18;
    public const int GrievousPromptFont = 14;

    // 右上角：War3 风格横排三块古铜汉漆匾额 + 居中军帐系统窗 + 下方水墨连击/击破。
    public const float TopRightMargin = 20f;
    public const float MenuBarTop = 16f;
    public const float PlaqueWidth = 92f;
    public const float PlaqueHeight = 36f;
    public const float PlaqueGap = 8f;
    public const float SystemModalWidth = 300f;
    public const float ItemsPopupWidth = 310f;
    public const int MenuButtonFont = 14;
    public const int ComboNumFont = 34;
    public const int ComboLabelFont = 18;
    public const int KillsFont = 13;

    // 快捷消耗品槽位定义（暂定 2 个，与药葫芦 H 并列于底盘左侧）。
    public static readonly QuickItemSpec[] QuickItems =
    {
        new(
            Id: "posture_tonic",
            NameKey: LocalizationKeys.HudItemTonicName,
            DescKey: LocalizationKeys.HudItemTonicDesc,
            Hotkey: Key.Key1,
            KeyLabel: "1",
            MaxCharges: 3,
            Cooldown: 10.0f,
            RestorePosture: 95.0f,
            RestoreRage: 0f,
            LiquidColor: new Color("2a7a70"),
            RimColor: new Color("8fe0d2")),
        new(
            Id: "rage_wine",
            NameKey: LocalizationKeys.HudItemWineName,
            DescKey: LocalizationKeys.HudItemWineDesc,
            Hotkey: Key.Key2,
            KeyLabel: "2",
            MaxCharges: 2,
            Cooldown: 12.0f,
            RestorePosture: 0f,
            RestoreRage: 35.0f,
            LiquidColor: new Color("9c2e1f"),
            RimColor: new Color("f4b678"))
    };
}
