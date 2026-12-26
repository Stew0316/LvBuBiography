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

// 单个快捷消耗品槽位的静态配置（用于底部左翼可伸缩物品舱，后续与背包系统直接共用）。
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

// 可复用 PC 端游实战战斗 HUD（Components/UI/）的全部布局、方案 1 玄铁双龙模块化贴图、体系 A 光影配色与三级国风字体静态常量。
public static class CombatHudSettings
{
    public const string HudScenePath = "res://Components/UI/CombatHud.tscn";
    public const string HudNodeName = "CombatHud";
    public const string DebugDrawerNodeName = "ArenaDebugDrawer";
    public const Key MenuToggleKey = Key.Escape;
    public const Key ItemsToggleKey = Key.O;
    public const Key DebugDrawerToggleKey = Key.F8;

    // 方案 1（玄铁双龙 · 方天战戟座）与方案 3（对称锻铁双龙座 + 赤焰龙髓漩涡）模块化高精透明贴图与动态着色器路径。
    public const string TexIronDragonGourdRing = "res://Resource/UI/CombatHud/Iron_DragonGourdRing_V3.png";
    public const string TexOrbVortexScheme3 = "res://Resource/UI/CombatHud/Orb_VortexScheme3.png";
    public const string TexIronFiveClawDragon = "res://Resource/UI/CombatHud/Iron_FiveClawDragon.png";
    public const string TexIronHanBanner = "res://Resource/UI/CombatHud/Iron_HanBanner.png";
    public const string TexIronHalberdWingLeft = "res://Resource/UI/CombatHud/Iron_HalberdWingLeft.png";
    public const string TexIronHalberdWingRight = "res://Resource/UI/CombatHud/Iron_HalberdWingRight.png";
    public const string TexIronSlotFrame = "res://Resource/UI/CombatHud/Iron_SlotFrame.png";
    public const string TexIronMenuPlaque = "res://Resource/UI/CombatHud/Iron_MenuPlaque.png";
    public const string TexIronMenuPlaqueCrimson = "res://Resource/UI/CombatHud/Iron_MenuPlaque_Crimson.png";
    public const string TexIronActionBarRail = "res://Resource/UI/CombatHud/Iron_ActionBarRail.png";
    public const string ModelHunyuanDragon = "res://Resource/UI/CombatHud/Hunyuan_GoldenDragon.glb";
    public const string ModelImperialSeal = "res://Resource/UI/CombatHud/ImperialSealCube.glb";
    public const string ShaderDragonMarrowOrb = "res://Config/Effects/DragonMarrowOrb.gdshader";
    public const string ShaderDragon3DScale = "res://Config/Effects/Dragon3DScale.gdshader";
    public const string ShaderDragonPearl = "res://Config/Effects/DragonPearl.gdshader";
    public const string ShaderImperialSeal = "res://Config/Effects/ImperialSeal.gdshader";
    public const string ShaderHanBanner = "res://Config/Effects/HanBanner.gdshader";

    // 1:1 写实手绘立绘、小地图外框、武神圆印与技能/物品图标路径。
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

    // 方案 3 对称锻铁双龙圆座（Iron_DragonGourdRing_V3.png）与玄铁槽位框的精确镂空归一化参数（由抠图工具实测得出）。
    public const float DragonRingAspect = 425f / 388f;
    public const float DragonRingHoleCenterU = 0.50092f;
    public const float DragonRingHoleCenterV = 0.62551f;
    public const float DragonRingHoleDiameterU = 0.48310f;
    public const float SlotFrameInnerInsetRatio = 0.195f;

    // 默认演武院地理定位（中心地标为中庭，半径 12m；离开后按东侧/东北侧/东南侧等实时切换）。
    public static readonly MapRegionSpec CourtyardRegion = new(
        RegionNameKey: LocalizationKeys.HudRegionCourtyard,
        CenterNameKey: LocalizationKeys.HudCenterCourtyard,
        CenterPoint: Vector3.Zero,
        CenterRadius: 12.0f);

    private static readonly System.Collections.Generic.Dictionary<string, Texture2D> TextureCache = new();
    private static Font _songtiFont, _serifNumFont, _calligraphyFont, _calligraphyItalicFont;
    private static ImageTexture _whiteSquareTex;

    // 获取供全圆着色器按钮使用的 1:1 白色方形底图（确保 UV 严格保持 0..1 正方形比例）。
    public static Texture2D GetWhiteSquareTexture()
    {
        if (_whiteSquareTex != null) return _whiteSquareTex;
        var img = Image.CreateEmpty(64, 64, false, Image.Format.Rgba8);
        img.Fill(Colors.White);
        _whiteSquareTex = ImageTexture.CreateFromImage(img);
        return _whiteSquareTex;
    }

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

    // 获取正文/牌匾/技能名专用的思源宋体（扁平多语系统字体回退列表，避免切换语言时嵌套 SystemFont 触发 fd 缓存空指针）。
    public static Font GetSongtiFont()
    {
        if (_songtiFont != null) return _songtiFont;
        _songtiFont = new SystemFont
        {
            FontNames = new[] { "Noto Serif SC", "Source Han Serif SC", "Songti SC", "SimSun", "Yu Mincho", "Malgun Gothic", "Microsoft YaHei", "Segoe UI" },
            FontWeight = 600
        };
        return _songtiFont;
    }

    // 获取 HUD 血量、架势、冷却与快捷键专用的克制衬线数字体（Palatino / Georgia）。
    public static Font GetSerifNumberFont()
    {
        if (_serifNumFont != null) return _serifNumFont;
        _serifNumFont = new SystemFont
        {
            FontNames = new[] { "Palatino Linotype", "Georgia", "Cambria", "Noto Serif SC", "SimSun", "Microsoft YaHei" },
            FontWeight = 700
        };
        return _serifNumFont;
    }

    // 获取连击与标题专用的国风楷书字体（霞鹜文楷 / 楷体）。
    public static Font GetCalligraphyFont(bool italic)
    {
        if (italic && _calligraphyItalicFont != null) return _calligraphyItalicFont;
        if (!italic && _calligraphyFont != null) return _calligraphyFont;
        var sys = new SystemFont
        {
            FontNames = new[] { "霞鹜文楷 Consolas Mono", "KaiTi", "STKaiti", "DFKai-SB", "Noto Serif SC", "Yu Mincho", "Malgun Gothic", "Microsoft YaHei" },
            FontWeight = 700,
            FontItalic = italic
        };
        if (italic) _calligraphyItalicFont = sys;
        else _calligraphyFont = sys;
        return sys;
    }

    // 创建基于思源宋体的标准控件主题，用于按钮、弹窗标题与地理铭牌。
    public static Theme CreateSongtiTheme(int fontSize)
    {
        var theme = Localization.CreateTheme(fontSize);
        theme.DefaultFont = GetSongtiFont();
        theme.DefaultFontSize = fontSize;
        return theme;
    }

    // 体系 A（旧金暗铜 + 锻打玄铁 + 墨玉朱玉 + 11 点钟统一光影）核心色板。
    public static readonly Color ObsidianBg = new(0.055f, 0.055f, 0.060f, 0.90f);
    public static readonly Color ObsidianDeep = new(0.036f, 0.035f, 0.038f, 0.95f);
    public static readonly Color ForgedIronDark = new(0.095f, 0.092f, 0.096f, 0.96f);
    public static readonly Color BronzeBorder = new(0.76f, 0.63f, 0.39f, 0.92f);
    public static readonly Color BronzeDim = new(0.68f, 0.56f, 0.34f, 0.44f);
    public static readonly Color BronzeBright = new(0.95f, 0.84f, 0.56f, 1.0f);
    public static readonly Color Specular11OClock = new(1.0f, 0.94f, 0.78f, 0.62f);
    public static readonly Color InnerShadow11OClock = new(0.01f, 0.01f, 0.012f, 0.72f);
    public static readonly Color DropShadowOuter = new(0.01f, 0.01f, 0.015f, 0.62f);
    public static readonly Color IvoryText = new(0.95f, 0.92f, 0.84f, 1.0f);
    public static readonly Color MutedText = new(0.78f, 0.75f, 0.68f, 0.86f);
    public static readonly Color CrimsonFill = new(0.72f, 0.17f, 0.13f, 1.0f);
    public static readonly Color CrimsonDark = new(0.46f, 0.09f, 0.075f, 1.0f);
    public static readonly Color CrimsonGlow = new(0.96f, 0.36f, 0.22f, 1.0f);
    public static readonly Color GoldPosture = new(0.84f, 0.67f, 0.28f, 1.0f);
    public static readonly Color GoldPostureDark = new(0.56f, 0.40f, 0.14f, 1.0f);
    public static readonly Color GoldHighlight = new(0.99f, 0.89f, 0.56f, 1.0f);
    public static readonly Color CooldownMask = new(0.03f, 0.035f, 0.045f, 0.78f);
    public static readonly Color SlotBg = new(0.065f, 0.065f, 0.072f, 0.95f);
    public static readonly Color SlotDisabledBg = new(0.048f, 0.050f, 0.056f, 0.78f);
    public static readonly Color ModalParchmentBg = new(0.145f, 0.125f, 0.098f, 0.96f);
    public static readonly Color ModalParchmentInset = new(0.20f, 0.17f, 0.13f, 0.42f);

    // 左上角：武将双翎破框头像 + 锻铁尖尾血条/架势条 + 链连朱红战意珠尺寸。
    public const float HeroLeft = 16f;
    public const float HeroTop = 14f;
    public const float HeroWidth = 376f;
    public const float HeroHeight = 132f;
    public const float PortraitRadius = 40f;
    public const float PortraitCenterX = 76f;
    public const float PortraitCenterY = 74f;
    public const float BarStartX = 112f;
    public const float BarWidth = 236f;
    public const float HpBarHeight = 19f;
    public const float PostureBarHeight = 15f;
    public const float PipSize = 12f;
    public const float PipGap = 18f;
    public const int HeroNameFont = 16;
    public const int HeroNumFont = 12;
    public const int HeroLevelFont = 12;

    // 左下角：八角古风青铜回纹战场小地图 + 顶沿玄铁雕花地理铭牌。
    public const float MinimapLeft = 16f;
    public const float MinimapBottom = 14f;
    public const float MinimapSize = 178f;
    public const float MinimapCaptionHeight = 28f;
    public const float MinimapBevel = 28f;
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

    // 中下方：最左双龙五爪金龙赤焰炉 + 左物品槽 + 中枢同高飘扬「漢」旗 + 右可伸缩多技能槽 + 末尾武神与右月牙戟尖布局常量。
    public const float ActionBarBottom = 18f;
    public const float ActionBarHeight = 160f;
    public const float ActionBarRailY = 72f;
    public const float ActionBarRailHeight = 68f;
    public const float ItemSlotSize = 54f;
    public const float SkillSlotSize = 58f;
    public const float SlotGap = 7f;
    public const float GourdHoleDiameter = 76f;
    public const float OrbLeftMargin = 82f;
    public const float OrbToRailOverlap = 36f;
    public const float OrbRightSlotClearance = 46f;
    public const float HanBannerSlotWidth = 56f;
    public const float HanBannerWidth = 54f;
    public const float HanBannerHeight = 69f;
    public const float UltimateOrbRadius = 36f;
    public const float WingFinialWidth = 84f;
    public const float WingFinialHeight = 50f;
    public const float WingBracketOverlap = 24f;
    public const float RailWingPadding = 12f;
    public const float MinimapSafeGap = 20f;
    // 方案 3「赤焰龙髓漩涡星核」（去内圈红珠 + 每秒稳健持续慢旋 + 饮用激荡加速）静态常量。
    public const float VortexRotationDegPerSec = 9.0f;
    public const float VortexSipSpinBoostDegPerSec = 24.0f;
    public const float VortexSipSpinDecayRate = 2.4f;
    public const int SlotKeyFont = 12;
    public const int SlotNameFont = 11;
    public const int CooldownFont = 18;
    public const int GrievousPromptFont = 14;

    // 右上角：横排三块玄铁雕花牌匾 + 居中 War3 军帐系统弹窗 + 下方水墨连击/击破。
    public const float TopRightMargin = 20f;
    public const float MenuBarTop = 16f;
    public const float PlaqueWidth = 98f;
    public const float PlaqueHeight = 38f;
    public const float PlaqueGap = 8f;
    public const float SystemModalWidth = 316f;
    public const float ItemsPopupWidth = 324f;
    public const int MenuButtonFont = 14;
    public const int ComboNumFont = 34;
    public const int ComboLabelFont = 18;
    public const int KillsFont = 13;

    // 快捷消耗品槽位定义（当前配置 2 个；后续扩展到 3~4 个时左翼自动无缝伸展，无需改 UI 代码）。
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
