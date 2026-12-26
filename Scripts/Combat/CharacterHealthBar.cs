using Godot;
using System;
using C = LvBuBiography.BattleSettings;
using F = LvBuBiography.PosturePresentation;
using D = LvBuBiography.CharacterDefaults;
using L = LvBuBiography.LocalizationKeys;

namespace LvBuBiography;

public partial class CharacterHealthBar : Control
{
    public CharacterActor Actor { get; set; }
    public Camera3D Camera { get; set; }
    public Func<CharacterActor> ControlledActor { get; set; }
    public string NameText => _nameLabel?.Text ?? string.Empty;
    public string HealthText => _healthValue?.Text ?? string.Empty;
    public string PostureText => _postureValue?.Text ?? string.Empty;
    public bool SealVisible => _seal?.Visible == true;
    public float DisplayedHealth => _displayedHealth;
    public bool IsHealAnimating => _healDuration > 0f && _healElapsed < _healDuration;
    public bool IsAllyBar => IsFriendlyToPlayer();
    public Color ActiveHealthColor => IsFriendlyToPlayer() ? F.AllyHealthFill : F.EnemyHealthFill;

    private Label _healthValue, _seal, _nameLabel, _postureValue;
    private Vector2 _sealCenter;
    private CharacterActor _boundActor;
    private float _displayedHealth, _healStart, _healTarget, _healElapsed, _healDuration;

    // 创建武将姓名、右侧数值读数与头顶破防印记，不显示“生命/架势”文字标签。
    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Size = new Vector2(F.PanelWidth, F.PanelHeight);
        var font = Localization.UiFont;

        // 保持前两个子节点分别为生命数值与「破」字标签，兼容既有自动化检查脚本。
        _healthValue = MakeLabel(font, F.ValueFont, F.ValueOutline,
            new Vector2(F.ValueLeft, F.HealthValueY), new Vector2(F.ValueWidth, F.ValueRowHeight), HorizontalAlignment.Left);
        _seal = MakeLabel(font, Localization.CurrentSpec.BreakSealFontSize, F.TextOutline,
            new Vector2(F.BarCenterOffset - F.SealSize * D.Half, -C.LabelHeight - F.SealSize - F.SealGap),
            new Vector2(F.SealSize, F.SealSize), HorizontalAlignment.Center);
        _seal.Text = Localization.Tr(L.PostureBreakSeal);
        _seal.Modulate = F.Shine;
        _seal.Hide();
        _sealCenter = _seal.Position + _seal.Size * D.Half;

        _nameLabel = MakeLabel(font, C.HealthFontSize, F.TextOutline,
            new Vector2(0f, -C.LabelHeight), new Vector2(F.BarWidth, C.LabelHeight), HorizontalAlignment.Center);
        _postureValue = MakeLabel(font, F.ValueFont, F.ValueOutline,
            new Vector2(F.ValueLeft, F.PostureValueY), new Vector2(F.ValueWidth, F.ValueRowHeight), HorizontalAlignment.Left);
        _postureValue.Modulate = F.Gold;
        Localization.LanguageChanged += RefreshLocalizedLabels;
    }

    // 节点离树时取消语言切换与回血过渡事件监听。
    public override void _ExitTree()
    {
        Localization.LanguageChanged -= RefreshLocalizedLabels;
        UnbindActor();
    }

    // 绑定目标武将的回血事件，仅在真正回血时启动 0.16s 血条上涨过渡。
    private void SyncActorBinding()
    {
        if (_boundActor == Actor) return;
        UnbindActor();
        _boundActor = Actor;
        if (IsInstanceValid(_boundActor))
        {
            _boundActor.HealthHealed += OnActorHealthHealed;
            _displayedHealth = _boundActor.Health;
            _healDuration = _healElapsed = 0f;
        }
    }

    // 解除当前绑定武将的回血事件订阅。
    private void UnbindActor()
    {
        if (IsInstanceValid(_boundActor))
            _boundActor.HealthHealed -= OnActorHealthHealed;
        _boundActor = null;
    }

    // 武将喝葫芦或技能回血时，记录起止血量并启动短暂平滑涨血过渡。
    private void OnActorHealthHealed(float beforeHealth, float afterHealth)
    {
        _healStart = Mathf.Min(_displayedHealth, beforeHealth);
        _healTarget = afterHealth;
        _healElapsed = 0f;
        _healDuration = GourdSettings.HealBarDuration;
    }

    // 推进血条回血过渡进度；受击掉血或复位满血时立即贴合当前真实血量。
    private void AdvanceDisplayedHealth(float dt)
    {
        float actual = Actor.Health;
        if (IsHealAnimating)
        {
            if (actual < _displayedHealth)
            {
                _displayedHealth = actual;
                _healDuration = _healElapsed = 0f;
                return;
            }
            _healTarget = actual;
            _healElapsed = Mathf.Min(_healDuration, _healElapsed + dt);
            float t = _healElapsed / _healDuration;
            float eased = D.Unit - (D.Unit - t) * (D.Unit - t);
            _displayedHealth = Mathf.Lerp(_healStart, _healTarget, eased);
            if (_healElapsed >= _healDuration)
            {
                _displayedHealth = actual;
                _healDuration = _healElapsed = 0f;
            }
            return;
        }
        _displayedHealth = actual;
    }

    // 动态判断当前血条所属武将是否与玩家处于同一阵营，不按角色名写死。
    private bool IsFriendlyToPlayer()
    {
        if (!IsInstanceValid(Actor)) return false;
        var player = ControlledActor?.Invoke();
        if (!IsInstanceValid(player)) return false;
        if (Actor == player) return true;
        if (Actor.Battle != null && Actor.Battle == player.Battle)
        {
            ArmySide actorSide = Actor.Battle.SideOf(Actor);
            ArmySide playerSide = Actor.Battle.SideOf(player);
            if (actorSide != ArmySide.None && playerSide != ArmySide.None)
                return actorSide == playerSide;
        }
        if (Actor.Faction != ArmySide.None && player.Faction != ArmySide.None)
            return Actor.Faction == player.Faction;
        return false;
    }

    // 切换语言后即时更新破防印记文案与字号。
    private void RefreshLocalizedLabels()
    {
        if (_seal == null) return;
        _seal.Text = Localization.Tr(L.PostureBreakSeal);
        if (_seal.LabelSettings != null) _seal.LabelSettings.FontSize = Localization.CurrentSpec.BreakSealFontSize;
    }

    // 生成带深色描边的文字标签，确保在明亮石砖与沙地背景下清晰可读。
    private Label MakeLabel(Font font, int size, int outline, Vector2 position, Vector2 area, HorizontalAlignment align)
    {
        var label = new Label
        {
            Position = position,
            Size = area,
            HorizontalAlignment = align,
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = MouseFilterEnum.Ignore,
            LabelSettings = new LabelSettings
            {
                Font = font,
                FontSize = size,
                OutlineSize = outline,
                OutlineColor = F.Ink
            }
        };
        AddChild(label);
        return label;
    }

    // 在统一外框内绘制无缝紧贴的红色生命条与金黄色架势条（低架势闪烁）及破防印记。
    public override void _Draw()
    {
        if (!IsInstanceValid(Actor)) return;
        bool hasPosture = Actor.MaxPosture > 0;
        float totalHeight = hasPosture ? F.PanelHeight : F.SingleBarHeight;
        var frame = new Rect2(0f, 0f, F.BarWidth, totalHeight);
        DrawRect(frame, F.Ink);

        float innerWidth = F.BarWidth - F.BarBorder * 2f;
        var healthTrack = new Rect2(F.BarBorder, F.BarBorder, innerWidth, F.HealthHeight);
        DrawRect(healthTrack, F.Track);

        float maxHealth = Actor.EffectiveMaxHealth;
        float actualRatio = maxHealth > 0f ? Mathf.Clamp(Actor.Health / maxHealth, 0f, D.Unit) : 0f;
        float shownRatio = maxHealth > 0f ? Mathf.Clamp(_displayedHealth / maxHealth, 0f, D.Unit) : 0f;
        if (IsHealAnimating && actualRatio > shownRatio)
        {
            float targetWidth = Mathf.Max(F.BarBorder, innerWidth * actualRatio);
            DrawRect(new Rect2(healthTrack.Position, new Vector2(targetWidth, F.HealthHeight)),
                new Color(GourdSettings.HealPreviewColor, GourdSettings.HealGlowAlpha));
        }
        if (shownRatio > 0f)
        {
            float fillWidth = Mathf.Max(F.BarBorder, innerWidth * shownRatio);
            DrawRect(new Rect2(healthTrack.Position, new Vector2(fillWidth, F.HealthHeight)), ActiveHealthColor);
            DrawRect(new Rect2(healthTrack.Position, new Vector2(fillWidth, F.HighlightHeight)),
                new Color(Colors.White, F.HighlightAlpha));
        }

        Color rimColor = F.Rim;
        if (hasPosture)
        {
            bool lowWarning = Actor.Posture > 0 && Actor.PostureRatio <= PostureSettings.WarningRatio;
            Color postureFill = lowWarning ? F.Warning.Lerp(F.Shine, Actor.PosturePulse) : F.Gold;
            if (Actor.IsPostureBroken) rimColor = F.Warning;
            else if (lowWarning) rimColor = F.Rim.Lerp(F.Shine, Actor.PosturePulse);

            // 架势条直接紧贴生命条下沿，中间零空隙。
            float postureTop = F.BarBorder + F.HealthHeight;
            var postureTrack = new Rect2(F.BarBorder, postureTop, innerWidth, F.PostureHeight);
            DrawRect(postureTrack, F.Track);

            float postureRatio = Actor.Posture > 0 ? Mathf.Clamp(Actor.PostureRatio, 0f, D.Unit) : 0f;
            if (postureRatio > 0f)
            {
                float fillWidth = Mathf.Max(F.BarBorder, innerWidth * postureRatio);
                DrawRect(new Rect2(postureTrack.Position, new Vector2(fillWidth, F.PostureHeight)), postureFill);
                DrawRect(new Rect2(postureTrack.Position, new Vector2(fillWidth, F.BarBorder)),
                    new Color(Colors.White, F.HighlightAlpha));
            }
        }

        DrawRect(frame, rimColor, false, F.BarBorder);
        if (Actor.IsPostureBroken) DrawBreakSeal();
    }

    private readonly Vector2[] _sealCornersScratch = new Vector2[4];
    private readonly Vector2[] _sealOutlineScratch = new Vector2[5];
    private int _lastBarHp = -1, _lastBarMaxHp = -1, _lastBarPosture = -1, _lastBarMaxPosture = -1;
    private bool _lastBarBerserk, _lastBarBroken, _lastBarHasPosture;
    private ArmySide _lastBarSide = (ArmySide)(-1);
    private string _lastBarLang = string.Empty;

    // 绘制破防菱形印记（复用顶点数组避免逐帧分配）。
    private void DrawBreakSeal()
    {
        var x = Vector2.Right * F.SealRadius;
        var y = Vector2.Up * F.SealRadius;
        _sealCornersScratch[0] = _sealCenter + y;
        _sealCornersScratch[1] = _sealCenter + x;
        _sealCornersScratch[2] = _sealCenter - y;
        _sealCornersScratch[3] = _sealCenter - x;
        _sealOutlineScratch[0] = _sealCornersScratch[0];
        _sealOutlineScratch[1] = _sealCornersScratch[1];
        _sealOutlineScratch[2] = _sealCornersScratch[2];
        _sealOutlineScratch[3] = _sealCornersScratch[3];
        _sealOutlineScratch[4] = _sealCornersScratch[0];
        DrawColoredPolygon(_sealCornersScratch, F.Seal);
        DrawPolyline(_sealOutlineScratch, F.Gold.Lerp(F.Shine, Actor.PosturePulse), F.Outline, true);
    }

    // 计算头顶锚点的三维世界位置，破防单膝跪地时随身体高度平滑下移。
    public static Vector3 BarAnchor(CharacterActor actor) =>
        actor.GlobalPosition + C.HealthOffset - Vector3.Up * (actor.KneelAmount * F.LowerOnBreak);

    // 严格跟随自身头顶三维投影，按镜头深度排序层叠，近身移动不偏移跳动。
    public override void _Process(double delta)
    {
        if (!IsInstanceValid(Actor) || Actor.IsDefeated || !Actor.IsVisibleInTree() || Actor.VisionHidden || !IsInstanceValid(Camera))
        {
            SyncActorBinding();
            Hide();
            return;
        }
        SyncActorBinding();
        AdvanceDisplayedHealth((float)delta);
        Vector3 anchor = BarAnchor(Actor);
        Visible = !Camera.IsPositionBehind(anchor);
        if (!Visible) return;

        bool hasPosture = Actor.MaxPosture > 0;
        if (hasPosture != _lastBarHasPosture)
        {
            _lastBarHasPosture = hasPosture;
            Size = new Vector2(F.PanelWidth, hasPosture ? F.PanelHeight : F.SingleBarHeight);
        }
        Position = (Camera.UnprojectPosition(anchor) - Vector2.Right * F.BarCenterOffset).Round();

        float depth = (anchor - Camera.GlobalPosition).Dot(-Camera.GlobalBasis.Z);
        int baseOrder = Mathf.Clamp(F.MaxBarZIndex - Mathf.RoundToInt(depth * F.DepthZScale), 0, F.MaxBarZIndex);
        ZIndex = baseOrder + (Actor.IsPostureBroken ? F.BreakZBoost : 0);

        ArmySide side = Actor.Battle?.SideOf(Actor) ?? ArmySide.None;
        string lang = Localization.CurrentLanguage;
        bool nameDirty = Actor.IsBerserk != _lastBarBerserk || side != _lastBarSide || lang != _lastBarLang;
        if (nameDirty)
        {
            _lastBarBerserk = Actor.IsBerserk;
            _lastBarSide = side;
            _lastBarLang = lang;
            string displayName = Localization.TrText(Actor.Definition.DisplayName);
            _nameLabel.Text = Actor.IsBerserk
                ? Localization.Format(L.BerserkNameFormat, displayName, Localization.Tr(L.BerserkBadge))
                : displayName;
            _nameLabel.Modulate = Actor.IsBerserk
                ? BerserkFxSettings.BadgeColor
                : side switch
                {
                    ArmySide.Blue => ArmySettings.Blue,
                    ArmySide.Red => ArmySettings.Red,
                    _ => Colors.White
                };
        }

        int shownHp = Mathf.CeilToInt(_displayedHealth);
        int maxHp = Mathf.CeilToInt(Actor.EffectiveMaxHealth);
        int posture = Mathf.CeilToInt(Actor.Posture);
        int maxPosture = Mathf.CeilToInt(Actor.MaxPosture);
        bool lowWarning = hasPosture && Actor.Posture > 0 && Actor.PostureRatio <= PostureSettings.WarningRatio;
        bool visualDirty = nameDirty || IsHealAnimating || lowWarning || Actor.IsPostureBroken ||
            Actor.IsPostureBroken != _lastBarBroken;

        if (shownHp != _lastBarHp || maxHp != _lastBarMaxHp || nameDirty)
        {
            _lastBarHp = shownHp;
            _lastBarMaxHp = maxHp;
            _healthValue.Text = Localization.Format(L.PostureValueFormat, shownHp, maxHp);
            visualDirty = true;
        }

        _postureValue.Visible = hasPosture;
        if (hasPosture)
        {
            if (posture != _lastBarPosture || maxPosture != _lastBarMaxPosture || nameDirty)
            {
                _lastBarPosture = posture;
                _lastBarMaxPosture = maxPosture;
                _postureValue.Text = Localization.Format(L.PostureValueFormat, posture, maxPosture);
                visualDirty = true;
            }
            _postureValue.Modulate = Actor.IsPostureBroken ? F.Warning :
                lowWarning ? F.Warning.Lerp(F.Shine, Actor.PosturePulse) : F.Gold;
        }

        _lastBarBroken = Actor.IsPostureBroken;
        _seal.Visible = Actor.IsPostureBroken;
        if (visualDirty) QueueRedraw();
    }
}
